// 

using System;
using NightfarerTool.Enums;
using NightfarerTool.GameIds;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Utilities;
using static NightfarerTool.GameIds.EzState;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services;

public class EzStateService(IMemoryService memoryService) : IEzStateService
{
    private bool _npcTalkCreated;

    public void ExecuteTalkCommand(EzState.TalkCommand command) => ExecuteTalkCommand(command, 0);

    public void ExecuteTalkCommand(EzState.TalkCommand command, long chrHandle)
    {
        var code = CodeCaveOffsets.Base + CodeCaveOffsets.EzStateTalkCode;
        var paramsLoc = CodeCaveOffsets.Base + CodeCaveOffsets.EzStateTalkParams;

        for (int i = 0; i < command.Params.Length; i++)
        {
            memoryService.Write(paramsLoc + i * 4, command.Params[i]);
        }

        var bytes = AsmLoader.GetAsmBytes(AsmScript.ExecuteTalkCommand);
        AsmHelper.WriteImmediateQword(bytes, chrHandle, 0x5A);
        AsmHelper.WriteAbsoluteAddresses(bytes, new[]
        {
            (Offsets.Functions.ExternalEventTempCtor, 0x2A),
            (paramsLoc, 0x75),
            (Offsets.Functions.ExecuteTalkCommand, 0xD5)
        });

        AsmHelper.WriteImmediateDwords(bytes, new[]
        {
            (command.CommandId, 0x24),
            (command.Params.Length, 0x67)
        });


        memoryService.WriteBytes(code, bytes);
        memoryService.RunThread(code);
    }

    public EzState.EnvQueryResult EnvQuery(int commandId, params EzState.EnvQueryParam[] args)
    {
        EnsureNpcTalkCreated();

        var paramCount = 1 + args.Length;

        var stackBase = CodeCaveOffsets.Base + CodeCaveOffsets.EnvParams;
        BuildStack(stackBase, commandId, args);

        var result = CodeCaveOffsets.Base + CodeCaveOffsets.EnvQueryResult;

        ExecuteEnvQuery(result, paramCount);

        return ReadResult(result);
    }


    public void RequestNewNpcTalk() => _npcTalkCreated = false;

    private void EnsureNpcTalkCreated()
    {
        if (_npcTalkCreated) return;
        CreateNpcEzStateTalk(1000);
        _npcTalkCreated = true;
    }

    private void CreateNpcEzStateTalk(uint talkScriptId, uint blockId = 0, long chrHandle = 0)
    {
        var savedNpcTalk = CodeCaveOffsets.Base + CodeCaveOffsets.SavedNpcTalk;
        var bytes = AsmLoader.GetAsmBytes(AsmScript.CreateNpcTalk);
        AsmHelper.WriteAbsoluteAddresses(bytes, new[]
        {
            (savedNpcTalk, 0x6),
            ((nint)chrHandle, 0x23),
            (Offsets.Functions.NpcEzStateTalkCtor, 0x59),
        });

        AsmHelper.WriteImmediateDwords(bytes, new[]
        {
            ((int)blockId, 0x12),
            ((int)talkScriptId, 0x1D),
        });

        memoryService.AllocateAndExecute(bytes);
    }

    private void BuildStack(nint stackBase, int commandId, EzState.EnvQueryParam[] args)
    {
        memoryService.Write(stackBase, commandId);
        memoryService.Write(stackBase + 0x08, TypeInt);
        memoryService.Write(stackBase + 0x0C, 0);

        for (int i = 0; i < args.Length; i++)
        {
            var offset = (i + 1) * 0x10;
            var arg = args[i];

            switch (arg.TypeTag)
            {
                case TypeInt:
                    memoryService.Write(stackBase + offset, (int)arg.Value);
                    break;
                case TypeFloat:
                    memoryService.Write(stackBase + offset, (float)arg.Value);
                    break;
                case TypeObject:
                    memoryService.Write(stackBase + offset, (long)arg.Value);
                    break;
            }

            memoryService.Write(stackBase + offset + 0x08, arg.TypeTag);
            memoryService.Write(stackBase + offset + 0x0C, 0);
        }
    }

    private EzState.EnvQueryResult ReadResult(nint resultAddr)
    {
        var typeTag = memoryService.Read<int>(resultAddr + 0x08);

        return new EzState.EnvQueryResult
        {
            TypeTag = typeTag,
            IntValue = memoryService.Read<int>(resultAddr),
            FloatValue = memoryService.Read<float>(resultAddr),
            PtrValue = memoryService.Read<nint>(resultAddr)
        };
    }

    private void ExecuteEnvQuery(nint result, int paramCount)
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.ExecuteEnvQuery);
        var envParams = CodeCaveOffsets.Base + CodeCaveOffsets.EnvParams;
        var savedNpcTalk = CodeCaveOffsets.Base + CodeCaveOffsets.SavedNpcTalk;

        AsmHelper.WriteImmediateDwords(bytes, new[]
        {
            (paramCount, 0x7 + 2)
        });

        AsmHelper.WriteAbsoluteAddresses(bytes, new[]
        {
            (envParams, 0x10 + 2),
            (savedNpcTalk, 0x2A + 2),
            (result, 0x37 + 2),
            (Offsets.Functions.EzStateEnvQueryImplCtor, 0x45 + 2)
        });

        memoryService.AllocateAndExecute(bytes);
    }
}