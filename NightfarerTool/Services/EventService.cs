using System;
using System.Collections.Generic;
using System.Linq;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Utilities;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services
{
    public class EventService(IMemoryService memoryService, HookManager hookManager) : IEventService
    {
        
        public void SetEvent(long eventId, bool flagValue)
        {
            var bytes = AsmLoader.GetAsmBytes(AsmScript.SetEvent);
            AsmHelper.WriteAbsoluteAddresses(bytes, [
                (memoryService.Read<nint>(VirtualMemFlag.Base), 0x4 + 2 ),
                ((nint) eventId, 0xE + 2),
                (flagValue ? 1 : 0, 0x18 + 2),
                (Functions.SetEvent, 0x22 + 2)
            ]);
            memoryService.AllocateAndExecute(bytes);
        }

        public void SetEvents(IEnumerable<long> eventIds, bool flagValue)
        {
            foreach (var eventId in eventIds)
                SetEvent(eventId, flagValue);
        }

        public bool GetEvent(long flagId)
        {
            var result = CodeCaveOffsets.Base + CodeCaveOffsets.GetEventResult;
            var bytes = AsmLoader.GetAsmBytes(AsmScript.GetEvent);
            AsmHelper.WriteAbsoluteAddresses(bytes, [
                (memoryService.Read<nint>(VirtualMemFlag.Base), 0x0 + 2),
                ((nint) flagId, 0xA + 2),
                (Functions.GetEvent, 0x18 + 2),
                (result, 0x28 + 2)
            ]);

            memoryService.AllocateAndExecute(bytes);
            return memoryService.Read<byte>(result) == 1;
        }

        public void PatchEventEnable()
        {
            memoryService.WriteBytes(Patches.CanDrawEvents1, [0xB0, 0x01]);
            memoryService.WriteBytes(Patches.CanDrawEvents2, [0xB0, 0x01]);
        }

        public void ToggleDrawEvents(bool isEnabled)
        {
            var ptr = memoryService.Read<nint>(CSDbgEvent.Base) + CSDbgEvent.DrawEvent;
            memoryService.Write(ptr, isEnabled);
        }

        public void ToggleDisableEvents(bool isEnabled)
        {
            var ptr = memoryService.Read<nint>(CSDbgEvent.Base) + CSDbgEvent.DisableEvent;
            memoryService.Write(ptr, isEnabled);
        }

        public void ToggleUnlockEverdarks(bool isEnabled)
        {
            if (Patches.UnlockEverdarks <= memoryService.BaseAddress) return;
            memoryService.WriteBytes(Patches.UnlockEverdarks, isEnabled ? [0x90, 0x90] : [0x74, 0x07]);
        }

        private readonly Dictionary<nint, byte[]> _savedRewardParamRows = new();

        public void ToggleDisableRunRewards(bool isEnabled)
        {
            if (Functions.GiveMurks > memoryService.BaseAddress)
                memoryService.WriteBytes(Functions.GiveMurks, isEnabled ? [0xC3] : [0x44]);
            if (Functions.GiveSovereignSigils > memoryService.BaseAddress)
                memoryService.WriteBytes(Functions.GiveSovereignSigils, isEnabled ? [0xC3] : [0x44]);

            ToggleSessionRewardParams(isEnabled);
        }

        private void ToggleSessionRewardParams(bool disable)
        {
            if (!disable)
            {
                foreach (var kvp in _savedRewardParamRows)
                    memoryService.WriteBytes(kvp.Key, kvp.Value);
                _savedRewardParamRows.Clear();
                return;
            }

            if (SoloParamRepositoryImp.Base <= memoryService.BaseAddress) return;
            var repo = memoryService.Read<nint>(SoloParamRepositoryImp.Base);
            if (repo == 0) return;

            // Zero out SessionRewardCommonParam (246) & SessionRewardByModeRankParam (247)
            // so end-of-run Murk, multipliers, and Relic ItemLots are all suppressed
            int[] rewardTables = [(int)Param.SessionRewardCommonParam, (int)Param.SessionRewardByModeRankParam];
            foreach (var tableIndex in rewardTables)
            {
                var tableBase = repo + tableIndex * 0x48;
                var resCap = memoryService.Read<nint>(tableBase + 0x88);
                if (resCap == 0) continue;
                var hdr = memoryService.Read<nint>(resCap + 0x80);
                if (hdr == 0) continue;
                var pdata = memoryService.Read<nint>(hdr + 0x80);
                if (pdata == 0) continue;

                ushort rowCount = memoryService.Read<ushort>(pdata + 0x0A);
                if (rowCount == 0 || rowCount > 64) continue;
                var descBase = pdata + 0x40;

                // Infer row stride from adjacent rows (fallback: 32 for table 246, 64 for table 247)
                int defaultRowSize = tableIndex == (int)Param.SessionRewardCommonParam ? 32 : 64;
                int rowSize = defaultRowSize;
                if (rowCount >= 2)
                {
                    long off0 = memoryService.Read<long>(descBase + 0x08);
                    long off1 = memoryService.Read<long>(descBase + 0x18 + 0x08);
                    if (off1 > off0 && off1 - off0 <= 256)
                        rowSize = (int)(off1 - off0);
                }

                var zeros = new byte[rowSize];
                for (int i = 0; i < rowCount; i++)
                {
                    long dataOff = memoryService.Read<long>(descBase + i * 0x18 + 0x08);
                    nint rowAddr = pdata + (nint)dataOff;
                    if (!_savedRewardParamRows.ContainsKey(rowAddr))
                        _savedRewardParamRows[rowAddr] = memoryService.ReadBytes(rowAddr, rowSize);
                    memoryService.WriteBytes(rowAddr, zeros);
                }
            }
        }

        public bool AreAllEventsTrue(long[] eventToCheck) => eventToCheck.All(GetEvent);
        
        public void ToggleEvent(long eventId) => SetEvent(eventId, !GetEvent(eventId));

        public void ToggleEvents(IEnumerable<long> eventIds)
        {
            foreach (var eventId in eventIds)
                ToggleEvent(eventId);
        }
        
        public void ToggleEventLogger(bool isEnabled)
        {
            var code = CodeCaveOffsets.Base + CodeCaveOffsets.EventLogCode;
            if (isEnabled)
            {
                var bytes = AsmLoader.GetAsmBytes(AsmScript.EventLogHook);
                var writeIndex = CodeCaveOffsets.Base + CodeCaveOffsets.EventLogWriteIndex;
                var buffer = CodeCaveOffsets.Base + CodeCaveOffsets.EventLogBuffer;
                var hookLoc = Functions.SetEvent;
                
                AsmHelper.WriteRelativeOffsets(bytes, [
                (code + 0x8, writeIndex, 6, 0x8 + 2),
                (code + 0x13, buffer, 7, 0x13 + 3),
                (code + 0x2B, writeIndex, 6, 0x2B + 2),
                (code + 0x34, hookLoc + 0x5, 5, 0x34 + 1)
                ]);
                
                memoryService.WriteBytes(code, bytes);
                hookManager.InstallHook(code, hookLoc, [0x48, 0x89, 0x5C, 0x24, 0x08]);
            }
            else
            {
                hookManager.UninstallHook(code);
            }
        }
    }
}