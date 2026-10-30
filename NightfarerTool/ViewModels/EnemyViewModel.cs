using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using NightfarerTool.Core;
using NightfarerTool.Enums;
using NightfarerTool.GameIds;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Models;
using NightfarerTool.Utilities;
using System.Windows.Threading;

namespace NightfarerTool.ViewModels;

public class EnemyViewModel : BaseViewModel
{
    private readonly IEnemyService _enemyService;
    private readonly HotkeyManager _hotkeyManager;
    private readonly IEmevdService _emevdService;
    private readonly ISpEffectService _spEffectService;
    private readonly IParamService _paramService;
    private readonly IChrInsService _chrInsService;

    public const uint LionBossEntityId = 20000800;
    public const int LionBossNpcParamId = 52100088;

    public const int LightningAnimationId = 20002;
    public const int DeathblightAnimationId = 20003;
    public const int FrostAnimationId = 20004;
    public const int WindAnimationId = 20006;

    public const int LightningPhaseSpEffectRowId = 20011210;
    public const int DeathblightPhaseSpEffectRowId = 20011218;
    public const int FrostPhaseSpEffectRowId = 20011211;
    public const int WindPhaseSpEffectRowId = 20011212;
    private const int SpEffectDurationOffset = 0x8;
    private const float SpEffectDuration = 120f;
    private const float LockedSpEffectDuration = -1f;
    public const int LionPhaseTransition = 20011216;
    private const float LionPhaseTransitionDuration = 30f;
    public const int LionTriplePhaseTransition = 20011237;
    private const float LionTripleTransitionDuration = 15f;

    // Gladius

    private sealed class Gladius
    {
        public Gladius(uint mainEntityId, uint[] entityIds,
            int splitAnimationId, uint splitSpEffectRowId, float splitSpEffectDuration,
            int convergeAnimationId, uint convergedSpEffectRowId, float convergedSpEffectDuration)
        {
            MainEntityId = mainEntityId;
            EntityIds = entityIds;
            SplitAnimationId = splitAnimationId;
            SplitSpEffectRowId = splitSpEffectRowId;
            SplitSpEffectDuration = splitSpEffectDuration;
            ConvergeAnimationId = convergeAnimationId;
            ConvergedSpEffectRowId = convergedSpEffectRowId;
            ConvergedSpEffectDuration = convergedSpEffectDuration;
        }

        public uint MainEntityId { get; }
        public uint[] EntityIds { get; }
        public int SplitAnimationId { get; }
        public uint SplitSpEffectRowId { get; }
        public float SplitSpEffectDuration { get; }
        public int ConvergeAnimationId { get; }
        public uint ConvergedSpEffectRowId { get; }
        public float ConvergedSpEffectDuration { get; }
    }

    private readonly DispatcherTimer _gladiusStateTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };

    // Gladius
    public const int GladiusMainEntityId = 19000800;
    public const int GladiusSingleDog1EntityId = 19000801;
    public const int GladiusSingleDog2EntityId = 19000802;
    public const int GladiusSplitAnimationId = 3010;
    public const int GladiusSplitSpEffectRowId = 42036;
    private const float GladiusSplitSpEffectDuration = 50f;
    public const int GladiusConvergeAnimationId = 3011;
    public const int GladiusConvergedSpEffectRowId = 42037;
    private const float GladiusConvergedSpEffectDuration = 45f;

    // The cooler Gladius (Placeholder IDs) update later pls
    public const int EverdarkMainEntityId = 19010800;
    public const int EverdarkSingleDog1EntityId = 19010801;
    public const int EverdarkSingleDog2EntityId = 19010802;
    public const int EverdarkSplitAnimationId = 3010;
    public const int EverdarkSplitSpEffectRowId = 42036;
    private const float EverdarkSplitSpEffectDuration = 50f;
    public const int EverdarkConvergeAnimationId = 3011;
    public const int EverdarkGladiusPhaseSpEffectRowId = 42037;
    private const float EverdarkGladiusPhaseSpEffectDuration = 45f;

    private static readonly Gladius GladiusPhases = new(
        GladiusMainEntityId,
        [GladiusMainEntityId, GladiusSingleDog1EntityId, GladiusSingleDog2EntityId],
        GladiusSplitAnimationId, GladiusSplitSpEffectRowId, GladiusSplitSpEffectDuration,
        GladiusConvergeAnimationId, GladiusConvergedSpEffectRowId, GladiusConvergedSpEffectDuration);

    private static readonly Gladius EverdarkGladiusPhases = new(
        EverdarkMainEntityId,
        [EverdarkMainEntityId, EverdarkSingleDog1EntityId, EverdarkSingleDog2EntityId],
        EverdarkSplitAnimationId, EverdarkSplitSpEffectRowId, EverdarkSplitSpEffectDuration,
        EverdarkConvergeAnimationId, EverdarkGladiusPhaseSpEffectRowId, EverdarkGladiusPhaseSpEffectDuration);


    private static readonly uint[] LionBossPhaseSpEffectRowIds =
    {
        LightningPhaseSpEffectRowId,
        DeathblightPhaseSpEffectRowId,
        FrostPhaseSpEffectRowId,
        WindPhaseSpEffectRowId
    };


    public const int NpcParamTableIndex = 6;
    public const int NpcParamSlotIndex = 0;
    public static readonly BitFlag InitializeDead = new(0x14D, 1 << 3);

    public const int PhaseTransitionCooldownSpEffectId = 20011216;


    public SearchableGroupedCollection<string, BossRevive> BossRevives { get; }

    public EnemyViewModel(IEnemyService enemyService, IStateService stateService, HotkeyManager hotkeyManager,
        IEmevdService emevdService, ISpEffectService spEffectService,
        IParamService paramService, IChrInsService chrInsService)
    {
        _enemyService = enemyService;
        _hotkeyManager = hotkeyManager;
        _emevdService = emevdService;
        _spEffectService = spEffectService;
        _paramService = paramService;
        _chrInsService = chrInsService;

        stateService.Subscribe(State.Loaded, OnGameLoaded);
        stateService.Subscribe(State.NotLoaded, OnGameNotLoaded);
        stateService.Subscribe(State.FirstLoaded, OnGameFirstLoaded);
        stateService.Subscribe(State.EnemiesTabActivated, OnEnmemiesTabActivated);

        SetLionBossLightningPhaseCommand = new DelegateCommand(ForceLionBossLightningPhase);
        SetLionBossFrostPhaseCommand = new DelegateCommand(ForceLionBossFrostPhase);
        SetLionBossWindPhaseCommand = new DelegateCommand(ForceLionBossWindPhase);
        SetLionBossDeathblightPhaseCommand = new DelegateCommand(ForceLionBossDeathblightPhase);

        _gladiusStateTimer.Tick += (_, _) => RefreshGladiusState();


        BossRevives = new SearchableGroupedCollection<string, BossRevive>(
            DataLoader.GetBossRevives(),
            (bossRevive, search) => bossRevive.BossName.ToLower().Contains(search) ||
                                    bossRevive.Area.ToLower().Contains(search));

        RegisterHotkeys();
    }

    #region Commands

    public ICommand SetLionBossLightningPhaseCommand { get; set; }
    public ICommand SetLionBossFrostPhaseCommand { get; set; }
    public ICommand SetLionBossWindPhaseCommand { get; set; }
    public ICommand SetLionBossDeathblightPhaseCommand { get; set; }

    #endregion

    #region Properties

    private bool _areOptionsEnabled;

    public bool AreOptionsEnabled
    {
        get => _areOptionsEnabled;
        set => SetProperty(ref _areOptionsEnabled, value);
    }

    private bool _isNoDeathEnabled;

    public bool IsNoDeathEnabled
    {
        get => _isNoDeathEnabled;
        set
        {
            SetProperty(ref _isNoDeathEnabled, value);
            _enemyService.ToggleNoDeath(_isNoDeathEnabled);
        }
    }

    private bool _isNoDamageEnabled;

    public bool IsNoDamageEnabled
    {
        get => _isNoDamageEnabled;
        set
        {
            SetProperty(ref _isNoDamageEnabled, value);
            _enemyService.ToggleNoDamage(_isNoDamageEnabled);
        }
    }

    private bool _isNoHitEnabled;

    public bool IsNoHitEnabled
    {
        get => _isNoHitEnabled;
        set
        {
            SetProperty(ref _isNoHitEnabled, value);
            _enemyService.ToggleNoHit(_isNoHitEnabled);
        }
    }

    private bool _isNoAttackEnabled;

    public bool IsNoAttackEnabled
    {
        get => _isNoAttackEnabled;
        set
        {
            SetProperty(ref _isNoAttackEnabled, value);
            _enemyService.ToggleNoAttack(_isNoAttackEnabled);
        }
    }

    private bool _isNoMoveEnabled;

    public bool IsNoMoveEnabled
    {
        get => _isNoMoveEnabled;
        set
        {
            SetProperty(ref _isNoMoveEnabled, value);
            _enemyService.ToggleNoMove(_isNoMoveEnabled);
        }
    }

    private bool _isDisableAiEnabled;

    public bool IsDisableAiEnabled
    {
        get => _isDisableAiEnabled;
        set
        {
            SetProperty(ref _isDisableAiEnabled, value);
            _enemyService.ToggleDisableAi(_isDisableAiEnabled);
        }
    }

    private bool _isTargetingViewEnabled;

    public bool IsTargetingViewEnabled
    {
        get => _isTargetingViewEnabled;
        set
        {
            if (!SetProperty(ref _isTargetingViewEnabled, value)) return;
            _enemyService.ToggleTargetingView(_isTargetingViewEnabled);
            if (!_isTargetingViewEnabled)
            {
                IsDrawReducedTargetViewEnabled = false;
            }
        }
    }

    private bool _isDrawReducedTargetViewEnabled;

    public bool IsDrawReducedTargetViewEnabled
    {
        get => _isDrawReducedTargetViewEnabled;
        set
        {
            if (!SetProperty(ref _isDrawReducedTargetViewEnabled, value)) return;
            _enemyService.ToggleReducedTargetingView(_isDrawReducedTargetViewEnabled);
            _enemyService.SetTargetViewMaxDist(ReducedTargetViewDistance);
        }
    }

    private float _reducedTargetViewDistance = 100;

    public float ReducedTargetViewDistance
    {
        get => _reducedTargetViewDistance;
        set
        {
            if (!SetProperty(ref _reducedTargetViewDistance, value)) return;
            if (!IsDrawReducedTargetViewEnabled) return;
            _enemyService.SetTargetViewMaxDist(_reducedTargetViewDistance);
        }
    }

    private bool _isDrawNavigationRouteEnabled;

    public bool IsDrawNavigationRouteEnabled
    {
        get => _isDrawNavigationRouteEnabled;
        set
        {
            SetProperty(ref _isDrawNavigationRouteEnabled, value);
            _enemyService.ToggleDrawNavigationRoute(_isDrawNavigationRouteEnabled);
        }
    }

    private bool _isDeloadAllEnabled;

    public bool IsDeloadAllEnabled
    {
        get => _isDeloadAllEnabled;
        set
        {
            SetProperty(ref _isDeloadAllEnabled, value);
            _enemyService.ToggleDeloadAll(_isDeloadAllEnabled);
        }
    }


    #region helpers for boss phase things

    private bool WriteSpEffectDuration(uint rowId, float duration)
    {
        var row = _paramService.GetParamRow((int)Param.SpEffectParam, rowId);
        if (row == 0) return false;
        _paramService.Write(row, SpEffectDurationOffset, duration);
        return true;
    }


    private List<nint> GetLoadedChrInses(IEnumerable<uint> entityIds) =>
        entityIds
            .Select(id => _chrInsService.ChrInsByEntityId(id))
            .Where(chrIns => chrIns != 0)
            .ToList();

    #endregion

    #endregion

    #region Private Methods

    private void OnGameLoaded()
    {
        AreOptionsEnabled = true;
        _gladiusStateTimer.Start();
    }

    private void OnGameNotLoaded()
    {
        AreOptionsEnabled = false;
        _gladiusStateTimer.Stop();
    }

    private void OnGameFirstLoaded()
    {
        if (IsNoDeathEnabled) _enemyService.ToggleNoDeath(true);
        if (IsNoDamageEnabled) _enemyService.ToggleNoDamage(true);
        if (IsNoHitEnabled) _enemyService.ToggleNoHit(true);
        if (IsNoAttackEnabled) _enemyService.ToggleNoAttack(true);
        if (IsNoMoveEnabled) _enemyService.ToggleNoMove(true);
        if (IsDisableAiEnabled) _enemyService.ToggleDisableAi(true);
        if (IsTargetingViewEnabled) _enemyService.ToggleTargetingView(true);
        if (IsDrawReducedTargetViewEnabled && IsTargetingViewEnabled)
            _enemyService.ToggleReducedTargetingView(true);
        if (IsDrawReducedTargetViewEnabled && IsTargetingViewEnabled)
            _enemyService.SetTargetViewMaxDist(ReducedTargetViewDistance);
    }

    private void OnEnmemiesTabActivated()
    {
        if (!AreOptionsEnabled) return;
        UpdateEnemiesTabStatus();
    }

    private void UpdateEnemiesTabStatus()
    {
        RefreshGladiusSplitState();
        RefreshEverdarkGladiusPhaseState();
    }


    private void RegisterHotkeys()
    {
        _hotkeyManager.RegisterAction(HotkeyActions.AllNoDeath, () => { IsNoDeathEnabled = !IsNoDeathEnabled; });
        _hotkeyManager.RegisterAction(HotkeyActions.AllNoDamage, () => { IsNoDamageEnabled = !IsNoDamageEnabled; });
        _hotkeyManager.RegisterAction(HotkeyActions.AllNoHit, () => { IsNoHitEnabled = !IsNoHitEnabled; });
        _hotkeyManager.RegisterAction(HotkeyActions.AllNoAttack, () => { IsNoAttackEnabled = !IsNoAttackEnabled; });
        _hotkeyManager.RegisterAction(HotkeyActions.AllNoMove, () => { IsNoMoveEnabled = !IsNoMoveEnabled; });
        _hotkeyManager.RegisterAction(HotkeyActions.AllDisableAi, () => { IsDisableAiEnabled = !IsDisableAiEnabled; });
        _hotkeyManager.RegisterAction(HotkeyActions.AllTargetingView,
            () => { IsTargetingViewEnabled = !IsTargetingViewEnabled; });
        _hotkeyManager.RegisterAction(HotkeyActions.DrawNavigationRoute,
            () => { IsDrawNavigationRouteEnabled = !IsDrawNavigationRouteEnabled; });
        _hotkeyManager.RegisterAction(HotkeyActions.LionLightning,
            () => SafeExecute(ForceLionBossLightningPhase));
        _hotkeyManager.RegisterAction(HotkeyActions.LionFrost, () => SafeExecute(ForceLionBossFrostPhase));
        _hotkeyManager.RegisterAction(HotkeyActions.LionWind, () => SafeExecute(ForceLionBossWindPhase));
        _hotkeyManager.RegisterAction(HotkeyActions.LionLockPhase,
            () => { IsLionPhaseLockEnabled = !IsLionPhaseLockEnabled; });
        _hotkeyManager.RegisterAction(HotkeyActions.GladiusTogglePhase, () => SafeExecute(ToggleGladiusPhase));
        _hotkeyManager.RegisterAction(HotkeyActions.EverdarkTogglePhase, () => SafeExecute(ToggleEverdarkGladiusPhase));
    }

    private void SafeExecute(Action action)
    {
        if (!AreOptionsEnabled) return;
        action();
    }

    #region Lion stuff

    private void ApplyLionSpEffects(uint entityId)
    {
        var chrIns = _chrInsService.ChrInsByEntityId(entityId);
        if (chrIns == 0) return;
        _spEffectService.ApplySpEffect(chrIns, PhaseTransitionCooldownSpEffectId);
        _spEffectService.ApplySpEffect(chrIns,
            LionTriplePhaseTransition); //Some 15sec duration speffect, needed for no triple phase attack in lightning phase
        _spEffectService.ApplySpEffect(chrIns, 20011245); // Phase 2 active
    }

    private void RemoveLionSpEffects(uint entityId)
    {
        var chrIns = _chrInsService.ChrInsByEntityId(entityId);
        if (chrIns == 0) return;
        _spEffectService.RemoveSpEffect(chrIns, PhaseTransitionCooldownSpEffectId);
        _spEffectService.RemoveSpEffect(chrIns, LionTriplePhaseTransition);
    }

    private void ForceLionBossLightningPhase()
    {
        _emevdService.ExecuteEmevdCommand(
            Emevd.EmevdCommands.ForceAnimationPlayback(LionBossEntityId, LightningAnimationId));
    }

    private void ForceLionBossFrostPhase()
    {
        _emevdService.ExecuteEmevdCommand(
            Emevd.EmevdCommands.ForceAnimationPlayback(LionBossEntityId, FrostAnimationId));
    }

    private void ForceLionBossWindPhase()
    {
        _emevdService.ExecuteEmevdCommand(
            Emevd.EmevdCommands.ForceAnimationPlayback(LionBossEntityId, WindAnimationId));
    }

    private void ForceLionBossDeathblightPhase()
    {
        _emevdService.ExecuteEmevdCommand(
            Emevd.EmevdCommands.ForceAnimationPlayback(LionBossEntityId, DeathblightAnimationId));
    }

    private bool _isLionPhaseLockEnabled;

    public bool IsLionPhaseLockEnabled
    {
        get => _isLionPhaseLockEnabled;
        set
        {
            if (!SetProperty(ref _isLionPhaseLockEnabled, value)) return;

            _enemyService.ToggleLionCooldownHook(value, LionBossNpcParamId);

            if (value) ApplyLionSpEffects(LionBossEntityId);
            else RemoveLionSpEffects(LionBossEntityId);

            SetLionPhaseSpEffectsLockState(
                LionBossEntityId,
                value,
                LionBossPhaseSpEffectRowIds);

            SetLionTransitionSpEffectsLockState(LionBossEntityId, value);
        }
    }

    private void SetLionPhaseSpEffectsLockState(
        uint entityId,
        bool locked,
        uint[] spEffectRowIds)
    {
        var chrIns = _chrInsService.ChrInsByEntityId(entityId);
        if (chrIns == 0) return;

        var duration = locked ? LockedSpEffectDuration : SpEffectDuration;

        foreach (var rowId in spEffectRowIds)
        {
            if (!WriteSpEffectDuration(rowId, duration)) continue;

            if (_spEffectService.HasSpEffect(chrIns, rowId))
                _spEffectService.ApplySpEffect(chrIns, rowId);
        }
    }

    private void SetLionTransitionSpEffectsLockState(uint entityId, bool locked)
    {
        if (locked) return;

        var chrIns = _chrInsService.ChrInsByEntityId(entityId);
        if (chrIns == 0) return;

        if (WriteSpEffectDuration(LionPhaseTransition, LionPhaseTransitionDuration))
            _spEffectService.ApplySpEffect(chrIns, LionPhaseTransition);

        if (WriteSpEffectDuration(LionTriplePhaseTransition, LionTripleTransitionDuration))
            _spEffectService.ApplySpEffect(chrIns, LionTriplePhaseTransition);
    }

    #endregion

    #region Gladius stuff

    // Check if either variants of Gladius did in fact split to update UI accordingly
    private bool? ConfirmGladiusSplit(Gladius boss)
    {
        var chrIns = _chrInsService.ChrInsByEntityId(boss.MainEntityId);
        if (chrIns == 0) return null;

        var split = _spEffectService.HasSpEffect(chrIns, boss.SplitSpEffectRowId);
        var converged = _spEffectService.HasSpEffect(chrIns, boss.ConvergedSpEffectRowId);

        if (split == converged) return null;
        return split;
    }

    private void ForcePhase(Gladius boss, bool split)
    {
        _emevdService.ExecuteEmevdCommand(
            Emevd.EmevdCommands.ForceAnimationPlayback(boss.MainEntityId,
                split ? boss.SplitAnimationId : boss.ConvergeAnimationId));
    }

    private void SetPhaseLock(Gladius boss, bool locked)
    {
        WriteSpEffectDuration(boss.SplitSpEffectRowId,
            locked ? LockedSpEffectDuration : boss.SplitSpEffectDuration);

        WriteSpEffectDuration(boss.ConvergedSpEffectRowId,
            locked ? LockedSpEffectDuration : boss.ConvergedSpEffectDuration);

        foreach (var chrIns in GetLoadedChrInses(boss.EntityIds))
        {
            if (_spEffectService.HasSpEffect(chrIns, boss.SplitSpEffectRowId))
                _spEffectService.ApplySpEffect(chrIns, boss.SplitSpEffectRowId);

            if (_spEffectService.HasSpEffect(chrIns, boss.ConvergedSpEffectRowId))
                _spEffectService.ApplySpEffect(chrIns, boss.ConvergedSpEffectRowId);
        }
    }

    // Clear effects from the other phase if phase is locked and user decides you know what I wanna swap to something else
    private void ClearOppositePhase(Gladius boss, bool split)
    {
        var keepRow = split ? boss.SplitSpEffectRowId : boss.ConvergedSpEffectRowId;
        var dropRow = split ? boss.ConvergedSpEffectRowId : boss.SplitSpEffectRowId;

        foreach (var chrIns in GetLoadedChrInses(boss.EntityIds))
        {
            if (_spEffectService.HasSpEffect(chrIns, keepRow) &&
                _spEffectService.HasSpEffect(chrIns, dropRow))
                _spEffectService.RemoveSpEffect(chrIns, dropRow);
        }
    }

    private void RefreshGladiusState()
    {
        if (_isGladiusPhaseLockEnabled)
            ClearOppositePhase(GladiusPhases, split: _isGladiusSplit);

        if (_isEverdarkGladiusPhaseLockEnabled)
            ClearOppositePhase(EverdarkGladiusPhases, split: !_isEverdarkGladiusConverged);

        RefreshGladiusSplitState();
        RefreshEverdarkGladiusPhaseState();
    }

    private bool _isGladiusSplit;

    public bool IsGladiusSplit
    {
        get => _isGladiusSplit;
        set
        {
            if (!SetProperty(ref _isGladiusSplit, value)) return;
            ForcePhase(GladiusPhases, split: value);
        }
    }

    private void RefreshGladiusSplitState()
    {
        if (ConfirmGladiusSplit(GladiusPhases) is not { } split || split == _isGladiusSplit) return;

        _isGladiusSplit = split;
        OnPropertyChanged(nameof(IsGladiusSplit));
    }

    // hotkey toggle
    private void ToggleGladiusPhase()
    {
        RefreshGladiusSplitState();
        IsGladiusSplit = !IsGladiusSplit;
    }

    private bool _isGladiusPhaseLockEnabled;

    public bool IsGladiusPhaseLockEnabled
    {
        get => _isGladiusPhaseLockEnabled;
        set
        {
            if (!SetProperty(ref _isGladiusPhaseLockEnabled, value)) return;
            SetPhaseLock(GladiusPhases, value);
        }
    }

    // Cooler gladius goes here

    private bool _isEverdarkGladiusConverged;

    public bool IsEverdarkGladiusConverged
    {
        get => _isEverdarkGladiusConverged;
        set
        {
            if (!SetProperty(ref _isEverdarkGladiusConverged, value)) return;
            ForcePhase(EverdarkGladiusPhases, split: !value);
        }
    }

    private void RefreshEverdarkGladiusPhaseState()
    {
        if (ConfirmGladiusSplit(EverdarkGladiusPhases) is not { } split) return;

        var converged = !split;
        if (converged == _isEverdarkGladiusConverged) return;

        _isEverdarkGladiusConverged = converged;
        OnPropertyChanged(nameof(IsEverdarkGladiusConverged));
    }

    private void ToggleEverdarkGladiusPhase()
    {
        RefreshEverdarkGladiusPhaseState();
        IsEverdarkGladiusConverged = !IsEverdarkGladiusConverged;
    }

    private bool _isEverdarkGladiusPhaseLockEnabled;

    public bool IsEverdarkGladiusPhaseLockEnabled
    {
        get => _isEverdarkGladiusPhaseLockEnabled;
        set
        {
            if (!SetProperty(ref _isEverdarkGladiusPhaseLockEnabled, value)) return;
            SetPhaseLock(EverdarkGladiusPhases, value);
        }
    }

    #endregion

    #endregion
}