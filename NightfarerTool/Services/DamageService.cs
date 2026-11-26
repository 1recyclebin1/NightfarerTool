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
            var hookLoc = Hooks.DamageApply;
            if (hookLoc == memoryService.BaseAddress) return;


            var outFactor = CodeCaveOffsets.Base + CodeCaveOffsets.DamageOutFactor;
            var inFactor = CodeCaveOffsets.Base + CodeCaveOffsets.DamageInFactor;

            memoryService.Write(outFactor, outgoing);
            memoryService.Write(inFactor, incoming);

            var bytes = AsmLoader.GetAsmBytes(Offsets.Version switch
            {
                GameVersion.Version1_1_5 => AsmScript.DamageMultiplier1_1_5,
                _ => AsmScript.DamageMultiplier
            });
            AsmHelper.WriteAbsoluteAddresses(bytes, [(WorldChrMan.Base, 0x2C + 2)]);
            AsmHelper.WriteImmediateDwords(bytes, [(WorldChrMan.PlayerIns, 0x3E + 3)]);
            AsmHelper.WriteRelativeOffsets(bytes, [
                (code + 0x72, outFactor, 8, 0x72 + 4),
                (code + 0x7C, inFactor, 8, 0x7C + 4),
                (code + 0xB5, hookLoc + 0x7, 5, 0xB5 + 1)
            ]);
            memoryService.WriteBytes(code, bytes);
            hookManager.InstallHook(code, hookLoc, OriginalBytesByPatch.DamageApply.GetOriginal());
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
            var hookLoc = Hooks.PoiseDamageApply;
            if (hookLoc == memoryService.BaseAddress) return;

            var outFactor = CodeCaveOffsets.Base + CodeCaveOffsets.PoiseOutFactor;
            var inFactor = CodeCaveOffsets.Base + CodeCaveOffsets.PoiseInFactor;
            memoryService.Write(outFactor, outgoing);
            memoryService.Write(inFactor, incoming);

            var bytes = AsmLoader.GetAsmBytes(Offsets.Version switch
            {
                GameVersion.Version1_1_5 => AsmScript.PoiseMultiplier1_1_5,
                _ => AsmScript.PoiseMultiplier
            });
            AsmHelper.WriteAbsoluteAddresses(bytes, [(WorldChrMan.Base, 0x10 + 2)]);
            AsmHelper.WriteImmediateDwords(bytes, [(WorldChrMan.PlayerIns, 0x22 + 3)]);
            AsmHelper.WriteRelativeOffsets(bytes, [
                (code + 0x56, outFactor, 8, 0x56 + 4),
                (code + 0x60, inFactor, 8, 0x60 + 4),
                (code + 0x6A, hookLoc + 0x5, 5, 0x6A + 1)
            ]);
            memoryService.WriteBytes(code, bytes);
            hookManager.InstallHook(code, hookLoc, OriginalBytesByPatch.PoiseDamageApply.GetOriginal());
        }
        else
        {
            hookManager.UninstallHook(code);
        }
    }
}