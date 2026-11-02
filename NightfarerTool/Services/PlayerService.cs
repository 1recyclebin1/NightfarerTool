using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using NightfarerTool.Enums;
using NightfarerTool.GameIds;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Models;
using NightfarerTool.Utilities;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services
{
    public class PlayerService(
        IMemoryService memoryService,
        HookManager hookManager,
        ITravelService travelService,
        IParamService paramService,
        IChrInsService chrInsService,
        IActionRequestService actionRequestService) : IPlayerService
    {
        private const float LongDistanceRestore = 100f;

        private const float InitialLevelUpCost = 0.1f;
        private const float InitialLevelUpOffset = 1f;
        private const float LevelUpCostIncrease = 0.02f;
        private const float LevelUpIncreaseInterval = 92f;
        private const int BaseLevelOffset = 80;

        private const int StatsBlockSize = 0x20;

        private readonly Position[] _positions =
        [
            new(0, Vector3.Zero, 0f),
            new(0, Vector3.Zero, 0f)
        ];

        private SpeedBuffMode _currentMode = SpeedBuffMode.Off;

        private static readonly byte[] BuffPrefixTable = BuildBuffPrefixTable();

        private static byte[] BuildBuffPrefixTable()
        {
            var table = new byte[1024];

            foreach (int id in DataLoader.GetSimpleList(
                         "TimeActIds",
                         s => int.Parse(s, CultureInfo.InvariantCulture)))
            {
                table[id] = 1;
            }

            return table;
        }


        public MapLocation GetMapLocation()
        {
            var playerIns = GetPlayerIns();
            var physicsPtr = GetChrPhysicsPtr();

            var chunkAddr = playerIns + Offsets.WorldChrMan.PlayerInsOffsets.ChunkCoords;
            var localAddr = physicsPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.Coords;

            Vector3 chunk = default, local = default;
            for (int i = 0; i < 3; i++)
            {
                var before = memoryService.Read<Vector3>(chunkAddr);
                local = memoryService.Read<Vector3>(localAddr);
                chunk = memoryService.Read<Vector3>(chunkAddr);
                if (before == chunk) break;
            }

            var blockId = memoryService.Read<uint>(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentBlockId);
            var mapCoords =
                memoryService.Read<Vector3>(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentMapCoords);
            var angle = memoryService.Read<float>(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentMapAngle);

            return new MapLocation(blockId, local, chunk, mapCoords, angle);
        }

        private Vector3 ReadWorldCoords(nint playerIns, nint physicsPtr)
        {
            var chunkAddr = playerIns + Offsets.WorldChrMan.PlayerInsOffsets.ChunkCoords;
            var localAddr = physicsPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.Coords;

            for (int i = 0; i < 3; i++)
            {
                var chunkBefore = memoryService.Read<Vector3>(chunkAddr);
                var local = memoryService.Read<Vector3>(localAddr);
                var chunkAfter = memoryService.Read<Vector3>(chunkAddr);

                if (chunkBefore == chunkAfter)
                    return local - chunkBefore;
            }

            return memoryService.Read<Vector3>(localAddr) - memoryService.Read<Vector3>(chunkAddr);
        }

        public Vector3 GetPlayerPos() => chrInsService.GetLocalCoords(GetPlayerIns());
        public void SetPlayerPos(Vector3 pos) => chrInsService.SetLocalCoords(GetPlayerIns(), pos);

        public void SavePos(int index)
        {
            var pos = _positions[index];
            var playerIns = GetPlayerIns();
            var physicsPtr = GetChrPhysicsPtr();

            pos.BlockId = memoryService.Read<uint>(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentBlockId);
            pos.WorldCoords = ReadWorldCoords(playerIns, physicsPtr);
            pos.Orientation =
                memoryService.Read<Vector4>(physicsPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.Orientation);
        }

        public void RestorePos(int index) => TeleportTo(_positions[index], protectPlayer: false);

        public void MoveToPosition(Position targetPosition) => TeleportTo(targetPosition, protectPlayer: true);

        private const float LongMoveHeightMargin = 3f; // probably would need to rework this save restore shit again, or maybe mess around with no gravity more idk 
        private const int LongMoveMaxWaitMs = 4000;

        private void TeleportTo(Position target, bool protectPlayer)
        {
            if (target.WorldCoords == Vector3.Zero || target.Orientation == Vector4.Zero)
                return;

            var playerIns = GetPlayerIns();
            var physicsPtr = GetChrPhysicsPtr();
            var coordsPtr = physicsPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.Coords;
            var noGravityPtr = GetPlayerIns() + Offsets.WorldChrMan.PlayerInsOffsets.NoGravity;
            var noGravityBit = memoryService.Read<byte>(noGravityPtr);
            if ((noGravityBit & Offsets.WorldChrMan.PlayerInsOffsets.NoGravity) == 0)
                memoryService.Write(noGravityPtr,
                    (byte)(noGravityBit | Offsets.WorldChrMan.PlayerInsOffsets.NoGravityBit));

            var delta = target.WorldCoords - ReadWorldCoords(playerIns, physicsPtr);
            var isLongDistance = delta.Length() > LongDistanceRestore || Math.Abs(delta.Y) > 20f;
            var needsFallGuard = protectPlayer || isLongDistance;

            bool wasNoDeath = false, wasNoDamage = false;
            if (protectPlayer)
            {
                wasNoDeath = IsChrDbgFlagEnabled(Offsets.ChrDbgFlags.PlayerNoDeath);
                wasNoDamage = chrInsService.IsNoDamageEnabled(playerIns);
                ToggleDebugFlag(Offsets.ChrDbgFlags.PlayerNoDeath, true);
                chrInsService.ToggleNoDamage(playerIns, true);
            }

            if (needsFallGuard)
                memoryService.Write(noGravityPtr, true);

            var arrival = memoryService.Read<Vector3>(coordsPtr) + delta;
            if (isLongDistance) arrival.Y += LongMoveHeightMargin;
            memoryService.Write(coordsPtr, arrival);
            memoryService.Write(physicsPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.Orientation, target.Orientation);

            if (!needsFallGuard)
                return;

            _ = Task.Run(async () =>
            {
                await Task.Delay(isLongDistance ? 300 : 2000);
                if (isLongDistance)
                {
                    var timer = System.Diagnostics.Stopwatch.StartNew();
                    while (timer.ElapsedMilliseconds < LongMoveMaxWaitMs && GetBlockId() != target.BlockId)
                        await Task.Delay(50);
                    await Task.Delay(250);
                    memoryService.Write(GetChrPhysicsPtr() + (int)Offsets.ChrIns.ChrPhysicsOffsets.NoGravity,
                        false);
                }

                if (protectPlayer)
                {
                    ToggleDebugFlag(Offsets.ChrDbgFlags.PlayerNoDeath, wasNoDeath);
                    chrInsService.ToggleNoDamage(GetPlayerIns(), wasNoDamage);
                }
            });
        }

        private bool IsChrDbgFlagEnabled(int offset) =>
            memoryService.Read<byte>(Offsets.ChrDbgFlags.Base + offset) == 1;

        private Vector3 LegacyConv(Position targetPosition)
        {
            var src = new byte[]
            {
                (byte)((targetPosition.BlockId >> 24) & 0xFF),
                (byte)((targetPosition.BlockId >> 16) & 0xFF),
                (byte)((targetPosition.BlockId >> 8) & 0xFF)
            };

            var row = paramService.GetParamRowByMatchingBytes(
                (int)Param.WorldMapLegacyConvParam, src, 0x4);


            var block = new MemoryBlock(memoryService.ReadBytes(row, 0x24));

            var srcPosX = block.Get<float>(0x08);
            var srcPosY = block.Get<float>(0x0C);
            var srcPosZ = block.Get<float>(0x10);
            var dstGridXNo = block.Get<byte>(0x15);
            var dstGridZNo = block.Get<byte>(0x16);
            var dstPosX = block.Get<float>(0x18);
            var dstPosY = block.Get<float>(0x1C);
            var dstPosZ = block.Get<float>(0x20);


            return new Vector3(
                targetPosition.Coords.X + (dstPosX - srcPosX) + (dstGridXNo * 256),
                targetPosition.Coords.Y + (dstPosY - srcPosY),
                targetPosition.Coords.Z + (dstPosZ - srcPosZ) + (dstGridZNo * 256)
            );
        }


        public nint GetPlayerIns() =>
            memoryService.Read<nint>(memoryService.Read<nint>(Offsets.WorldChrMan.Base) +
                                     Offsets.WorldChrMan.PlayerIns);

        public uint GetBlockId() =>
            memoryService.Read<uint>(GetPlayerIns() + Offsets.WorldChrMan.PlayerInsOffsets.CurrentBlockId);

        public void SetHp(int hp) => chrInsService.SetHp(GetPlayerIns(), hp);
        public int GetCurrentHp() => chrInsService.GetCurrentHp(GetPlayerIns());
        public int GetMaxHp() => chrInsService.GetMaxHp(GetPlayerIns());

        public void SetFullHp()
        {
            var playerIns = GetPlayerIns();
            var full = chrInsService.GetMaxHp(playerIns);
            chrInsService.SetHp(playerIns, full);
        }

        public void SetFullFp()
        {
            var full = GetMaxFp();
            SetFp(full);
        }


        public void SetRfbs()
        {
            var playerIns = GetPlayerIns();
            var full = chrInsService.GetMaxHp(playerIns);
            chrInsService.SetHp(playerIns, (full * 20) / 100 - 1);
        }

        public void SetFp(int fp) =>
            memoryService.Write(GetChrDataPtr() + (int)Offsets.ChrIns.ChrDataOffsets.Fp, fp);

        public int GetCurrentFp() =>
            memoryService.Read<int>(GetChrDataPtr() + (int)Offsets.ChrIns.ChrDataOffsets.Fp);

        public int GetMaxFp() =>
            memoryService.Read<int>(GetChrDataPtr() + (int)Offsets.ChrIns.ChrDataOffsets.MaxFp);

        public void SetSp(int sp) =>
            memoryService.Write(GetChrDataPtr() + (int)Offsets.ChrIns.ChrDataOffsets.Sp, sp);

        public int GetCurrentSp() =>
            memoryService.Read<int>(GetChrDataPtr() + (int)Offsets.ChrIns.ChrDataOffsets.Sp);

        public float GetCurrentSkillTimer() =>
            memoryService.Read<float>(GetChrSkillModulePtr() + (int)Offsets.ChrIns.ChrSkillOffsets.CurrentSkillTimer);

        public void SetCurrentSkillTimer(float skillTimer) =>
            memoryService.Write(GetChrSkillModulePtr() + (int)Offsets.ChrIns.ChrSkillOffsets.CurrentSkillTimer,
                skillTimer);

        public float GetMaxSkillTimer() =>
            memoryService.Read<float>(GetChrSkillModulePtr() +
                                      (int)Offsets.ChrIns.ChrSkillOffsets.MaxSkillCooldownMultiplier);

        public float GetCurrentUltimateTimer() =>
            memoryService.Read<float>(GetChrSkillModulePtr() +
                                      (int)Offsets.ChrIns.ChrSkillOffsets.CurrentUltimateGauge);

        public void SetCurrentUltimateTimer(float ultTimer) =>
            memoryService.Write(GetChrSkillModulePtr() + (int)Offsets.ChrIns.ChrSkillOffsets.CurrentUltimateGauge,
                ultTimer);

        public float GetMaxUltimateTimer() =>
            memoryService.Read<float>(GetChrSkillModulePtr() + (int)Offsets.ChrIns.ChrSkillOffsets.MaxUltimateGauge);

        public float GetSpeed() => chrInsService.GetSpeed(GetPlayerIns());
        public void SetSpeed(float speed) => chrInsService.SetSpeed(GetPlayerIns(), speed);

        public void ToggleInfinitePoise(bool isInfinitePoiseEnabled)
        {
            var poiseCode = CodeCaveOffsets.Base + CodeCaveOffsets.InfinitePoise;
            var noGrabCode = CodeCaveOffsets.Base + CodeCaveOffsets.NoGrab;

            if (isInfinitePoiseEnabled)
            {
                HookPoiseDamage(poiseCode);
                HookGrab(noGrabCode);
            }
            else
            {
                hookManager.UninstallHook(poiseCode);
                hookManager.UninstallHook(noGrabCode);
            }
        }

        private void HookPoiseDamage(nint code)
        {
            var hook = Hooks.InfinitePoise;
            var bytes = AsmLoader.GetAsmBytes(AsmScript.InfinitePoise);

            var originalBytes = OriginalBytesByPatch.InfinitePoise.GetOriginal();
            Array.Copy(originalBytes, 0, bytes, 0, originalBytes.Length);

            AsmHelper.WriteImmediateDwords(bytes, new[]
            {
                (WorldChrMan.PlayerIns, 0x14 + 3)
            });

            AsmHelper.WriteRelativeOffsets(bytes, new[]
            {
                (code + 0x8, WorldChrMan.Base, 7, 0x8 + 3),
                (code + 0x20, hook + 0x7, 5, 0x20 + 1)
            });

            memoryService.WriteBytes(code, bytes);
            hookManager.InstallHook(code, hook, originalBytes);
        }

        private void HookGrab(nint noGrabCode)
        {
            var hook = Offsets.Hooks.NoGrab;
            var skipGrabJmpLoc = hook + 0x8A;
            var codeBytes = AsmLoader.GetAsmBytes(AsmScript.NoGrab);

            AsmHelper.WriteImmediateDwords(codeBytes, new[] { (Offsets.WorldChrMan.PlayerIns, 0x8 + 3) });

            AsmHelper.WriteRelativeOffsets(codeBytes, new[]
            {
                (noGrabCode + 0x1, Offsets.WorldChrMan.Base, 7, 0x1 + 3),
                (noGrabCode + 0x14, skipGrabJmpLoc, 6, 0x14 + 2),
                (noGrabCode + 0x24, hook + 0xA, 5, 0x24 + 1)
            });
            memoryService.WriteBytes(noGrabCode, codeBytes);
            hookManager.InstallHook(noGrabCode, hook, new byte[]
                { 0x8B, 0x56, 0x44, 0xC7, 0x45, 0xBF, 0xFF, 0xFF, 0xFF, 0xFF });
        }

        public void ToggleDebugFlag(int offset, bool isEnabled, bool needsReminder = false)
        {
            memoryService.Write(Offsets.ChrDbgFlags.Base + offset, isEnabled);
        }

        public void ToggleNoDeath(bool isNoDeathEnabled)
        {
            chrInsService.ToggleNoDeath(GetPlayerIns(), isNoDeathEnabled);
        }

        public void ToggleNoDamage(bool isNoDamageEnabled)
        {
            chrInsService.ToggleNoDamage(GetPlayerIns(), isNoDamageEnabled);
        }


        public void ToggleNoHit(bool isNoHitEnabled)
        {
            memoryService.SetBitValue(GetChrInsFlagsPtr(), (int)Offsets.ChrIns.ChrInsFlags.NoHit, isNoHitEnabled);
        }

        public void ToggleLockHp(bool isEnabled)
        {
            var playerLockHp = CodeCaveOffsets.Base + CodeCaveOffsets.PlayerLockHp;

            if (isEnabled)
            {
                InstallPlayerLockHp(playerLockHp);
            }
            else
            {
                hookManager.UninstallHook(playerLockHp);
            }
        }

        private void InstallPlayerLockHp(nint code)
        {
            var bytes = AsmLoader.GetAsmBytes(AsmScript.PlayerLockHp);
            AsmHelper.WriteRelativeOffsets(bytes, [
                (code + 0x6, Offsets.WorldChrMan.Base, 7, 0x6 + 3),
                (code + 0x36, Offsets.Hooks.PlayerLockHp + 5, 5, 0x36 + 1)
            ]);

            memoryService.WriteBytes(code, bytes);
            hookManager.InstallHook(code, Offsets.Hooks.PlayerLockHp, [0x48, 0x89, 0x5C, 0x24, 0x08]);
        }

        public void ToggleNoRuneGain(bool isNoRuneGainEnabled) =>
            memoryService.WriteBytes(Offsets.Patches.NoRunesFromEnemies,
                isNoRuneGainEnabled
                    ? [0x90, 0x90, 0x90, 0x90, 0x90, 0x90, 0x90]
                    : OriginalBytesByPatch.NoRunesFromEnemies.GetOriginal());

        private byte[] _originalRuneBytes;

        public void ToggleNoRuneLoss(bool isEnabled) =>
            memoryService.WriteBytes(Patches.NoRuneLossOnDeath, isEnabled
                ? [0x90, 0x90, 0x90, 0x90, 0x90]
                : [0xE8, 0xA0, 0x58, 0x16, 0x00]);


        public void NoSkillCooldown(bool isNoSkillCooldownEnabled) =>
            memoryService.WriteBytes(Offsets.Patches.NoSkillCooldown, isNoSkillCooldownEnabled
                ? [0x90, 0x90, 0x90]
                : [0xfe, 0x49, 0x20]);

        public void NoUltimateCooldown(bool isNoUltimateCooldownEnabled) =>
            memoryService.WriteBytes(Offsets.Patches.NoUltimateCooldown, isNoUltimateCooldownEnabled
                ? [0x90, 0x90, 0x90, 0x90]
                : [0x0f, 0xb6, 0x41, 0x30]);

        public void GiveRunes(nint runes)
        {
            var bytes = AsmLoader.GetAsmBytes(AsmScript.GiveRunes);
            var playerGameData = GetGameDataPtr();
            AsmHelper.WriteAbsoluteAddresses(bytes, new[]
            {
                (playerGameData, 0x02),
                (runes, 0x0C),
                (Offsets.Functions.GiveRunes, 0x16)
            });

            memoryService.AllocateAndExecute(bytes);
        }
        
        public void GiveMurks(nint murks)
        {
            var bytes = AsmLoader.GetAsmBytes(AsmScript.GiveRunes);
            var playerGameData = GetGameDataPtr();
            AsmHelper.WriteAbsoluteAddresses(bytes, new[]
            {
                (playerGameData, 0x02),
                (murks, 0x0C),
                (Offsets.Functions.GiveMurks, 0x16)
            });

            memoryService.AllocateAndExecute(bytes);
        }
        
        public void GiveSovereignSigils(nint sigils)
        {
            var bytes = AsmLoader.GetAsmBytes(AsmScript.GiveRunes);
            var playerGameData = GetGameDataPtr();
            AsmHelper.WriteAbsoluteAddresses(bytes, new[]
            {
                (playerGameData, 0x02),
                (sigils, 0x0C),
                (Offsets.Functions.GiveSovereignSigils, 0x16)
            });

            memoryService.AllocateAndExecute(bytes);
        }

        public int GetRuneLevel() =>
            memoryService.Read<int>(GetGameDataPtr() + (int)Offsets.GameDataMan.PlayerGameDataOffsets.RuneLevel);

        public Heroes.HeroId GetHeroId() =>
            (Heroes.HeroId)memoryService.Read<byte>(
                GetGameDataPtr() + (int)Offsets.GameDataMan.PlayerGameDataOffsets.HeroId);

        public void SetRuneLevel(int level)
        {
            var bytes = AsmLoader.GetAsmBytes(AsmScript.LevelUp);

            AsmHelper.WriteAbsoluteAddresses(bytes, new[]
            {
                (Offsets.Functions.LevelUp, 13),
            });

            AsmHelper.WriteImmediateDwords(bytes, new[] { (level, 28) }); // level

            memoryService.AllocateAndExecute(bytes);
        }


        public Stats GetStats()
        {
            const int statsStart = (int)Offsets.GameDataMan.PlayerGameDataOffsets.Vigor;
            var ptr = GetGameDataPtr() + statsStart;
            var block = new MemoryBlock(memoryService.ReadBytes(ptr, StatsBlockSize));

            return new Stats
            {
                Vigor = block.Get<int>((int)Offsets.GameDataMan.PlayerGameDataOffsets.Vigor - statsStart),
                Mind = block.Get<int>((int)Offsets.GameDataMan.PlayerGameDataOffsets.Mind - statsStart),
                Endurance = block.Get<int>((int)Offsets.GameDataMan.PlayerGameDataOffsets.Endurance - statsStart),
                Strength = block.Get<int>((int)Offsets.GameDataMan.PlayerGameDataOffsets.Strength - statsStart),
                Dexterity = block.Get<int>((int)Offsets.GameDataMan.PlayerGameDataOffsets.Dexterity - statsStart),
                Intelligence = block.Get<int>((int)Offsets.GameDataMan.PlayerGameDataOffsets.Intelligence - statsStart),
                Faith = block.Get<int>((int)Offsets.GameDataMan.PlayerGameDataOffsets.Faith - statsStart),
                Arcane = block.Get<int>((int)Offsets.GameDataMan.PlayerGameDataOffsets.Arcane - statsStart),
            };
        }


        public void SetStat(int offset, int newValue)
        {
            var gameData = GetGameDataPtr();
            var currentStatVal = memoryService.Read<int>(gameData + offset);

            if (currentStatVal == newValue) return;

            var diff = newValue - currentStatVal;
            var levelPtr = gameData + (int)Offsets.GameDataMan.PlayerGameDataOffsets.RuneLevel;
            var currentLevel = memoryService.Read<int>(levelPtr);

            if (newValue > currentStatVal)
            {
                long runeCost = 0;
                for (int i = 1; i <= diff; i++)
                {
                    runeCost += CalculateLevelUpCost(currentLevel + i);
                }

                var runeMemPtr = gameData + (int)Offsets.GameDataMan.PlayerGameDataOffsets.RuneMemory;
                var currentRuneMem = memoryService.Read<uint>(runeMemPtr);
                var newRuneMem = Math.Min(currentRuneMem + (ulong)runeCost, 0xFFFFFFFF);
                memoryService.Write(runeMemPtr, (uint)newRuneMem);
            }

            memoryService.Write(levelPtr, currentLevel + diff);
            memoryService.Write(gameData + offset, newValue);
        }

        public void ChangeCharaInit(uint charaInitParamId)
        {
            var bytes = AsmLoader.GetAsmBytes(AsmScript.ChangeHero);

            AsmHelper.WriteAbsoluteAddress(bytes, Offsets.GameDataMan.Base, 0x06);
            AsmHelper.WriteAbsoluteAddress(bytes, Offsets.Functions.ChangeHero, 0x3A);
            AsmHelper.WriteAbsoluteAddress(bytes, Offsets.Functions.ChangePlayerStats, 0x4F);
            AsmHelper.WriteAbsoluteAddress(bytes, Offsets.Functions.ReflectChangedPlayerstats, 0x69);

            AsmHelper.WriteImmediateDwords(bytes, new[]
            {
                (unchecked((int)charaInitParamId), 0x34)
            });

            memoryService.AllocateAndExecute(bytes);
        }

        public void ChangeHero(Heroes.HeroId hero, Heroes.Outfit outfit)
        {
            int presetId = outfit == Heroes.Outfit.LastEquipped
                ? GetHeroPresetId(hero)
                : (int)Heroes.GetCharaInitParamId(hero) + (int)outfit;

            if (presetId < 0) return;

            ChangeCharaInit((uint)presetId);
        }

        public int GetHeroPresetId(Heroes.HeroId hero)
        {
            var gameDataMan = memoryService.Read<nint>(Offsets.GameDataMan.Base);
            var selectionData = memoryService.Read<nint>(gameDataMan + 0x60); // Hero Preset
            var header = memoryService.Read<nint>(selectionData + 0x08);
            var node = memoryService.Read<nint>(header + 0x08);

            for (int i = 0; i < 64 && node != 0 && node != header; i++)
            {
                if (memoryService.Read<byte>(node + 0x19) != 0) break;

                byte key = memoryService.Read<byte>(node + 0x1C); // hero key
                if (key == (byte)hero)
                    return memoryService.Read<int>(node + 0x24); // saved preset
                node = memoryService.Read<nint>(
                    node + ((byte)hero < key ? 0x00 : 0x10));
            }

            return -1;
        }

        public Ingredient[] GetMixcraftIngredients()
        {
            var module = GetChrMixCraftMagicPtr();

            var bytes = memoryService.ReadBytes(module + (int)Offsets.ChrIns.ChrMixcraftMagicOffsets.Ingredient1, 3);

            return
            [
                (Ingredient)bytes[0],
                (Ingredient)bytes[1],
                (Ingredient)bytes[2]
            ];
        }

        public void SetMixcraftIngredient(int slot, Ingredient ingredient)
        {
            if (GetHeroId() != Heroes.HeroId.Recluse) return;
            var module = GetChrMixCraftMagicPtr();

            memoryService.Write(module +
                                (int)Offsets.ChrIns.ChrMixcraftMagicOffsets.Ingredient1 + slot, (byte)ingredient);
        }

        public void SetMixcraftCocktail(Cocktail cocktail)
        {
            if (GetHeroId() != Heroes.HeroId.Recluse) return;

            var module = GetChrMixCraftMagicPtr();
            var ingredients = cocktail.GetIngredients();

            memoryService.WriteBytes(module +
                                     (int)Offsets.ChrIns.ChrMixcraftMagicOffsets.Ingredient1,
                [(byte)ingredients[0], (byte)ingredients[1], (byte)ingredients[2]]);
        }

        public long GetHandle() =>
            memoryService.Read<long>(GetPlayerIns() + Offsets.WorldChrMan.PlayerInsOffsets.Handle);

        public void ToggleNoGravity(bool isEnabled)
        {
            chrInsService.ToggleNoGravity(GetPlayerIns(), isEnabled);
        }

        private void SetNoGravity(nint playerIns, bool on) =>
            memoryService.SetBitValue(
                playerIns + Offsets.WorldChrMan.PlayerInsOffsets.NoGravity,
                Offsets.WorldChrMan.PlayerInsOffsets.NoGravityBit,
                on);


        public int GetCurrentAnimation() => chrInsService.GetCurrentAnimation(GetPlayerIns());

        private int CalculateLevelUpCost(int nextLevel)
        {
            float baseLevel = nextLevel + BaseLevelOffset;
            float adjustedLevel = Math.Max(0f, baseLevel - LevelUpIncreaseInterval);
            float cost = baseLevel * baseLevel
                                   * (LevelUpCostIncrease * adjustedLevel + InitialLevelUpCost)
                         + InitialLevelUpOffset;

            return (int)cost;
        }

        private nint GetGameDataPtr() =>
            memoryService.FollowPointers(Offsets.GameDataMan.Base, [Offsets.GameDataMan.PlayerGameData], true);

        private nint GetChrDataPtr() =>
            memoryService.FollowPointers(Offsets.WorldChrMan.Base,
                [Offsets.WorldChrMan.PlayerIns, ..Offsets.ChrIns.ChrDataModule], true);

        private nint GetChrPhysicsPtr() =>
            memoryService.FollowPointers(Offsets.WorldChrMan.Base,
                [Offsets.WorldChrMan.PlayerIns, ..Offsets.ChrIns.ChrPhysicsModule], true);

        private nint GetChrInsFlagsPtr() =>
            memoryService.FollowPointers(Offsets.WorldChrMan.Base,
                [Offsets.WorldChrMan.PlayerIns, Offsets.ChrIns.Flags], false);

        private nint GetChrSkillModulePtr() =>
            memoryService.FollowPointers(Offsets.WorldChrMan.Base,
                [Offsets.WorldChrMan.PlayerIns, ..Offsets.ChrIns.ChrSkillModule], true);

        private nint GetChrMixCraftMagicPtr() => memoryService.FollowPointers(Offsets.WorldChrMan.Base,
            [Offsets.WorldChrMan.PlayerIns, ..Offsets.ChrIns.ChrMixcraftMagicModule], true);

        private Position GetPlayerPosition()
        {
            var playerIns = GetPlayerIns();
            var physicsPtr = GetChrPhysicsPtr();
            return new Position(GetBlockId(), Vector3.Zero, 0f)
            {
                WorldCoords = ReadWorldCoords(playerIns, physicsPtr),
                Orientation =
                    memoryService.Read<Vector4>(physicsPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.Orientation)
            };
        }

        public void ToggleNoRoll(bool isEnabled)
        {
            actionRequestService.ToggleNoRoll(isEnabled);
        }
    }
}