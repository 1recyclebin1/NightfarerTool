using System;
using System.Collections.Generic;
using System.Linq;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Utilities;

namespace NightfarerTool.Services;

public sealed class MultiplayerGuardService(
    IMemoryService memoryService,
    HookManager hookManager,
    IStateService stateService,
    Func<ulong, bool?> getSteamFriend) : IMultiplayerGuardService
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
        if (Offsets.Matchmaking.TeamSessionManager == 0 || Offsets.Matchmaking.GameSessionManager == 0)
        {
            if (_publicSearchSeen)
                IsCheckingFriendship = false;
            return !_publicSearchSeen && CanEnableCheats;
        }

        nint controller = GetQuickMatchController();
        nint teamManager = memoryService.Read<nint>(Offsets.Matchmaking.TeamSessionManager);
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
        if (Offsets.Matchmaking.NetworkManager == 0 || Offsets.Matchmaking.QuickMatchStateGetter == 0)
            return 0;

        nint net = memoryService.Read<nint>(Offsets.Matchmaking.NetworkManager);
        if (net == 0) return 0;

        nint wrapper = memoryService.Read<nint>(net + 0x68);
        if (wrapper == 0) return 0;

        nint controller = memoryService.Read<nint>(wrapper);
        if (controller == 0) return 0;

        nint vtable = memoryService.Read<nint>(controller);
        return vtable != 0 && memoryService.Read<nint>(vtable + 0x50) == Offsets.Matchmaking.QuickMatchStateGetter
            ? controller
            : 0;
    }

    private void CheckTeamFriendship(nint teamManager)
    {
        if (_teammates == null)
        {
            nint sessionManager = memoryService.Read<nint>(
                Offsets.Matchmaking.GameSessionManager);
            ulong[] gameMembers = ReadRemoteTeamMembers(sessionManager, 0x78);
            ulong[] teamMembers = ReadRemoteTeamMembers(teamManager, 0x30);

            ulong[] teammates = (gameMembers ?? Array.Empty<ulong>())
                .Concat(teamMembers ?? Array.Empty<ulong>())
                .Distinct()
                .ToArray();

            if (teammates.Length == 0) return;
            _teammates = teammates;
        }

        while (_nextTeammate < _teammates.Length)
        {
            bool? isFriend = getSteamFriend(_teammates[_nextTeammate]);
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

    #region Cheats

    public bool TryToEnableCheats()
    {
        RefreshSession();
        if (CanEnableCheats)
            return true;
        if (IsCheckingFriendship)
        {
            return false;
        }

        MsgBox.Show("You're playing with strangers, have some integrity.", "Multiplayer Guard");
        return false;
    }

    #endregion

    #region Matchmaking Hook

    public bool InstallMatchmakingHooks()
    {
        nint cave = CodeCaveOffsets.Base;
        nint origin = Offsets.Hooks.RequestQuickMatch;
        nint requestName = Offsets.Matchmaking.QuickMatchRequestName;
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
    }

    #endregion
}