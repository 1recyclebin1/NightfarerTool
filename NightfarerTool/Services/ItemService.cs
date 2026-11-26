// 

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Models;
using NightfarerTool.Utilities;
using static NightfarerTool.Memory.ItemSpawnLayout;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services;

public class ItemService(IMemoryService memoryService, HookManager hookManager) : IItemService
{
    private nint SpawnCode => CodeCaveOffsets.Base + CodeCaveOffsets.ItemSpawn;

    private static readonly byte[] OriginalBytes =
        [0x4C, 0x89, 0x6D, 0xD7, 0x48, 0x8B, 0x1D, 0xDF, 0x46, 0xFD, 0x02];

    public void SpawnItem(ItemSpawnRequest request)
    {
        EnsureHookInstalled();
        PublishRequest(request);
    }

    public async Task SpawnItemsAsync(IEnumerable<ItemSpawnRequest> requests,
        CancellationToken cancellationToken, bool replaceOldWeapons = false)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureHookInstalled();

        var usedWeaponSlots = new bool[6];

        while (memoryService.Read<int>(SpawnCode + SpawnState) != 0)
            await Task.Delay(1, cancellationToken);

        foreach (var request in requests)
        {
            cancellationToken.ThrowIfCancellationRequested();

            bool trackSlot = replaceOldWeapons && request.Item.SourceParam is
                (Param.EquipParamWeapon or Param.EquipParamCustomWeapon);

            if (trackSlot)
            {
                int slot = Array.IndexOf(usedWeaponSlots, false);
                request.PreferredSlot = Math.Max(0, slot);
                request.Behaviour = slot >= 0
                    ? SpawnBehaviour.DiscardOldWhenFull
                    : SpawnBehaviour.DropNewWhenFull;
            }

            PublishRequest(request);

            while (memoryService.Read<int>(SpawnCode + SpawnState) != 0)
                await Task.Delay(1, cancellationToken);

            if (trackSlot && memoryService.Read<int>(SpawnCode + SpawnResult) == 1)
            {
                int slot = memoryService.Read<int>(SpawnCode + SpawnUsedSlot);
                if ((uint)slot < (uint)usedWeaponSlots.Length)
                    usedWeaponSlots[slot] = true;
            }
        }
    }

    private void EnsureHookInstalled()
    {
        if (hookManager.IsHookInstalled(SpawnCode)) return;

        var code = SpawnCode;
        var bytes = AsmLoader.GetAsmBytes(AsmScript.ItemSpawn);
        foreach (var (patchOffset, address) in AbsolutePatches)
            AsmHelper.WriteAbsoluteAddress(bytes, address, patchOffset);

        AsmHelper.WriteRelativeOffset(bytes, code + ReturnJump,
            Hooks.ItemSpawn + OriginalBytes.Length, 5, ReturnJump + 1);
        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, Hooks.ItemSpawn, OriginalBytes);
    }

    private void PublishRequest(ItemSpawnRequest request)
    {
        int kind = request.Item.SourceParam switch
        {
            Param.EquipParamCustomWeapon => 0,
            Param.EquipParamWeapon => 1,
            Param.EquipParamAccessory => 2,
            Param.EquipParamGoods => request.Item.CategoryName == "Outfits" ? 5 : 4,
            _ => throw new ArgumentException("Select a weapon, custom weapon, good, or talisman.")
        };

        void Write(int offset, int value) => memoryService.Write(SpawnCode + offset, value);
        Write(SpawnKind, kind);
        Write(SpawnCustomID, request.Item.Id);
        Write(SpawnSlot, request.PreferredSlot);
        Write(SpawnAction, (int)request.Behaviour);
        Write(SpawnIsCursed, request.Cursed);
        Write(SpawnIsMutated, request.Mutated);
        Write(SpawnReinforcement, request.Reinforcement);
        Write(SpawnSwordArt, request.SwordArt);
        Write(SpawnMagic1, request.Magic1);
        Write(SpawnMagic2, request.Magic2);
        Write(SpawnEffect1, request.Effect1);
        Write(SpawnEffect2, request.Effect2);
        Write(SpawnEffect3, request.Effect3);
        Write(SpawnSwordArtTable, request.SwordArtTable);
        Write(SpawnMagicTable1, request.MagicTable1);
        Write(SpawnMagicTable2, request.MagicTable2);
        Write(SpawnEffectTable1, request.EffectTable1);
        Write(SpawnEffectTable2, request.EffectTable2);
        Write(SpawnEffectTable3, request.EffectTable3);
        Write(SpawnEffectTable4, request.EffectTable4);
        Write(SpawnEffectTable5, request.EffectTable5);
        Write(SpawnEffectTable6, request.EffectTable6);

        Write(ItemCategory, kind == 2 ? 2 : 4);
        Write(ItemQuantity, kind is 0 or 1 or 2 or 5 ? 1 : request.Quantity);
        Write(ItemTalismanSlot, request.PreferredSlot);
        Write(ItemFullAction, (int)request.Behaviour);
        Write(ItemAction, request.Behaviour == SpawnBehaviour.AlwaysDropNew ? 1 : 0);
        Write(SpawnState, 1);
    }
}