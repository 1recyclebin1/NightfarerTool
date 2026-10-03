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
                (memoryService.Read<nint>(Offsets.VirtualMemFlag.Base), 0x4 + 2 ),
                ((nint) eventId, 0xE + 2),
                (flagValue ? 1 : 0, 0x18 + 2),
                (Offsets.Functions.SetEvent, 0x22 + 2)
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
                (memoryService.Read<nint>(Offsets.VirtualMemFlag.Base), 0x0 + 2),
                ((nint) flagId, 0xA + 2),
                (Offsets.Functions.GetEvent, 0x18 + 2),
                (result, 0x28 + 2)
            ]);

            memoryService.AllocateAndExecute(bytes);
            return memoryService.Read<byte>(result) == 1;
        }

        public void PatchEventEnable()
        {
            memoryService.WriteBytes(Offsets.Patches.CanDrawEvents1, [0xB0, 0x01]);
            memoryService.WriteBytes(Offsets.Patches.CanDrawEvents2, [0xB0, 0x01]);
        }

        public void ToggleDrawEvents(bool isEnabled)
        {
            var ptr = memoryService.Read<nint>(Offsets.CSDbgEvent.Base) + Offsets.CSDbgEvent.DrawEvent;
            memoryService.Write(ptr, isEnabled);
        }

        public void ToggleDisableEvents(bool isEnabled)
        {
            var ptr = memoryService.Read<nint>(Offsets.CSDbgEvent.Base) + Offsets.CSDbgEvent.DisableEvent;
            memoryService.Write(ptr, isEnabled);
        }

        public bool AreAllEventsTrue(long[] eventToCheck) => eventToCheck.All(GetEvent);
        
        public void ToggleEvent(long eventId) => SetEvent(eventId, !GetEvent(eventId));

        public void ToggleEvents(IEnumerable<long> eventIds)
        {
            foreach (var eventId in eventIds)
                SetEvent(eventId, !GetEvent(eventId));
        }
        
        public void ToggleEventLogger(bool isEnabled)
        {
            var code = CodeCaveOffsets.Base + CodeCaveOffsets.EventLogCode;
            if (isEnabled)
            {
                var bytes = AsmLoader.GetAsmBytes(AsmScript.EventLogHook);
                var writeIndex = CodeCaveOffsets.Base + CodeCaveOffsets.EventLogWriteIndex;
                var buffer = CodeCaveOffsets.Base + CodeCaveOffsets.EventLogBuffer;
                var hookLoc = Offsets.Functions.SetEvent;
                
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