using System;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Utilities;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services;

public class EnemyService(IMemoryService memoryService, HookManager hookManager) : IEnemyService
{
    private const int MaxNumOfActs = 10;

    
    public void ToggleNoDeath(bool isEnabled) =>
        memoryService.Write(Offsets.ChrDbgFlags.Base + Offsets.ChrDbgFlags.AllNoDeath, isEnabled);

    public void ToggleNoDamage(bool isEnabled) =>
        memoryService.Write(Offsets.ChrDbgFlags.Base + Offsets.ChrDbgFlags.AllNoDamage, isEnabled);

    public void ToggleNoHit(bool isEnabled) =>
        memoryService.Write(Offsets.ChrDbgFlags.Base + Offsets.ChrDbgFlags.AllNoHit, isEnabled);

    public void ToggleNoAttack(bool isEnabled)
    {
        memoryService.Write(Offsets.ChrDbgFlags.Base + Offsets.ChrDbgFlags.AllNoAttack, isEnabled);
    }

    public void ToggleNoMove(bool isEnabled)
    {
        memoryService.Write(Offsets.ChrDbgFlags.Base + Offsets.ChrDbgFlags.AllNoMove, isEnabled);
    }

    public void ToggleDisableAi(bool isEnabled)
    {
        memoryService.Write(Offsets.ChrDbgFlags.Base + Offsets.ChrDbgFlags.AllDisableAi, isEnabled);
    }

    public void ToggleTargetingView(bool isTargetingViewEnabled) =>
        memoryService.Write(Offsets.TargetView.Base, isTargetingViewEnabled);

    public void ToggleReducedTargetingView(bool isTargetingViewEnabled)
    {
        var code = CodeCaveOffsets.Base + (int)CodeCaveOffsets.TargetView.BlueTargetView;
        if (isTargetingViewEnabled)
        {
            var maxDist = CodeCaveOffsets.Base + (int)CodeCaveOffsets.TargetView.MaxDist;
            memoryService.Write(maxDist, 100.0f * 100.0f);
            var codeBytes = AsmLoader.GetAsmBytes(AsmScript.ReduceTargetView);
            var bytes = BitConverter.GetBytes(Offsets.WorldChrMan.Base);
            var hook = Offsets.Hooks.BlueTargetView;
            
            AsmHelper.WriteImmediateDwords(codeBytes, new[] { (Offsets.WorldChrMan.PlayerIns, 0x4F + 3) });
            
            Array.Copy(bytes, 0, codeBytes, 0x42 + 2, 8);
            AsmHelper.WriteRelativeOffsets(codeBytes, new[]
            {
                (code + 0x92, maxDist,  8, 0x92 + 4),
                (code + 0xDB, hook + 0x7,   5, 0xDB + 1),
                (code + 0xE1, hook + 0x141, 5, 0xE1 + 1),
            });
            memoryService.WriteBytes(code, codeBytes);
            hookManager.InstallHook(code, hook, new byte[]
                { 0x48, 0x8D, 0x55, 0xA0, 0x48, 0x8B, 0xCF });
        }
        else
        {
            hookManager.UninstallHook(code);
        }
    }

    public void SetTargetViewMaxDist(float reducedTargetViewDistance)
    {
        var maxDist = CodeCaveOffsets.Base + (int)CodeCaveOffsets.TargetView.MaxDist;
        memoryService.Write(maxDist, reducedTargetViewDistance * reducedTargetViewDistance);
    }

    public void ToggleRykardMega(bool isRykardNoMegaEnabled)
    {
        var code = CodeCaveOffsets.Base + CodeCaveOffsets.Rykard;
        if (isRykardNoMegaEnabled)
        {
            var hook = Offsets.Hooks.HasSpEffect;
            var codeBytes = AsmLoader.GetAsmBytes(AsmScript.RykardNoMega);
            var bytes = AsmHelper.GetJmpOriginOffsetBytes(hook, 7, code + 0x17);
            Array.Copy(bytes, 0, codeBytes, 0x12 + 1, 4);
            memoryService.WriteBytes(code, codeBytes);
            hookManager.InstallHook(code, hook, [0x48, 0x8B, 0x49, 0x08, 0x48, 0x85, 0xC9]);
        }
        else
        {
            hookManager.UninstallHook(code);
        }
    }

    public void ForceActSequence(int[] actSequence, int npcThinkParamId)
    {
        var actsArr = CodeCaveOffsets.Base + CodeCaveOffsets.ActArray;
        var currentIdx = CodeCaveOffsets.Base + CodeCaveOffsets.CurrentIdx;
        var shouldRunFlag = CodeCaveOffsets.Base + CodeCaveOffsets.ShouldRun;
        var code = CodeCaveOffsets.Base + CodeCaveOffsets.ForceActSequence;
        var hookLoc = Offsets.Hooks.GetForceActIdx;

        for (int i = 0; i < actSequence.Length; i++)
        {
            memoryService.Write(actsArr + 0x4 * i, actSequence[i]);
        }

        for (int i = actSequence.Length; i < MaxNumOfActs + 1; i++)
        {
            memoryService.Write(actsArr + 0x4 * i, 0);
        }

        memoryService.Write(currentIdx, 0);

        var bytes = AsmLoader.GetAsmBytes(AsmScript.ForceActSequence);

        var originalBytes = OriginalBytesByPatch.GetForceActIdx.GetOriginal();
        //Copy to usage in script
        Array.Copy(originalBytes, 0, bytes, 0x42, 7);
        
        AsmHelper.WriteRelativeOffsets(bytes, new[]
        {
            (code, shouldRunFlag, 7, 0x0 + 2),
            (code + 0x15, currentIdx, 6, 0x15 + 2),
            (code + 0x1B, actsArr, 7, 0x1B + 3),
            (code + 0x28, currentIdx, 6, 0x28 + 2),
            (code + 0x33, shouldRunFlag, 7, 0x33 + 2),
            (code + 0x3D, hookLoc + 7, 5, 0x3D + 1),
            (code + 0x49, hookLoc + 7, 5, 0x49 + 1)
        });

        memoryService.WriteBytes(code, bytes);
        memoryService.Write(code + 0x9 + 3, npcThinkParamId);

        memoryService.Write(shouldRunFlag, (byte)1);

        hookManager.InstallHook(code, hookLoc, originalBytes);
    }

    public void UnhookForceAct()
    {
        var codeLoc = CodeCaveOffsets.Base + CodeCaveOffsets.ForceActSequence;
        hookManager.UninstallHook(codeLoc);
    }

    public void ToggleLionCooldownHook(bool isEnabled, int lionEntityId)
    {
        var code = CodeCaveOffsets.Base + CodeCaveOffsets.LionCooldownHook;
        if (isEnabled)
        {
            var hook = Offsets.Hooks.LionCooldownHook;
            var codeBytes = AsmLoader.GetAsmBytes(AsmScript.LionCooldownHook);
            var bytes = AsmHelper.GetJmpOriginOffsetBytes(hook, 5, code + 0x36);
            Array.Copy(bytes, 0, codeBytes, 0x31 + 1, 4);
            memoryService.WriteBytes(code, codeBytes);
            memoryService.Write(code + 0x4, lionEntityId);
            hookManager.InstallHook(code, hook, [0xF3, 0x0F, 0x59, 0x71, 0x08]);
        }
        else
        {
            hookManager.UninstallHook(code);
        }
    }

    public void ToggleDrawNavigationRoute(bool isDrawNavigationRouteEnabled) => 
        memoryService.Write(Offsets.DrawPathing.Base, isDrawNavigationRouteEnabled);
    
    public void ToggleDeloadAll(bool isEnabled)
    {
        memoryService.Write(Offsets.ChrDbgFlags.Base + Offsets.ChrDbgFlags.AllDeload, isEnabled);
    }
}