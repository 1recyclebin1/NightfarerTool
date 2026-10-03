// 

using NightfarerTool.Enums;
using NightfarerTool.GameIds;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Utilities;
using static NightfarerTool.GameIds.Emevd;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services;

public class EmevdService(IMemoryService memoryService) : IEmevdService
{
    public void ExecuteEmevdCommand(Emevd.EmevdCommand command)
    {
        var args = CodeCaveOffsets.Base + CodeCaveOffsets.EmevdArgs;
        memoryService.WriteBytes(args, command.ParamData);
        
        var bytes = AsmLoader.GetAsmBytes(AsmScript.ExecuteEmevdCommand);
        AsmHelper.WriteAbsoluteAddresses(bytes, new []
        {
            (Offsets.Functions.EmkEventInsCtor, 0x67 + 2),
            (args, 0x95 + 2),
            (Offsets.CSEmkSystem.Base, 0xA9 + 2),
            (Offsets.Functions.EmevdSwitch, 0xC0 + 2)
        });
        
        AsmHelper.WriteImmediateDwords(bytes, new []
        {
            (command.GroupId, 0x7A + 2),
            (command.CommandId, 0x80 + 3)
        });
        memoryService.AllocateAndExecute(bytes);
        
        memoryService.WriteBytes(args, new byte[command.ParamData.Length]);
    }
}