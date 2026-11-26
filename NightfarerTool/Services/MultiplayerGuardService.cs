using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Utilities;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services;

public sealed class MultiplayerGuardService(
    IMemoryService memoryService,
    HookManager hookManager,
    IStateService stateService) : IMultiplayerGuardService
{
    #region Session

    private uint _lastQuickMatchCount;
    private bool _publicSearchSeen;
    private bool _wasSessionActive;
    private ulong[] _teammates;
    private int _nextTeammate;
    private bool? _allTeammatesAreFriends;

    public bool CanEnableCheats { get; private set; } = true;

    public bool IsCheckingFriendship { get; private set; }

    public void RefreshSession()
    {
        if (Offsets.Version != GameVersion.Version1_3_3) return;
        bool wasChecking = IsCheckingFriendship;
        bool allowed = EvaluateSession();
        if (CanEnableCheats == allowed && wasChecking == IsCheckingFriendship)
            return;
        CanEnableCheats = allowed;
        stateService.Publish(IsCheckingFriendship ? State.CheatsChecking :
            allowed ? State.CheatsAllowed : State.CheatsBlocked);
    }

    private bool EvaluateSession()
    {
        nint module = memoryService.BaseAddress;
        nint cave = CodeCaveOffsets.Base;
        nint quickMatchCode = cave + (int)CodeCaveOffsets.MultiplayerGuard.QuickMatchCode;
        if (module == 0 || cave == 0 || !hookManager.IsHookInstalled(quickMatchCode))
            return CanEnableCheats;
        uint quickMatchCount = memoryService.Read<uint>(cave + (int)CodeCaveOffsets.MultiplayerGuard.QuickMatchCount);
        bool sawPublicSearch = quickMatchCount != _lastQuickMatchCount;
        _lastQuickMatchCount = quickMatchCount;
        _publicSearchSeen |= sawPublicSearch;
        if (Matchmaking.TeamSessionManager == 0 || Matchmaking.GameSessionManager == 0)
        {
            if (_publicSearchSeen)
                IsCheckingFriendship = false;
            return !_publicSearchSeen && CanEnableCheats;
        }

        nint controller = GetQuickMatchController();
        nint teamManager = memoryService.Read<nint>(Matchmaking.TeamSessionManager);
        if (controller == 0 || teamManager == 0)
        {
            if (_publicSearchSeen)
                IsCheckingFriendship = false;
            return !_publicSearchSeen && CanEnableCheats;
        }

        int current = memoryService.Read<int>(controller + 0x40);
        int pending = memoryService.Read<int>(controller + 0x44);
        bool idle = current == 0 && pending == 0;
        bool teamActive = memoryService.Read<int>(teamManager) != 0 || memoryService.Read<nint>(teamManager + 0x30) !=
            memoryService.Read<nint>(teamManager + 0x38);
        if (!idle || teamActive)
            _wasSessionActive = true;
        else if (_wasSessionActive && !sawPublicSearch)
            ResetAttempt();
        if (_publicSearchSeen)
        {
            IsCheckingFriendship = false;
            return false;
        }

        if (idle && !teamActive)
            return true;
        if (_allTeammatesAreFriends == null)
            CheckTeamFriendship(teamManager);
        if (_teammates == null)
            return CanEnableCheats;
        IsCheckingFriendship = _allTeammatesAreFriends == null;
        return _allTeammatesAreFriends == true;
    }

    public void ResetSession()
    {
        _lastQuickMatchCount = 0;
        bool notify = !CanEnableCheats || IsCheckingFriendship;
        ResetAttempt();
        CanEnableCheats = true;
        if (notify)
            stateService.Publish(State.CheatsAllowed);
    }

    private void ResetAttempt()
    {
        _publicSearchSeen = false;
        IsCheckingFriendship = false;
        _wasSessionActive = false;
        _teammates = null;
        _nextTeammate = 0;
        _allTeammatesAreFriends = null;
    }


    private nint GetQuickMatchController()
    {
        if (Matchmaking.NetworkManager == 0 || Matchmaking.QuickMatchStateGetter == 0)
            return 0;

        nint net = memoryService.Read<nint>(Matchmaking.NetworkManager);
        if (net == 0) return 0;

        nint wrapper = memoryService.Read<nint>(net + 0x68);
        if (wrapper == 0) return 0;

        nint controller = memoryService.Read<nint>(wrapper);
        if (controller == 0) return 0;

        nint vtable = memoryService.Read<nint>(controller);
        return vtable != 0 && memoryService.Read<nint>(vtable + 0x50) == Matchmaking.QuickMatchStateGetter
            ? controller
            : 0;
    }

    private void CheckTeamFriendship(nint teamManager)
    {
        if (_teammates == null)
        {
            nint sessionManager = memoryService.Read<nint>(Matchmaking.GameSessionManager);
            ulong[] gameMembers = ReadRemoteTeamMembers(sessionManager, 0x78);
            ulong[] teamMembers = ReadRemoteTeamMembers(teamManager, 0x30);

            ulong[] teammates = (gameMembers ?? []).Concat(teamMembers ?? []).Distinct().ToArray();

            if (teammates.Length == 0) return;
            _teammates = teammates;
        }

        while (_nextTeammate < _teammates.Length)
        {
            bool? isFriend = TryGetSteamFriend(_teammates[_nextTeammate]);
            if (isFriend == null) return;

            if (isFriend == false)
            {
                _allTeammatesAreFriends = false;
                return;
            }

            _nextTeammate++;
        }

        _allTeammatesAreFriends = true;
    }

    private ulong[] ReadRemoteTeamMembers(nint manager, int vectorOffset)
    {
        if (manager == 0) return null;

        const int stride = 0xF0;
        nint first = memoryService.Read<nint>(manager + vectorOffset);
        nint end = memoryService.Read<nint>(manager + vectorOffset + 8);
        long size = (long)(end - first);
        if (first == 0 || size < stride || size % stride != 0 || size > 16 * stride)
            return null;

        var teammates = new List<ulong>();
        int localCount = 0;

        for (nint entry = first; entry < end; entry += stride)
        {
            ulong steamId = memoryService.Read<ulong>(entry + 0x10);
            if (steamId == 0) return null;

            if (memoryService.Read<byte>(entry + 0xE1) != 0)
                localCount++;
            else
                teammates.Add(steamId);
        }

        return localCount == 1 ? teammates.ToArray() : null;
    }

    #endregion

    #region Steam Friends Worker

    private nint MultiplayerWorkCode =>
        CodeCaveOffsets.Base + (int)CodeCaveOffsets.MultiplayerGuard.WorkerCode;

    private nint MultiplayerWorkRequest =>
        CodeCaveOffsets.Base + (int)CodeCaveOffsets.MultiplayerGuard.WorkerRequest;

    private bool EnsureMultiplayerWorkerInstalled()
    {
        nint worker = MultiplayerWorkCode;
        nint origin = Hooks.ProcessMultiplayer;
        if (CodeCaveOffsets.Base == 0 || origin == 0)
            return false;
        if (hookManager.IsHookInstalled(worker)) return true;

        byte[] original = [0x48, 0x8D, 0x54, 0x24, 0x20];
        if (!memoryService.ReadBytes(origin, original.Length).SequenceEqual(original))
            return false;

        var bytes = AsmLoader.GetAsmBytes(AsmScript.MultiplayerGameThread);
        AsmHelper.WriteAbsoluteAddresses(bytes, new[]
        {
            (MultiplayerWorkRequest, 0xD8),
            (origin + original.Length, 0xE0)
        });

        memoryService.WriteBytes(MultiplayerWorkRequest, new byte[0x50]);
        memoryService.WriteBytes(worker, bytes);
        hookManager.InstallHook(worker, origin, original);
        return true;
    }

    private bool? TryGetSteamFriend(ulong steamId)
    {
        var process = memoryService.TargetProcess;
        if (process == null || !EnsureMultiplayerWorkerInstalled()) return false;

        nint request = MultiplayerWorkRequest;
        int state = memoryService.Read<int>(request + 0x04);
        if (state == 1) return null;

        if (state is 2 or 3 or 4)
        {
            ulong completedId = memoryService.Read<ulong>(request + 0x38);
            memoryService.Write(request + 0x04, 0);
            if (completedId == steamId) return state == 2;
        }

        if (memoryService.Read<nint>(request + 0x40) == 0)
        {
            var steam = process.Modules.Cast<ProcessModule>().FirstOrDefault(module =>
                string.Equals(module.ModuleName, "steam_api64.dll", StringComparison.OrdinalIgnoreCase));
            if (steam == null) return false;

            nint getFriends = FindSteamExport(steam.BaseAddress, "SteamAPI_SteamFriends_v017");
            nint hasFriend = FindSteamExport(steam.BaseAddress, "SteamAPI_ISteamFriends_HasFriend");
            if (getFriends == 0 || hasFriend == 0) return false;

            memoryService.Write(request + 0x48, hasFriend);
            memoryService.Write(request + 0x40, getFriends);
        }

        memoryService.Write(request + 0x38, steamId);
        memoryService.Write(request + 0x04, 1);
        return null;
    }

    private nint FindSteamExport(nint module, string name)
    {
        int peOffset = memoryService.Read<int>(module + 0x3C);
        nint pe = module + peOffset;
        if (peOffset <= 0 || memoryService.Read<uint>(pe) != 0x4550 ||
            memoryService.Read<ushort>(pe + 0x18) != 0x20B)
            return 0;

        int exportRva = memoryService.Read<int>(pe + 0x88);
        int exportSize = memoryService.Read<int>(pe + 0x8C);
        if (exportRva <= 0 || exportSize <= 0) return 0;

        nint exports = module + exportRva;
        int functionCount = memoryService.Read<int>(exports + 0x14);
        int nameCount = memoryService.Read<int>(exports + 0x18);
        nint functions = module + memoryService.Read<int>(exports + 0x1C);
        nint names = module + memoryService.Read<int>(exports + 0x20);
        nint ordinals = module + memoryService.Read<int>(exports + 0x24);
        byte[] expected = Encoding.ASCII.GetBytes(name + "\0");

        int first = 0;
        int last = nameCount - 1;
        while (first <= last)
        {
            int index = first + (last - first) / 2;
            int nameRva = memoryService.Read<int>(names + index * 4);
            byte[] actual = memoryService.ReadBytes(module + nameRva, expected.Length);
            int comparison = 0;
            for (int i = 0; i < expected.Length && comparison == 0; i++)
                comparison = actual[i].CompareTo(expected[i]);

            if (comparison < 0)
            {
                first = index + 1;
                continue;
            }

            if (comparison > 0)
            {
                last = index - 1;
                continue;
            }

            ushort ordinal = memoryService.Read<ushort>(ordinals + index * 2);
            if (ordinal >= functionCount) return 0;

            int rva = memoryService.Read<int>(functions + ordinal * 4);
            if (rva <= 0 || (rva >= exportRva && rva - exportRva < exportSize)) return 0;
            return module + rva;
        }

        return 0;
    }

    #endregion

    #region Cheats

    public bool TryToEnableCheats()
    {
        RefreshSession();
        if (CanEnableCheats)
            return true;
        if (IsCheckingFriendship)
            return false;

        MsgBox.Show("You're playing with strangers, have some integrity.", "Multiplayer Guard");
        return false;
    }

    #endregion

    #region Matchmaking Hook

    public bool InstallMatchmakingHooks()
    {
        if (Offsets.Version != GameVersion.Version1_3_3) return false;
        nint cave = CodeCaveOffsets.Base;
        nint origin = Hooks.RequestQuickMatch;
        nint requestName = Matchmaking.QuickMatchRequestName;
        if (cave == 0 || origin == 0 || requestName == 0) return false;

        nint code = cave + (int)CodeCaveOffsets.MultiplayerGuard.QuickMatchCode;
        if (hookManager.IsHookInstalled(code)) return true;

        byte[] original = [0x48, 0x8D, 0x15, 0x49, 0x19, 0x09, 0x01];
        if (!memoryService.ReadBytes(origin, original.Length).SequenceEqual(original))
            return false;

        nint counter = cave + (int)CodeCaveOffsets.MultiplayerGuard.QuickMatchCount;
        var bytes = AsmLoader.GetAsmBytes(AsmScript.MultiplayerQuickMatch);
        AsmHelper.WriteRelativeOffset(bytes, code + 0x01, counter, 6, 0x03);
        AsmHelper.WriteRelativeOffset(bytes, code + 0x08, requestName, 7, 0x0B);
        AsmHelper.WriteRelativeOffset(bytes, code + 0x0F, origin + 7, 5, 0x10);

        memoryService.Write(counter, 0);
        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, origin, original);
        return true;
    }

    public void UninstallMatchmakingHooks()
    {
        nint cave = CodeCaveOffsets.Base;
        if (!memoryService.IsAttached || cave == 0) return;

        hookManager.UninstallHook(cave + (int)CodeCaveOffsets.MultiplayerGuard.QuickMatchCode);
        hookManager.UninstallHook(MultiplayerWorkCode);
    }

    #endregion
}