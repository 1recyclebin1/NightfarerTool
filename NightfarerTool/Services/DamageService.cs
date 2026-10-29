using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Utilities;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services;

public class DamageService(IMemoryService memoryService, HookManager hookManager) : IDamageService
{
    public void SetOutgoingMultiplier(float value) =>
        memoryService.Write(CodeCaveOffsets.Base + CodeCaveOffsets.DamageOutFactor, value);

    public void SetIncomingMultiplier(float value) =>
        memoryService.Write(CodeCaveOffsets.Base + CodeCaveOffsets.DamageInFactor, value);

    public void ToggleDamageMultiplier(bool isEnabled, float outgoing, float incoming)
    {
        var code = CodeCaveOffsets.Base + CodeCaveOffsets.DamageMultCode;
        if (isEnabled)
        {
            var hookLoc = Offsets.Hooks.DamageApply;
            if (hookLoc == memoryService.BaseAddress) return;


            var outFactor = CodeCaveOffsets.Base + CodeCaveOffsets.DamageOutFactor;
            var inFactor = CodeCaveOffsets.Base + CodeCaveOffsets.DamageInFactor;

            memoryService.Write(outFactor, outgoing);
            memoryService.Write(inFactor, incoming);

            var bytes = AsmLoader.GetAsmBytes(AsmScript.DamageMultiplier);
            AsmHelper.WriteAbsoluteAddresses(bytes, [(Offsets.WorldChrMan.Base, 0x2C + 2)]);
            AsmHelper.WriteImmediateDwords(bytes, [(Offsets.WorldChrMan.PlayerIns, 0x3E + 3)]);
            AsmHelper.WriteRelativeOffsets(bytes, [
                (code + 0x72, outFactor, 8, 0x72 + 4),
                (code + 0x7C, inFactor, 8, 0x7C + 4),
                (code + 0xB5, hookLoc + 0x7, 5, 0xB5 + 1)
            ]);
            memoryService.WriteBytes(code, bytes);
            hookManager.InstallHook(code, hookLoc, [0x41, 0x8B, 0x96, 0x80, 0x02, 0x00, 0x00]);
        }
        else
        {
            hookManager.UninstallHook(code);
        }
    }


    public void SetPoiseOutgoingMultiplier(float value) =>
        memoryService.Write(CodeCaveOffsets.Base + CodeCaveOffsets.PoiseOutFactor, value);

    public void SetPoiseIncomingMultiplier(float value) =>
        memoryService.Write(CodeCaveOffsets.Base + CodeCaveOffsets.PoiseInFactor, value);

    public void TogglePoiseDamageMultiplier(bool isEnabled, float outgoing, float incoming)
    {
        var code = CodeCaveOffsets.Base + CodeCaveOffsets.PoiseMultCode;
        if (isEnabled)
        {
            var hookLoc = Offsets.Hooks.PoiseDamageApply;
            if (hookLoc == memoryService.BaseAddress) return;

            var outFactor = CodeCaveOffsets.Base + CodeCaveOffsets.PoiseOutFactor;
            var inFactor = CodeCaveOffsets.Base + CodeCaveOffsets.PoiseInFactor;
            memoryService.Write(outFactor, outgoing);
            memoryService.Write(inFactor, incoming);

            var bytes = AsmLoader.GetAsmBytes(AsmScript.PoiseMultiplier);
            AsmHelper.WriteAbsoluteAddresses(bytes, [(Offsets.WorldChrMan.Base, 0x11 + 2)]);
            AsmHelper.WriteImmediateDwords(bytes, [(Offsets.WorldChrMan.PlayerIns, 0x23 + 3)]);
            AsmHelper.WriteRelativeOffsets(bytes, [
                (code + 0x57, outFactor, 8, 0x57 + 4),
                (code + 0x61, inFactor, 8, 0x61 + 4),
                (code + 0x6B, hookLoc + 0x6, 5, 0x6B + 1)
            ]);
            memoryService.WriteBytes(code, bytes);
            hookManager.InstallHook(code, hookLoc, [0xF3, 0x0F, 0x59, 0x74, 0x24, 0x20]);
        }
        else
        {
            hookManager.UninstallHook(code);
        }
    }
}