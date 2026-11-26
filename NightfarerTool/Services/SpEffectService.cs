// 

using System;
using System.Collections.Generic;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Models;
using NightfarerTool.Utilities;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services;

public class SpEffectService(IMemoryService memoryService) : ISpEffectService
{
    private const int SpEffectEntrySize = 0x58;
    
    public void ApplySpEffect(nint chrIns, uint spEffectId)
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.SetSpEffect);
        AsmHelper.WriteAbsoluteAddresses(bytes, new[]
        {
            (chrIns, 0x0 + 2),
            (Functions.SetSpEffect, 0x1B + 2)
        });
        AsmHelper.WriteImmediateQword(bytes, spEffectId, 0x0C);
        memoryService.AllocateAndExecute(bytes);
    }

    public void RemoveSpEffect(nint chrIns, uint spEffectId)
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.RemoveSpEffect);
        AsmHelper.WriteAbsoluteAddresses(bytes, new[]
        {
            (chrIns, 0x0 + 2),
            (Functions.FindAndRemoveSpEffect, 0x14 + 2)
        });
        AsmHelper.WriteImmediateQword(bytes, spEffectId, 0x0C);
        memoryService.AllocateAndExecute(bytes);
        
    }

    public bool HasSpEffect(nint chrIns, uint spEffectId)
    {
        var specialEffect = memoryService.Read<nint>(chrIns + ChrIns.SpecialEffect);
        var current = memoryService.Read<nint>(specialEffect + (int) ChrIns.SpecialEffectOffsets.Head);
        
        while (current != 0)
        {
            if (memoryService.Read<uint>(current + (int)ChrIns.SpEffectEntry.Id) == spEffectId) return true;
            current = memoryService.Read<nint>(current + (int)ChrIns.SpEffectEntry.Next);
        }
        return false;
    }

    public List<SpEffectEntry> GetActiveSpEffectList(nint chrIns)
    {
        var spEffectList = new List<SpEffectEntry>();
        var specialEffect = memoryService.Read<nint>(chrIns + ChrIns.SpecialEffect);
        var current = memoryService.Read<nint>(specialEffect + (int) ChrIns.SpecialEffectOffsets.Head);
        
        while (current != 0)
        {
            var entry = new MemoryBlock(memoryService.ReadBytes(current, SpEffectEntrySize));
    
            int id = entry.Get<int>((int)ChrIns.SpEffectEntry.Id);
            float timeLeft = entry.Get<float>((int)ChrIns.SpEffectEntry.TimeLeft);
            float duration = entry.Get<float>((int)ChrIns.SpEffectEntry.Duration);
            nint paramData = entry.Get<nint>(0);
            nint next = entry.Get<nint>((int)ChrIns.SpEffectEntry.Next);
    
            ushort stateInfo = memoryService.Read<ushort>(paramData + (int)ChrIns.SpEffectParamData.StateInfo);
    
            spEffectList.Add(new SpEffectEntry(id, timeLeft, duration, stateInfo));
            current = next;
        }
        
        return spEffectList;
    }
}