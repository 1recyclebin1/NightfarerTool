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
        private const float LongDistanceRestore = 500f;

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

            var blockId = memoryService.Read<uint>(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentBlockId);
            var mapCoords =
                memoryService.Read<Vector3>(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentMapCoords);
            var angle = memoryService.Read<float>(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentMapAngle);
            var localCoords =
                memoryService.Read<Vector3>(GetChrPhysicsPtr() + (int)Offsets.ChrIns.ChrPhysicsOffsets.Coords);

            return new MapLocation(blockId, localCoords, mapCoords, angle);
        }

        public Vector3 GetPlayerPos() => chrInsService.GetLocalCoords(GetPlayerIns());
        public void SetPlayerPos(Vector3 pos) => chrInsService.SetLocalCoords(GetPlayerIns(), pos);

        public void SavePos(int index)
        {
            var posToSave = _positions[index];
            var playerIns = GetPlayerIns();
            posToSave.BlockId =
                memoryService.Read<uint>(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentBlockId);
            posToSave.Coords =
                memoryService.Read<Vector3>(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentMapCoords);
            posToSave.Angle =
                memoryService.Read<float>(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentMapAngle);
        }

        public void RestorePos(int index)
        {
            var savedPos = _positions[index];
            var currentPos = GetPlayerPosition();

            uint currentArea = (currentPos.BlockId >> 24) & 0xFF;
            uint savedArea = (savedPos.BlockId >> 24) & 0xFF;

            if (currentArea == savedArea)
            {
                var currentAbsolute = PositionUtils.ToAbsolute(currentPos.Coords, currentPos.BlockId);
                var savedAbsolute = PositionUtils.ToAbsolute(savedPos.Coords, savedPos.BlockId);
                var delta = savedAbsolute - currentAbsolute;

                var physicsPtr = GetChrPhysicsPtr();
                var coordsPtr = physicsPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.Coords;
                var isLongDistance = delta.Length() > LongDistanceRestore;

                if (isLongDistance)
                    memoryService.Write(physicsPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.NoGravity, true);

                memoryService.Write(coordsPtr, memoryService.Read<Vector3>(coordsPtr) + delta);
                memoryService.Write(GetPlayerIns() + Offsets.WorldChrMan.PlayerInsOffsets.CurrentMapAngle,
                    savedPos.Angle);

                if (isLongDistance)
                {
                    _ = Task.Run(async () =>
                    {
                        await Task.Delay(1000);
                        memoryService.Write(physicsPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.NoGravity, false);
                    });
                }
            }

            else
            {
                _ = Task.Run(() => travelService.WarpToBlockId(savedPos));
            }
        }

        public void MoveToPosition(Position targetPosition)
        {
            var currentPos = GetPlayerPosition();

            uint currentArea = (currentPos.BlockId >> 24) & 0xFF;
            uint savedArea = (targetPosition.BlockId >> 24) & 0xFF;

            Vector3 targetAbsolute;
            if (currentArea == savedArea)
            {
                targetAbsolute = PositionUtils.ToAbsolute(targetPosition.Coords, targetPosition.BlockId);
            }
            else
            {
                targetAbsolute = LegacyConv(targetPosition);
            }

            var currentAbsolute = PositionUtils.ToAbsolute(currentPos.Coords, currentPos.BlockId);
            var delta = targetAbsolute - currentAbsolute;

            var physicsPtr = GetChrPhysicsPtr();
            var coordsPtr = physicsPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.Coords;

            var playerIns = GetPlayerIns();


            bool wasPlayerNoDeathEnabled = IsChrDbgFlagEnabled(Offsets.ChrDbgFlags.PlayerNoDeath);
            bool wasPlayerNoDamageEnabled = chrInsService.IsNoDamageEnabled(playerIns);


            ToggleDebugFlag(Offsets.ChrDbgFlags.PlayerNoDeath, true);
            chrInsService.ToggleNoDamage(playerIns, true);

            memoryService.Write(physicsPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.NoGravity, true);

            memoryService.Write(coordsPtr, memoryService.Read<Vector3>(coordsPtr) + delta);
            memoryService.Write(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentMapAngle,
                targetPosition.Angle);

            _ = Task.Run(async () =>
            {
                await Task.Delay(1000);
                memoryService.Write(physicsPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.NoGravity, false);
            });

            ToggleDebugFlag(Offsets.ChrDbgFlags.PlayerNoDeath, wasPlayerNoDeathEnabled);
            chrInsService.ToggleNoDamage(playerIns, wasPlayerNoDamageEnabled);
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

            (int tableIndex, int slotIndex) = ParamIndices.All["WorldMapLegacyConvParam"];
            var row = paramService.GetParamRowByMatchingBytes(
                tableIndex, slotIndex, src, 0x4);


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
            var hook = Offsets.Hooks.InfinitePoise;
            var bytes = AsmLoader.GetAsmBytes(AsmScript.InfinitePoise);

            var originalBytes = OriginalBytesByPatch.InfinitePoise.GetOriginal();
            Array.Copy(originalBytes, 0, bytes, 0, originalBytes.Length);


            var patchSpecificPlayerIns = Offsets.WorldChrMan.PlayerIns;
            AsmHelper.WriteImmediateDwords(bytes, new[]
            {
                (patchSpecificPlayerIns, 0xF + 3),
                (patchSpecificPlayerIns, 0x18 + 3)
            });

            AsmHelper.WriteRelativeOffsets(bytes, new[]
            {
                (code + 0x8, Offsets.WorldChrMan.Base, 7, 0x8 + 3),
                (code + 0x3D, Offsets.WorldChrMan.Base, 7, 0x3D + 3),
                (code + 0x53, Offsets.Functions.GetChrInsByEntityId, 5, 0x53 + 1),
                (code + 0x6A, hook + 0x7, 5, 0x6A + 1)
            });

            memoryService.WriteBytes(code, bytes);

            hookManager.InstallHook(code, hook, originalBytes);
        }

        private void HookGrab(nint noGrabCode)
        {
            var hook = Offsets.Hooks.NoGrab;
            var skipGrabJmpLoc = hook + 0x95;
            var codeBytes = AsmLoader.GetAsmBytes(AsmScript.NoGrab);

            AsmHelper.WriteImmediateDwords(codeBytes, new[] { (Offsets.WorldChrMan.PlayerIns, 0x8 + 3) });

            AsmHelper.WriteRelativeOffsets(codeBytes, new[]
            {
                (noGrabCode + 0x1, Offsets.WorldChrMan.Base, 7, 0x1 + 3),
                (noGrabCode + 0x14, skipGrabJmpLoc, 6, 0x14 + 2),
                (noGrabCode + 0x23, hook + 0x9, 5, 0x23 + 1)
            });
            memoryService.WriteBytes(noGrabCode, codeBytes);
            hookManager.InstallHook(noGrabCode, hook, new byte[]
                { 0x41, 0x8B, 0x56, 0x44, 0x48, 0x8D, 0x4C, 0x24, 0x40 });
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

        public void ToggleInfiniteStamina(bool isInfiniteStaminaEnabled)
        {
            chrInsService.ToggleInfiniteStamina(GetPlayerIns(), isInfiniteStaminaEnabled);
        }

        public void ToggleInfiniteFp(bool isInfiniteFpEnabled)
        {
            chrInsService.ToggleInfiniteFp(GetPlayerIns(), isInfiniteFpEnabled);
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
            hookManager.InstallHook(code, Offsets.Hooks.PlayerLockHp, [0x48, 0x89, 0x5C, 0x24, 0x18]);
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


        public void GiveRunes(int runes)
        {
            var bytes = AsmLoader.GetAsmBytes(AsmScript.GiveRunes);
            var playerGameData =
                memoryService.Read<nint>(memoryService.Read<nint>(Offsets.GameDataMan.Base) +
                                         Offsets.GameDataMan.PlayerGameData);
            AsmHelper.WriteAbsoluteAddresses(bytes, new[]
            {
                (playerGameData, 0x0 + 2),
                (runes, 0xA + 2),
                (Offsets.Functions.GiveRunes, 0x14 + 2)
            });

            memoryService.AllocateAndExecute(bytes);
        }

        public int GetRuneLevel() =>
            memoryService.Read<int>(GetGameDataPtr() + (int)Offsets.GameDataMan.PlayerGameDataOffsets.RuneLevel);

        public void SetRuneLevel(int level)
        {
            var bytes = AsmLoader.GetAsmBytes(AsmScript.SetLevel);

            AsmHelper.WriteAbsoluteAddresses(bytes, new[]
            {
                (GetGameDataPtr(), 6), // PlayerGameData
                (Offsets.Functions.SetLevel, 26), // function ptr
                (GetGameDataPtr(), 38),
                (Offsets.Functions.RecalcStats, 48)
            });

            AsmHelper.WriteImmediateQword(bytes, level, 16); // level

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

        public long GetHandle() =>
            memoryService.Read<long>(GetPlayerIns() + Offsets.WorldChrMan.PlayerInsOffsets.Handle);

        public void ToggleNoGravity(bool isEnabled)
        {
            chrInsService.ToggleNoGravity(GetPlayerIns(), isEnabled);
        }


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

        private Position GetPlayerPosition()
        {
            var playerIns = GetPlayerIns();

            uint currentBlockId =
                memoryService.Read<uint>(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentBlockId);

            var coords = memoryService.Read<Vector3>(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentMapCoords);
            var angle = memoryService.Read<float>(playerIns + Offsets.WorldChrMan.PlayerInsOffsets.CurrentMapAngle);

            return new Position(currentBlockId, coords, angle);
        }

        public void ToggleNoRoll(bool isEnabled)
        {
            actionRequestService.ToggleNoRoll(isEnabled);
        }
    }
}