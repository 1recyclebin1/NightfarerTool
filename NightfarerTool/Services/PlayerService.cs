using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading;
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
        IParamService paramService,
        IChrInsService chrInsService,
        IActionRequestService actionRequestService) : IPlayerService
    {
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
            var position = GetPlayerPosition();
            _positions[index] = position;
#if debug
            Console.WriteLine(
                $"Save[{index}] Block: {position.BlockId:X8}, " +
                $"Coords: {position.Coords}, Angle: {position.Angle}");
#endif
        }


        private nint NearbyRestoreCode =>
            CodeCaveOffsets.Base + (int)CodeCaveOffsets.NearbyRestore.Code;

        private nint NearbyRestoreRequest =>
            CodeCaveOffsets.Base + (int)CodeCaveOffsets.NearbyRestore.Request;


        private bool EnsureNearbyRestoreHookInstalled()
        {
            var code = NearbyRestoreCode;
            var request = NearbyRestoreRequest;
            var origin = Offsets.Hooks.ProcessNearbyRestore;

            if (hookManager.IsHookInstalled(code))
                return true;

            if (CodeCaveOffsets.Base == 0 || origin == 0)
                return false;

            var bytes = AsmLoader.GetAsmBytes(AsmScript.WarpPlayer);

            AsmHelper.WriteAbsoluteAddresses(bytes, new[]
            {
                (request, 0x238),
                (Offsets.FieldArea.Base, 0x240),
                (Offsets.WorldChrMan.Base, 0x248),
                (Offsets.Functions.MapToSceneCoords, 0x250),
                (Offsets.Functions.WarpPlayer, 0x258),
                (Offsets.CSHavokMan.Base, 0x260), // CSHavokMan global
                (Offsets.Functions.TestFloor, 0x268) // TestFloor
            });

            AsmHelper.WriteRelativeOffset(
                bytes, code + 0x231, origin + 5, 5, 0x232);

            memoryService.WriteBytes(request, new byte[0x100]);
            memoryService.WriteBytes(code, bytes);

            hookManager.InstallHook(
                code,
                origin,
                [0x90, 0x48, 0x89, 0x5D, 0xD7]);


            return true;
        }

        private nint MultiplayerWorkCode =>
            CodeCaveOffsets.Base + (int)CodeCaveOffsets.MultiplayerGuard.WorkerCode;

        private nint MultiplayerWorkRequest =>
            CodeCaveOffsets.Base + (int)CodeCaveOffsets.MultiplayerGuard.WorkerRequest;

        private bool EnsureMultiplayerWorkerInstalled()
        {
            nint worker = MultiplayerWorkCode;
            nint origin = Offsets.Hooks.ProcessMultiplayer;
            if (CodeCaveOffsets.Base == 0 || origin == 0)
                return false;
            if (hookManager.IsHookInstalled(worker)) return true;

            byte[] original = [0x48, 0x8D, 0x54, 0x24, 0x20];
            if (!memoryService.ReadBytes(origin, original.Length).SequenceEqual(original))
                return false;

            var bytes = AsmLoader.GetAsmBytes(AsmScript.MultiplayerGameThread);
            AsmHelper.WriteAbsoluteAddresses(bytes, new[]
            {
                (MultiplayerWorkRequest, 0xD8),
                (origin + original.Length, 0xE0)
            });

            memoryService.WriteBytes(MultiplayerWorkRequest, new byte[0x50]);
            memoryService.WriteBytes(worker, bytes);
            hookManager.InstallHook(worker, origin, original);
            return true;
        }

        public bool? TryGetSteamFriend(ulong steamId)
        {
            var process = memoryService.TargetProcess;
            if (process == null || !EnsureMultiplayerWorkerInstalled()) return false;

            nint request = MultiplayerWorkRequest;
            int state = memoryService.Read<int>(request + 0x04);
            if (state == 1) return null;

            if (state is 2 or 3 or 4)
            {
                ulong completedId = memoryService.Read<ulong>(request + 0x38);
                memoryService.Write(request + 0x04, 0);
                if (completedId == steamId) return state == 2;
            }

            if (memoryService.Read<nint>(request + 0x40) == 0)
            {
                var steam = process.Modules.Cast<ProcessModule>().FirstOrDefault(module =>
                    string.Equals(module.ModuleName, "steam_api64.dll", StringComparison.OrdinalIgnoreCase));
                if (steam == null) return false;

                nint getFriends = FindSteamExport(steam.BaseAddress, "SteamAPI_SteamFriends_v017");
                nint hasFriend = FindSteamExport(steam.BaseAddress, "SteamAPI_ISteamFriends_HasFriend");
                if (getFriends == 0 || hasFriend == 0) return false;

                memoryService.Write(request + 0x48, hasFriend);
                memoryService.Write(request + 0x40, getFriends);
            }

            memoryService.Write(request + 0x38, steamId);
            memoryService.Write(request + 0x04, 1);
            return null;
        }

        public void UninstallPlayerUpdateHooks()
        {
            if (!memoryService.IsAttached || CodeCaveOffsets.Base == 0) return;

            hookManager.UninstallHook(MultiplayerWorkCode);
            hookManager.UninstallHook(NearbyRestoreCode);
        }

        private nint FindSteamExport(nint module, string name)
        {
            int peOffset = memoryService.Read<int>(module + 0x3C);
            nint pe = module + peOffset;
            if (peOffset <= 0 || memoryService.Read<uint>(pe) != 0x4550 ||
                memoryService.Read<ushort>(pe + 0x18) != 0x20B)
                return 0;

            int exportRva = memoryService.Read<int>(pe + 0x88);
            int exportSize = memoryService.Read<int>(pe + 0x8C);
            if (exportRva <= 0 || exportSize <= 0) return 0;

            nint exports = module + exportRva;
            int functionCount = memoryService.Read<int>(exports + 0x14);
            int nameCount = memoryService.Read<int>(exports + 0x18);
            nint functions = module + memoryService.Read<int>(exports + 0x1C);
            nint names = module + memoryService.Read<int>(exports + 0x20);
            nint ordinals = module + memoryService.Read<int>(exports + 0x24);
            byte[] expected = Encoding.ASCII.GetBytes(name + "\0");

            int first = 0;
            int last = nameCount - 1;
            while (first <= last)
            {
                int index = first + (last - first) / 2;
                int nameRva = memoryService.Read<int>(names + index * 4);
                byte[] actual = memoryService.ReadBytes(module + nameRva, expected.Length);
                int comparison = 0;
                for (int i = 0; i < expected.Length && comparison == 0; i++)
                    comparison = actual[i].CompareTo(expected[i]);

                if (comparison < 0)
                {
                    first = index + 1;
                    continue;
                }

                if (comparison > 0)
                {
                    last = index - 1;
                    continue;
                }

                ushort ordinal = memoryService.Read<ushort>(ordinals + index * 2);
                if (ordinal >= functionCount) return 0;

                int rva = memoryService.Read<int>(functions + ordinal * 4);
                if (rva <= 0 || (rva >= exportRva && rva - exportRva < exportSize)) return 0;
                return module + rva;
            }

            return 0;
        }

        public bool
            MoveToPositionNearby(Position position,
                bool snapToGround =
                    false) // it's called "nearby" but it's basically a warp anywhere on the overworld/expedition map 
        {
            if (!EnsureNearbyRestoreHookInstalled())
                return false;

            var request = NearbyRestoreRequest;

            var playerIns = GetPlayerIns();
            var fieldArea = memoryService.Read<nint>(Offsets.FieldArea.Base);

            if (playerIns == 0 || fieldArea == 0)
                return false;

            memoryService.Write(request + 0x04, snapToGround ? (byte)1 : (byte)0);
            memoryService.Write(request + 0x0C, 5f); // probe origin
            memoryService.Write(request + 0x10, position.BlockId);
            memoryService.Write(request + 0x14, position.Coords);
            memoryService.Write(request + 0x20, new Vector4(0f, position.Angle, 0f, 0f));
            memoryService.Write(request + 0x40, playerIns);
            memoryService.Write(request + 0x48, fieldArea);

            memoryService.Write(request + 0x50, 200f); // downward probe
            memoryService.Write(request + 0x54, 0.15f); // above ground hit
            memoryService.Write(request + 0x58, 0x04000016); // floor-query

            memoryService.Write(request, 1); // 1 = pending warp state
            return true;
        }

        private bool RequiresLoadingWarp(uint currentMap, uint destinationMap)
        {
            int currentArea = (int)(currentMap >> 24);
            int destinationArea = (int)(destinationMap >> 24);

            return currentMap != destinationMap &&
                   (currentArea < 20 || destinationArea < 20);
        }

        public bool RestorePos(int index, out bool requiresLoading)
        {
            var position = _positions[index];
            requiresLoading = RequiresLoadingWarp(GetBlockId(), position.BlockId);

            if (requiresLoading)
            {
                MoveToPosition(position);
                return true;
            }

            return MoveToPositionNearby(position);
        }

        public void MoveToPosition(Position position)
        {
            var gameMan = memoryService.Read<nint>(Offsets.GameMan.Base);

            memoryService.Write(
                gameMan + Offsets.GameMan.WarpPositionBlockId,
                position.BlockId);

            memoryService.Write(
                gameMan + Offsets.GameMan.WarpPosition,
                position.Coords);

            memoryService.Write(
                gameMan + Offsets.GameMan.WarpRotation,
                new Vector4(0f, position.Angle, 0f, 0f));

            memoryService.Write(
                gameMan + Offsets.GameMan.WarpSpawnId,
                0);

            memoryService.Write(
                gameMan + Offsets.GameMan.UseWarpPosition,
                (byte)1);

            memoryService.Write(
                gameMan + Offsets.GameMan.WarpBlockId,
                position.BlockId);

            memoryService.Write(
                gameMan + Offsets.GameMan.RequestWarp,
                (byte)1);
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
            var position = chrInsService.GetChrInsMapCoords(playerIns);

            position.WorldCoords = ReadWorldCoords(playerIns, physicsPtr);

            var orientation = memoryService.Read<Vector4>(
                physicsPtr +
                (int)Offsets.ChrIns.ChrPhysicsOffsets.Orientation);

            position.Angle = -(float)System.Math.Atan2(
                2f * (orientation.X * orientation.Z -
                      orientation.W * orientation.Y),
                1f - 2f * (orientation.Y * orientation.Y +
                           orientation.Z * orientation.Z));

            return position;
        }

        public void ToggleNoRoll(bool isEnabled)
        {
            actionRequestService.ToggleNoRoll(isEnabled);
        }
    }
}