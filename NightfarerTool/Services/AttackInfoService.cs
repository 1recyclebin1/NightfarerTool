using System;
using System.Collections.Generic;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Models;
using NightfarerTool.Utilities;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services;

public class AttackInfoService(IMemoryService memoryService, HookManager hookManager) : IAttackInfoService
{
    private int _lastProcessedId;

    public const int StructSize = 0x48;
    public const int StructCount = 16;

    public void ToggleAttackInfoHook(bool isEnabled)
    {
        var code = CodeCaveOffsets.Base + CodeCaveOffsets.AttackInfoCode;
        if (isEnabled)
        {
            var lockedTargetLoc = CodeCaveOffsets.Base + CodeCaveOffsets.TargetPtr;
            var id = CodeCaveOffsets.Base + CodeCaveOffsets.AttackInfoId;
            var writeIndex = CodeCaveOffsets.Base + CodeCaveOffsets.AttackInfoWriteIndex;
            var attackInfoStart = CodeCaveOffsets.Base + CodeCaveOffsets.AttackInfoStart;
            var hookLoc = Hooks.AttackInfo;
            var bytes = AsmLoader.GetAsmBytes(Offsets.Version switch
            {
                GameVersion.Version1_1_5 => AsmScript.SaveAttackInfo1_1_5,
                _ => AsmScript.SaveAttackInfo
            });

            AsmHelper.WriteRelativeOffsets(bytes, new[]
            {
                (code + 0x08, lockedTargetLoc, 7, 0x0B),
                (code + 0x28, id, 6, 0x2A),
                (code + 0x2E, writeIndex, 6, 0x30),
                (code + 0x3A, attackInfoStart, 7, 0x3D),
                (code + 0x4B, id, 6, 0x4D),
                (code + 0xAE, writeIndex, 6, 0xB0),
                (code + 0xB9, writeIndex, 6, 0xBB),
                (code + 0xCB, hookLoc + 6, 5, 0xCC),
            });
            memoryService.WriteBytes(code, bytes);
            hookManager.InstallHook(code, hookLoc, OriginalBytesByPatch.AttackInfo.GetOriginal());
        }
        else
        {
            hookManager.UninstallHook(code);
        }
    }

    public List<AttackInfo> PollAttackInfo()
    {
        var results = new List<AttackInfo>();

        for (int slot = 0; slot < StructCount; slot++)
        {
            var baseAddr = CodeCaveOffsets.Base + CodeCaveOffsets.AttackInfoStart + (slot * StructSize);
            int writeComplete = memoryService.Read<int>(baseAddr + 0x4);
            if (writeComplete != 1) continue;

            int id = memoryService.Read<int>(baseAddr);
            if (id <= _lastProcessedId) continue;

            var info = new AttackInfo
            {
                MyId = id,
                RawPhysicalDamage = memoryService.Read<float>(baseAddr + 0x8),
                RawMagicDamage = memoryService.Read<float>(baseAddr + 0xC),
                RawFireDamage = memoryService.Read<float>(baseAddr + 0x10),
                RawLightningDamage = memoryService.Read<float>(baseAddr + 0x14),
                RawHolyDamage = memoryService.Read<float>(baseAddr + 0x18),
                PoiseDamage = memoryService.Read<float>(baseAddr + 0x20),
                PhysicalAttackType = (PhysicalAttackType)memoryService.Read<byte>(baseAddr + 0x24),
                TotalDamage = memoryService.Read<int>(baseAddr + 0x28),
                FireDamage = memoryService.Read<int>(baseAddr + 0x2C),
                MagicDamage = memoryService.Read<int>(baseAddr + 0x30),
                LightningDamage = memoryService.Read<int>(baseAddr + 0x34),
                HolyDamage = memoryService.Read<int>(baseAddr + 0x38),
                EnemyId = memoryService.Read<int>(baseAddr + 0x3C)
            };
            results.Add(info);

            memoryService.Write(baseAddr + 0x4, 0);
        }

        results.Sort((a, b) => a.MyId.CompareTo(b.MyId));
        if (results.Count > 0)
            _lastProcessedId = results[results.Count - 1].MyId;

        return results;
    }
}