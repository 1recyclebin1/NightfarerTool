// 

using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Models;
using NightfarerTool.Utilities;
using NightfarerTool.ViewModels;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services;

public class ChrInsService(IMemoryService memoryService) : IChrInsService
{
    public const int ChrInsEntrySize = 0x8;
    public const int ResistBlockSize = 0x48;

    #region Public Methods

    public List<ChrInsEntry> GetNearbyChrInsEntries()
    {
        var worldChrMan = memoryService.Read<nint>(Offsets.WorldChrMan.Base);
        nint begin = memoryService.Read<nint>(worldChrMan + Offsets.WorldChrMan.ChrInsByUpdatePrioBegin);
        nint end = memoryService.Read<nint>(worldChrMan + Offsets.WorldChrMan.ChrInsByUpdatePrioEnd);

        var count = (end - begin) / ChrInsEntrySize;

        byte[] buffer = memoryService.ReadBytes(begin, (int)(count * ChrInsEntrySize));
        var entries = new List<ChrInsEntry>();
        for (int i = 0; i < count; i++)
        {
            var entry = ParseEntry(buffer, i * ChrInsEntrySize);

            var blockId = memoryService.Read<uint>(entry.ChrIns + Offsets.ChrIns.BlockId);
            if (blockId == 0xFFFFFFFF)
                continue;

            entries.Add(entry);
        }

        return entries;
    }

    public int GetChrId(nint chrIns) =>
        memoryService.Read<int>(chrIns + Offsets.ChrIns.ChrId);

    public uint GetNpcParamId(nint chrIns) =>
        memoryService.Read<uint>(chrIns + Offsets.ChrIns.NpcParamId);

    public long GetHandleByChrIns(nint chrIns) =>
        memoryService.Read<long>(chrIns + Offsets.ChrIns.Handle);

    public int GetChrInstanceId(nint chrIns)
    {
        var instanceIdPtr =
            memoryService.FollowPointers(GetChrDataPtr(chrIns), Offsets.ChrIns.InstanceId, false, false);
        return memoryService.Read<int>(instanceIdPtr);
    }

    public void SetSelected(nint chrIns, bool isSelected) =>
        memoryService.SetBitValue(GetChrInsFlagsPtr(chrIns), (int)Offsets.ChrIns.ChrInsFlags.SelectedEntity,
            isSelected);

    public Position GetChrInsMapCoords(nint chrIns, uint? referenceMap = null)
    {
        var blockId = referenceMap ??
                      memoryService.Read<uint>(chrIns + Offsets.ChrIns.BlockId);

        var localPos = GetLocalCoords(chrIns);
        var mapCoords = ConvertLocalCoordsToMapCoords(localPos, blockId);

        return new Position(blockId, mapCoords, 0);
    }

    public Vector3 GetLocalCoords(nint chrIns) =>
        memoryService.Read<Vector3>(GetChrPhysicsPtr(chrIns) + (int)Offsets.ChrIns.ChrPhysicsOffsets.Coords);

    public void ToggleTargetAi(nint chrIns, bool isDisableTargetAiEnabled)
    {
        if (chrIns == IntPtr.Zero) return;
        memoryService.SetBitValue(GetChrCtrlFlagsPtr(chrIns) + Offsets.ChrIns.DisableAi.Offset,
            Offsets.ChrIns.DisableAi.Bit,
            isDisableTargetAiEnabled);
    }

    public bool IsAiDisabled(nint chrIns) =>
        memoryService.IsBitSet(GetChrCtrlFlagsPtr(chrIns) + Offsets.ChrIns.DisableAi.Offset,
            Offsets.ChrIns.DisableAi.Bit);

    public void ToggleTargetView(nint chrIns, bool isTargetViewEnabled)
    {
        var targetingSystem =
            memoryService.Read<nint>(GetAiThinkPtr(chrIns) + Offsets.ChrIns.AiThinkOffsets.TargetingSystem);
        var flags = targetingSystem + (int)Offsets.ChrIns.TargetingSystemOffsets.DebugDrawFlags;
        memoryService.SetBitValue(flags + Offsets.ChrIns.BlueTargetView.Offset, Offsets.ChrIns.BlueTargetView.Bit,
            isTargetViewEnabled);
    }

    public bool IsTargetViewEnabled(nint chrIns)
    {
        var targetingSystem =
            memoryService.Read<nint>(GetAiThinkPtr(chrIns) + Offsets.ChrIns.AiThinkOffsets.TargetingSystem);
        var flags = targetingSystem + (int)Offsets.ChrIns.TargetingSystemOffsets.DebugDrawFlags;
        return memoryService.IsBitSet(flags + Offsets.ChrIns.BlueTargetView.Offset,
            Offsets.ChrIns.BlueTargetView.Bit);
    }

    public void ToggleNoAttack(nint chrIns, bool isEnabled) =>
        memoryService.SetBitValue(GetChrInsFlagsPtr(chrIns), (int)Offsets.ChrIns.ChrInsFlags.NoAttack, isEnabled);

    public bool IsNoAttackEnabled(nint chrIns) =>
        memoryService.IsBitSet(GetChrInsFlagsPtr(chrIns), (int)Offsets.ChrIns.ChrInsFlags.NoAttack);

    public void ToggleNoMove(nint chrIns, bool isEnabled) =>
        memoryService.SetBitValue(GetChrInsFlagsPtr(chrIns), (int)Offsets.ChrIns.ChrInsFlags.NoMove, isEnabled);

    public bool IsNoMoveEnabled(nint chrIns) =>
        memoryService.IsBitSet(GetChrInsFlagsPtr(chrIns), (int)Offsets.ChrIns.ChrInsFlags.NoMove);

    public void ToggleNoDamage(nint chrIns, bool isEnabled) =>
        memoryService.SetBitValue(GetChrDataFlags(chrIns), (int)Offsets.ChrIns.ChrDataBitFlags.NoDamage, isEnabled);

    public bool IsNoDamageEnabled(nint chrIns) =>
        memoryService.IsBitSet(GetChrDataFlags(chrIns), (int)Offsets.ChrIns.ChrDataBitFlags.NoDamage);

    public void SetHp(nint chrIns, int health) =>
        memoryService.Write(GetChrDataPtr(chrIns) + (int)Offsets.ChrIns.ChrDataOffsets.Health, health);

    public int GetCurrentHp(nint chrIns) =>
        memoryService.Read<int>(GetChrDataPtr(chrIns) + (int)Offsets.ChrIns.ChrDataOffsets.Health);

    public int GetMaxHp(nint chrIns) =>
        memoryService.Read<int>(GetChrDataPtr(chrIns) + (int)Offsets.ChrIns.ChrDataOffsets.MaxHealth);

    public float GetCurrentPoise(nint chrIns) =>
        memoryService.Read<float>(GetChrSuperArmorPtr(chrIns) + (int)Offsets.ChrIns.ChrSuperArmorOffsets.CurrentPoise);

    public float GetMaxPoise(nint chrIns) =>
        memoryService.Read<float>(GetChrSuperArmorPtr(chrIns) + (int)Offsets.ChrIns.ChrSuperArmorOffsets.MaxPoise);

    public float GetPoiseTimer(nint chrIns) =>
        memoryService.Read<float>(GetChrSuperArmorPtr(chrIns) + (int)Offsets.ChrIns.ChrSuperArmorOffsets.PoiseTimer);

    public float GetSpeed(nint chrIns) =>
        memoryService.Read<float>(GetChrBehaviorPtr(chrIns) + (int)Offsets.ChrIns.ChrBehaviorOffsets.AnimSpeed);

    public void SetSpeed(nint chrIns, float speed) =>
        memoryService.Write(GetChrBehaviorPtr(chrIns) + (int)Offsets.ChrIns.ChrBehaviorOffsets.AnimSpeed, speed);

    public float[] GetDefenses(nint chrIns)
    {
        var ptr = GetNpcParamPtr(chrIns);
        var defenses = new float[8];
        defenses[0] = memoryService.Read<float>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.StandardAbsorption);
        defenses[1] = memoryService.Read<float>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.SlashAbsorption);
        defenses[2] = memoryService.Read<float>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.StrikeAbsorption);
        defenses[3] = memoryService.Read<float>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.ThrustAbsorption);
        defenses[4] = memoryService.Read<float>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.MagicAbsorption);
        defenses[5] = memoryService.Read<float>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.FireAbsorption);
        defenses[6] = memoryService.Read<float>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.LightningAbsorption);
        defenses[7] = memoryService.Read<float>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.HolyAbsorption);
        return defenses;
    }

    public bool[] GetImmunities(nint chrIns)
    {
        var ptr = GetNpcParamPtr(chrIns);
        if (ptr == 0) ptr = GetPlayerNpcParamPtr(chrIns);
        var immunities = new bool[7];
        var sleepImmune = memoryService.Read<int>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.SleepImmune);
        immunities[0] = sleepImmune == 90300 || sleepImmune == 5852 || sleepImmune == 9648 || sleepImmune == 9642;
        var poisonImmune = memoryService.Read<int>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.PoisonImmune);
        immunities[1] = poisonImmune == 90000 || poisonImmune == 14506 || poisonImmune == 9642;
        var rotImmune = memoryService.Read<int>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.RotImmune);
        immunities[2] = rotImmune == 90010 || rotImmune == 14506 || rotImmune == 9642 || rotImmune == 8201;
        var frostImmune = memoryService.Read<int>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.FrostImmune);
        immunities[3] = frostImmune == 90040 || frostImmune == 14506 || frostImmune == 9642;
        var bleedImmune = memoryService.Read<int>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.BleedImmune);
        immunities[4] = bleedImmune == 90020 || bleedImmune == 14506 || bleedImmune == 9642;
        var madnessImmune = memoryService.Read<int>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.MadnessImmune);
        immunities[5] = madnessImmune == 90060 || madnessImmune == 9642 || madnessImmune == 18656;
        var deathBlightImmune = memoryService.Read<int>(ptr + (int)Offsets.ChrIns.NpcParamOffsets.DeathBlightImmune);
        immunities[6] = deathBlightImmune == 90030 || deathBlightImmune == 9634 || deathBlightImmune == 9642 ||
                        deathBlightImmune == 14506;
        return immunities;
    }

    public int GetResistance(nint chrIns, int offset) => memoryService.Read<int>(GetChrResistPtr(chrIns) + offset);

    public ResistanceData GetAllResistances(nint chrIns)
    {
        var ptr = GetChrResistPtr(chrIns);
        var block = new MemoryBlock(memoryService.ReadBytes(ptr, ResistBlockSize));
        return new ResistanceData(
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.PoisonCurrent),
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.PoisonMax),
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.RotCurrent),
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.RotMax),
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.BleedCurrent),
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.BleedMax),
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.FrostCurrent),
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.FrostMax),
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.SleepCurrent),
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.SleepMax),
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.MadnessCurrent),
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.MadnessMax),
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.DeathBlightCurrent),
            block.Get<int>((int)Offsets.ChrIns.ChrResistOffsets.DeathBlightMax)
        );
    }

    public uint GetEntityId(nint chrIns) => memoryService.Read<uint>(chrIns + Offsets.ChrIns.EntityId);

    public int GetNpcThinkParamId(nint chrIns) =>
        memoryService.Read<int>(GetAiThinkPtr(chrIns) + Offsets.ChrIns.AiThinkOffsets.NpcThinkParamId);

    public float GetDistBetweenChrs(nint chrIns1, nint chrIns2)
    {
        PosWithHurtbox pos1 = GetPosWithHurtbox(chrIns1);
        PosWithHurtbox pos2 = GetPosWithHurtbox(chrIns2);
        float distance = Vector3.Distance(pos1.position, pos2.position);
        return distance - pos1.capsuleRadius - pos2.capsuleRadius;
    }

    public int GetCurrentAnimation(nint chrIns) =>
        memoryService.Read<int>(
            GetChrActionRequestPtr(chrIns) + (int)Offsets.ChrIns.ChrActionRequestOffsets.AnimationId);

    public void SetLocalCoords(nint chrIns, Vector3 pos) =>
        memoryService.Write(GetChrPhysicsPtr(chrIns) + (int)Offsets.ChrIns.ChrPhysicsOffsets.Coords, pos);

    public bool IsNoDeathEnabled(nint chrIns) =>
        memoryService.IsBitSet(GetChrDataFlags(chrIns), (int)Offsets.ChrIns.ChrDataBitFlags.NoDeath);

    public nint ChrInsByHandle(int handle)
    {
        int poolIndex = (handle >> 20) & 0xFF;
        int slotIndex = handle & 0xFFFFF;

        var worldChrMan = memoryService.Read<nint>(Offsets.WorldChrMan.Base);
        var chrSet = memoryService.Read<nint>(worldChrMan + Offsets.WorldChrMan.ChrSetPool + poolIndex * 8);
        var entriesBase = memoryService.Read<nint>(chrSet + (int)Offsets.WorldChrMan.ChrSetOffsets.ChrSetEntries);
        var chrIns = memoryService.Read<nint>(entriesBase + slotIndex * 16);

#if DEBUG
        Console.WriteLine($@"ChrIns looked up by handle: 0x{(long)chrIns:X}");
#endif

        return chrIns;
    }

    public nint ChrInsByEntityId(uint entityId)
    {
        nint lookedUpChrIns = CodeCaveOffsets.Base + CodeCaveOffsets.LookedUpChrIns;
        var worldChrMan = memoryService.Read<nint>(Offsets.WorldChrMan.Base);
        var bytes = AsmLoader.GetAsmBytes(AsmScript.GetChrIns);
        AsmHelper.WriteAbsoluteAddresses(bytes, [
            (worldChrMan, 0x0 + 2),
            (Offsets.Functions.GetChrInsByEntityId, 0x19 + 2),
            (lookedUpChrIns, 0x25 + 2)
        ]);
        Array.Copy(BitConverter.GetBytes(entityId), 0, bytes, 0x13 + 2, 4);
        memoryService.AllocateAndExecute(bytes);
        return memoryService.Read<nint>(lookedUpChrIns);
    }

    public void ToggleNoDeath(nint chrIns, bool isEnabled) =>
        memoryService.SetBitValue(GetChrDataFlags(chrIns), (int)Offsets.ChrIns.ChrDataBitFlags.NoDeath, isEnabled);


    public uint GetBlockId(nint chrIns) =>
        memoryService.Read<uint>(chrIns + Offsets.ChrIns.BlockId);

    public void ToggleNoGravity(nint chrIns, bool isEnabled) =>
        memoryService.Write(GetChrPhysicsPtr(chrIns) + (int)Offsets.ChrIns.ChrPhysicsOffsets.NoGravity, isEnabled);

    public void SetDrawCritView(nint chrIns, bool enabled) =>
        memoryService.Write(GetChrThrowNodePtr(chrIns) + Offsets.ChrIns.ChrThrowOffsets.Crit,
            enabled ? (byte)1 : (byte)0);

    public void SetDrawNavigationPath(nint chrIns, bool enabled) =>
        memoryService.Write(GetNavigationStatePtr(chrIns) + Offsets.ChrIns.NavigationOffsets.DrawPath,
            enabled ? (byte)1 : (byte)0);

    public void SetDrawBackstabView(nint chrIns, bool enabled) =>
        memoryService.Write(GetChrThrowNodePtr(chrIns) + Offsets.ChrIns.ChrThrowOffsets.Backstab,
            enabled ? (byte)1 : (byte)0);

    public bool IsDrawCritViewEnabled(nint chrIns) =>
        memoryService.Read<byte>(GetChrThrowNodePtr(chrIns) + Offsets.ChrIns.ChrThrowOffsets.Crit) == 1;

    public bool IsDrawBackstabViewEnabled(nint chrIns) =>
        memoryService.Read<byte>(GetChrThrowNodePtr(chrIns) + Offsets.ChrIns.ChrThrowOffsets.Backstab) == 1;

    public bool IsDrawNavigationPathEnabled(nint chrIns) =>
        memoryService.Read<byte>(GetNavigationStatePtr(chrIns) + Offsets.ChrIns.NavigationOffsets.DrawPath) == 1;

    #endregion

    #region Private Methods

    private ChrInsEntry ParseEntry(byte[] buffer, int offset)
    {
        nint chrIns = MemoryMarshal.Read<nint>(buffer.AsSpan(offset));

        return new ChrInsEntry(chrIns);
    }

    private nint GetChrInsFlagsPtr(nint chrIns) =>
        memoryService.FollowPointers(chrIns, [Offsets.ChrIns.Flags], false, false);

    private nint GetChrPhysicsPtr(nint chrIns) =>
        memoryService.FollowPointers(chrIns, Offsets.ChrIns.ChrPhysicsModule, true, false);

    private nint GetChrCtrlFlagsPtr(nint chrIns) =>
        memoryService.FollowPointers(chrIns, [Offsets.ChrIns.ChrCtrl, ..Offsets.ChrIns.ChrCtrlFlags], false, false);

    private nint GetChrDataPtr(nint chrIns) =>
        memoryService.FollowPointers(chrIns, Offsets.ChrIns.ChrDataModule, true, false);

    private nint GetAiThinkPtr(nint chrIns) =>
        memoryService.FollowPointers(chrIns, Offsets.ChrIns.AiThink, true, false);

    private nint GetChrSuperArmorPtr(nint chrIns) =>
        memoryService.FollowPointers(chrIns, Offsets.ChrIns.ChrSuperArmorModule, true, false);

    private nint GetChrBehaviorPtr(nint chrIns) =>
        memoryService.FollowPointers(chrIns, Offsets.ChrIns.ChrBehaviorModule, true, false);

    private nint GetNpcParamPtr(nint chrIns) =>
        memoryService.FollowPointers(chrIns, Offsets.ChrIns.NpcParam, true, false);

    private nint GetChrResistPtr(nint chrIns) =>
        memoryService.FollowPointers(chrIns, Offsets.ChrIns.ChrResistModule, true, false);

    private nint GetChrTimeActPtr(nint chrIns) =>
        memoryService.FollowPointers(chrIns, Offsets.ChrIns.ChrTimeActModule, true,
            false); // leave this, maybe will be useful in the future

    private nint GetChrActionRequestPtr(nint chrIns) =>
        memoryService.FollowPointers(chrIns, Offsets.ChrIns.ChrActionRequestModule, true, false);

    private nint GetChrDataFlags(nint chrIns) =>
        memoryService.FollowPointers(chrIns, [..Offsets.ChrIns.ChrDataModule, Offsets.ChrIns.ChrDataFlags], false,
            false);

    private nint GetPlayerNpcParamPtr(nint chrIns) =>
        memoryService.FollowPointers(chrIns, Offsets.WorldChrMan.PlayerInsOffsets.NpcParam, true, false);

    private nint GetChrThrowNodePtr(nint chrIns)
    {
        var throwModule = memoryService.FollowPointers(chrIns, Offsets.ChrIns.ChrThrowModule, true, false);
        return memoryService.Read<nint>(throwModule + Offsets.ChrIns.ChrThrowOffsets.CsThrowNode);
    }

    private nint GetNavigationStatePtr(nint chrIns) =>
        memoryService.FollowPointers(chrIns, [..Offsets.ChrIns.AiThink, Offsets.ChrIns.AiThinkOffsets.Navigation, Offsets.ChrIns.NavigationOffsets.State], true, false);
    

    private PosWithHurtbox GetPosWithHurtbox(nint chrIns)
    {
        var physPtr = GetChrPhysicsPtr(chrIns);
        var position = memoryService.Read<Vector3>(physPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.Coords);
        var capsuleRadius =
            memoryService.Read<float>(physPtr + (int)Offsets.ChrIns.ChrPhysicsOffsets.HurtCapsuleRadius);
        return new PosWithHurtbox(position, capsuleRadius);
    }

    private Vector3 ConvertLocalCoordsToMapCoords(Vector3 localPos, uint blockId)
    {
        var output = CodeCaveOffsets.Base + (int)CodeCaveOffsets.LocalToMap.Output;
        var input = CodeCaveOffsets.Base + (int)CodeCaveOffsets.LocalToMap.Input;
        var pBlockId = CodeCaveOffsets.Base + (int)CodeCaveOffsets.LocalToMap.BlockId;
        var code = CodeCaveOffsets.Base + (int)CodeCaveOffsets.LocalToMap.Code;

        memoryService.Write(input, localPos);
        memoryService.Write(pBlockId, blockId);

        var bytes = AsmLoader.GetAsmBytes(AsmScript.LocalToMapCoords);
        AsmHelper.WriteRelativeOffsets(bytes, [
            (code, output, 0x7, 0x0 + 3),
            (code + 0x7, input, 0x7, 0x7 + 3),
            (code + 0xE, pBlockId, 0x7, 0xE + 3),
            (code + 0x19, Offsets.Functions.LocalToMapCoords, 0x5, 0x19 + 1)
        ]);

        memoryService.WriteBytes(code, bytes);
        memoryService.RunThread(code);

        return memoryService.Read<Vector3>(output);
    }

    public int GetChrType(nint chrIns)
    {
        var chrManipulator = memoryService.Read<nint>(chrIns + Offsets.ChrIns.ChrManipulator);
        return memoryService.Read<int>(chrManipulator + Offsets.ChrIns.ChrManipulatorOffsets.ChrType);
    }

    public void SetChrType(nint chrIns, int value)
    {
        var chrManipulator = memoryService.Read<nint>(chrIns + Offsets.ChrIns.ChrManipulator);
        memoryService.Write(chrManipulator + Offsets.ChrIns.ChrManipulatorOffsets.ChrType, value);
    }

    public int GetCharacterType(nint chrIns) =>
        memoryService.Read<int>(chrIns + Offsets.ChrIns.CharacterType);


    public void SetCharacterType(nint chrIns, int value) =>
        memoryService.Write(chrIns + Offsets.ChrIns.CharacterType, value);

    public int GetTeamType(nint chrIns) =>
        memoryService.Read<byte>(chrIns + Offsets.ChrIns.TeamType);

    public void SetTeamType(nint chrIns, int value) =>
        memoryService.Write(chrIns + Offsets.ChrIns.TeamType, (byte)value);

    #endregion
}