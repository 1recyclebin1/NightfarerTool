// 

using System;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services;

public class DlcService(IMemoryService memoryService) : IDlcService
{
    
  //  public void CheckDlc()
  //  {
 //       var flags = memoryService.Read<nint>(Offsets.CsDlcImp.Base) + Offsets.CsDlcImp.ByteFlags;
 //       IsDlcAvailable = memoryService.Read<byte>(flags + (int)Offsets.CsDlcImp.Flags.DlcCheck) == 1;
 //       PreOrderBaseGesture = memoryService.Read<byte>(flags + (int)Offsets.CsDlcImp.Flags.DlcCheck) == 0;
 //       PreOrderDlcGesture = memoryService.Read<byte>(flags + (int)Offsets.CsDlcImp.Flags.DlcCheck) == 2;
 //   }

 //   public bool IsDlcAvailable { get; private set; }
 //   public bool PreOrderBaseGesture { get; private set; }
 //   public bool PreOrderDlcGesture { get; private set; }
}