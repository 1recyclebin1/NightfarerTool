// 

using System;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services;

public class DlcService(IMemoryService memoryService) : IDlcService
{
    
    public void CheckDlc()
    {
        var flags = memoryService.Read<nint>(Offsets.CsDlcImp.Base) + Offsets.CsDlcImp.ByteFlags;
        IsPreOrderGestureAvailable = memoryService.Read<byte>(flags + (int)Offsets.CsDlcImp.Flags.PreOrderGestureCheck) == 1;
        IsDlcAvailable = memoryService.Read<byte>(flags + (int)Offsets.CsDlcImp.Flags.DlcCheck) == 1;
    }

    public bool IsPreOrderGestureAvailable { get; private set; }
    public bool IsDlcAvailable { get; private set; }
}