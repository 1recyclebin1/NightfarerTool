using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Utilities;

namespace NightfarerTool.ViewModels;

public class ActivateOnLaunchViewModel : BaseViewModel
{
    private readonly PlayerViewModel _playerViewModel;
    private readonly EnemyViewModel _enemyViewModel;
    private readonly UtilityViewModel _utilityViewModel;
    private readonly ActivateOnLaunchManager _aol;

    public ActivateOnLaunchViewModel(
        PlayerViewModel playerViewModel,
        EnemyViewModel enemyViewModel,
        UtilityViewModel utilityViewModel,
        ActivateOnLaunchManager activateOnLaunchManager,
        IStateService stateService, IMultiplayerGuardService multiplayerGuardService)
    {
        _playerViewModel = playerViewModel;
        _enemyViewModel = enemyViewModel;
        _utilityViewModel = utilityViewModel;
        _aol = activateOnLaunchManager;

        stateService.Subscribe(State.AppStart, OnAppStart);
        stateService.Subscribe(State.Attached, OnGameAttached);
        stateService.Subscribe(State.Loaded, OnLoaded);

        RegisterActions();
    }

    private void OnAppStart()
    {
        if (!IsEnabled) return;
        // Player
        if (IsNoDeathChecked) _playerViewModel.IsNoDeathEnabled = true;
        if (IsNoDamageChecked) _playerViewModel.IsNoDamageEnabled = true;
        if (IsInfiniteStaminaChecked) _playerViewModel.IsInfiniteStaminaEnabled = true;
        if (IsInfiniteConsumablesChecked) _playerViewModel.IsInfiniteConsumablesEnabled = true;
        if (IsInfiniteFpChecked) _playerViewModel.IsInfiniteFpEnabled = true;
        if (IsOneShotChecked) _playerViewModel.IsOneShotEnabled = true;
        if (IsInfinitePoiseChecked) _playerViewModel.IsInfinitePoiseEnabled = true;
        if (IsSilentChecked) _playerViewModel.IsSilentEnabled = true;
        if (IsHiddenChecked) _playerViewModel.IsHiddenEnabled = true;
        if (IsRfbsOnLoadChecked) _playerViewModel.IsSetRfbsOnLoadEnabled = true;
        if (IsNoRuneLossChecked) _playerViewModel.IsNoRuneLossEnabled = true;
        if (IsHpRegenChecked) _playerViewModel.IsHotEnabled = true;
        if (IsFpRegenChecked) _playerViewModel.IsFpRegenEnabled = true;

        // Enemies 
        if (IsAllNoDeathChecked) _enemyViewModel.IsNoDeathEnabled = true;
        if (IsAllNoDamageChecked) _enemyViewModel.IsNoDamageEnabled = true;
        if (IsAllNoHitChecked) _enemyViewModel.IsNoHitEnabled = true;
        if (IsAllNoAttackChecked) _enemyViewModel.IsNoAttackEnabled = true;
        if (IsAllNoMoveChecked) _enemyViewModel.IsNoMoveEnabled = true;
        if (IsAllDisableAiChecked) _enemyViewModel.IsDisableAiEnabled = true;

    }

    private void OnGameAttached()
    {
        // FPS
        if (!IsEnabled) return;
        if (LaunchFps > 0) _utilityViewModel.Fps = LaunchFps;
        
    }
    
    private void OnLoaded()
    {
        if (!IsEnabled) return;

        if (IsNoHitChecked) _playerViewModel.IsNoHitEnabled = true;
        if (IsNoSkillCooldownChecked) _playerViewModel.IsNoSkillCooldownEnabled = true;
        if (IsNoUltimateCooldownChecked) _playerViewModel.IsNoUltimateCooldownEnabled = true;
        if (IsDrawHitboxChecked) _utilityViewModel.IsDrawHitboxEnabled = true;
        if (IsDrawPoiseBarsChecked) _utilityViewModel.IsDrawPoiseBarsEnabled = true;
        if (IsDrawPlayerSoundChecked) _utilityViewModel.IsDrawPlayerSoundEnabled = true;
        if (IsDrawRagdollsChecked) _utilityViewModel.IsDrawRagdollsEnabled = true;
        if (IsNoUpgradeCostChecked) _utilityViewModel.IsNoUpgradeCostEnabled = true;
    }

    private void RegisterActions()
    {
        _isNoDeathChecked = Get(nameof(IsNoDeathChecked));
        _isNoDamageChecked = Get(nameof(IsNoDamageChecked));
        _isNoHitChecked = Get(nameof(IsNoHitChecked));
        _isInfiniteStaminaChecked = Get(nameof(IsInfiniteStaminaChecked));
        _isInfiniteConsumablesChecked = Get(nameof(IsInfiniteConsumablesChecked));
        _isInfiniteFpChecked = Get(nameof(IsInfiniteFpChecked));
        _isOneShotChecked = Get(nameof(IsOneShotChecked));
        _isInfinitePoiseChecked = Get(nameof(IsInfinitePoiseChecked));
        _isSilentChecked = Get(nameof(IsSilentChecked));
        _isHiddenChecked = Get(nameof(IsHiddenChecked));
        _isRfbsOnLoadChecked = Get(nameof(IsRfbsOnLoadChecked));
        _isNoRuneLossChecked = Get(nameof(IsNoRuneLossChecked));
        _isHpRegenChecked = Get(nameof(IsHpRegenChecked));
        _isFpRegenChecked = Get(nameof(IsFpRegenChecked));
        _isAllNoDeathChecked = Get(nameof(IsAllNoDeathChecked));
        _isAllNoDamageChecked = Get(nameof(IsAllNoDamageChecked));
        _isAllNoHitChecked = Get(nameof(IsAllNoHitChecked));
        _isAllNoAttackChecked = Get(nameof(IsAllNoAttackChecked));
        _isAllNoMoveChecked = Get(nameof(IsAllNoMoveChecked));
        _isAllDisableAiChecked = Get(nameof(IsAllDisableAiChecked));
        
        _isNoUpgradeCostChecked = Get(nameof(IsNoUpgradeCostChecked));

        _isNoSkillCooldownChecked = Get(nameof(IsNoSkillCooldownChecked));
        _isNoUltimateCooldownChecked = Get(nameof(IsNoUltimateCooldownChecked));
        _isDrawHitboxChecked = Get(nameof(IsDrawHitboxChecked));
        _isDrawPoiseBarsChecked = Get(nameof(IsDrawPoiseBarsChecked));
        _isDrawPlayerSoundChecked = Get(nameof(IsDrawPlayerSoundChecked));
        _isDrawRagdollsChecked = Get(nameof(IsDrawRagdollsChecked));

        _launchFps = _aol.GetInt(nameof(LaunchFps), defaultValue: 60);
    }

    // Master toggle
    private bool _isEnabled = SettingsManager.Default.ActivateOnLaunchEnabled;

    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (SetProperty(ref _isEnabled, value))
            {
                SettingsManager.Default.ActivateOnLaunchEnabled = value;
                SettingsManager.Default.Save();
            }
        }
    }

    // Helper macros
    private bool Get(string id) => _aol.GetBool(id);
    private void Set(string id, bool value) => _aol.SetBool(id, value);

    #region Player
    
    private bool _isNoSkillCooldownChecked;

    public bool IsNoSkillCooldownChecked
    {
        get => _isNoSkillCooldownChecked;
        set
        {
            if (SetProperty(ref _isNoSkillCooldownChecked, value)) Set(nameof(IsNoSkillCooldownChecked), value);
        }
    }

    private bool _isNoUltimateCooldownChecked;

    public bool IsNoUltimateCooldownChecked
    {
        get => _isNoUltimateCooldownChecked;
        set
        {
            if (SetProperty(ref _isNoUltimateCooldownChecked, value)) Set(nameof(IsNoUltimateCooldownChecked), value);
        }
    }

    private bool _isNoDeathChecked;

    public bool IsNoDeathChecked
    {
        get => _isNoDeathChecked;
        set
        {
            if (SetProperty(ref _isNoDeathChecked, value)) Set(nameof(IsNoDeathChecked), value);
        }
    }

    private bool _isNoDamageChecked;

    public bool IsNoDamageChecked
    {
        get => _isNoDamageChecked;
        set
        {
            if (SetProperty(ref _isNoDamageChecked, value)) Set(nameof(IsNoDamageChecked), value);
        }
    }

    private bool _isNoHitChecked;

    public bool IsNoHitChecked
    {
        get => _isNoHitChecked;
        set
        {
            if (SetProperty(ref _isNoHitChecked, value)) Set(nameof(IsNoHitChecked), value);
        }
    }

    private bool _isInfiniteStaminaChecked;

    public bool IsInfiniteStaminaChecked
    {
        get => _isInfiniteStaminaChecked;
        set
        {
            if (SetProperty(ref _isInfiniteStaminaChecked, value)) Set(nameof(IsInfiniteStaminaChecked), value);
        }
    }

    private bool _isInfiniteConsumablesChecked;

    public bool IsInfiniteConsumablesChecked
    {
        get => _isInfiniteConsumablesChecked;
        set
        {
            if (SetProperty(ref _isInfiniteConsumablesChecked, value)) Set(nameof(IsInfiniteConsumablesChecked), value);
        }
    }

    private bool _isInfiniteFpChecked;

    public bool IsInfiniteFpChecked
    {
        get => _isInfiniteFpChecked;
        set
        {
            if (SetProperty(ref _isInfiniteFpChecked, value)) Set(nameof(IsInfiniteFpChecked), value);
        }
    }

    private bool _isOneShotChecked;

    public bool IsOneShotChecked
    {
        get => _isOneShotChecked;
        set
        {
            if (SetProperty(ref _isOneShotChecked, value)) Set(nameof(IsOneShotChecked), value);
        }
    }

    private bool _isInfinitePoiseChecked;

    public bool IsInfinitePoiseChecked
    {
        get => _isInfinitePoiseChecked;
        set
        {
            if (SetProperty(ref _isInfinitePoiseChecked, value)) Set(nameof(IsInfinitePoiseChecked), value);
        }
    }

    private bool _isSilentChecked;

    public bool IsSilentChecked
    {
        get => _isSilentChecked;
        set
        {
            if (SetProperty(ref _isSilentChecked, value)) Set(nameof(IsSilentChecked), value);
        }
    }

    private bool _isHiddenChecked;

    public bool IsHiddenChecked
    {
        get => _isHiddenChecked;
        set
        {
            if (SetProperty(ref _isHiddenChecked, value)) Set(nameof(IsHiddenChecked), value);
        }
    }
    
    private bool _isRfbsOnLoadChecked;

    public bool IsRfbsOnLoadChecked
    {
        get => _isRfbsOnLoadChecked;
        set
        {
            if (SetProperty(ref _isRfbsOnLoadChecked, value)) Set(nameof(IsRfbsOnLoadChecked), value);
        }
    }

    private bool _isNoRuneLossChecked;

    public bool IsNoRuneLossChecked
    {
        get => _isNoRuneLossChecked;
        set
        {
            if (SetProperty(ref _isNoRuneLossChecked, value)) Set(nameof(IsNoRuneLossChecked), value);
        }
    }

    private bool _isHpRegenChecked;

    public bool IsHpRegenChecked
    {
        get => _isHpRegenChecked;
        set
        {
            if (SetProperty(ref _isHpRegenChecked, value)) Set(nameof(IsHpRegenChecked), value);
        }
    }

    private bool _isFpRegenChecked;

    public bool IsFpRegenChecked
    {
        get => _isFpRegenChecked;
        set
        {
            if (SetProperty(ref _isFpRegenChecked, value)) Set(nameof(IsFpRegenChecked), value);
        }
    }

    #endregion

    #region Enemies

    private bool _isAllNoDeathChecked;

    public bool IsAllNoDeathChecked
    {
        get => _isAllNoDeathChecked;
        set
        {
            if (SetProperty(ref _isAllNoDeathChecked, value)) Set(nameof(IsAllNoDeathChecked), value);
        }
    }

    private bool _isAllNoDamageChecked;

    public bool IsAllNoDamageChecked
    {
        get => _isAllNoDamageChecked;
        set
        {
            if (SetProperty(ref _isAllNoDamageChecked, value)) Set(nameof(IsAllNoDamageChecked), value);
        }
    }

    private bool _isAllNoHitChecked;

    public bool IsAllNoHitChecked
    {
        get => _isAllNoHitChecked;
        set
        {
            if (SetProperty(ref _isAllNoHitChecked, value)) Set(nameof(IsAllNoHitChecked), value);
        }
    }

    private bool _isAllNoAttackChecked;

    public bool IsAllNoAttackChecked
    {
        get => _isAllNoAttackChecked;
        set
        {
            if (SetProperty(ref _isAllNoAttackChecked, value)) Set(nameof(IsAllNoAttackChecked), value);
        }
    }

    private bool _isAllNoMoveChecked;

    public bool IsAllNoMoveChecked
    {
        get => _isAllNoMoveChecked;
        set
        {
            if (SetProperty(ref _isAllNoMoveChecked, value)) Set(nameof(IsAllNoMoveChecked), value);
        }
    }

    private bool _isAllDisableAiChecked;

    public bool IsAllDisableAiChecked
    {
        get => _isAllDisableAiChecked;
        set
        {
            if (SetProperty(ref _isAllDisableAiChecked, value)) Set(nameof(IsAllDisableAiChecked), value);
        }
    }

    #endregion

    #region Utility

    private bool _isDrawHitboxChecked;

    public bool IsDrawHitboxChecked
    {
        get => _isDrawHitboxChecked;
        set
        {
            if (SetProperty(ref _isDrawHitboxChecked, value)) Set(nameof(IsDrawHitboxChecked), value);
        }
    }

    private bool _isDrawPoiseBarsChecked;

    public bool IsDrawPoiseBarsChecked
    {
        get => _isDrawPoiseBarsChecked;
        set
        {
            if (SetProperty(ref _isDrawPoiseBarsChecked, value)) Set(nameof(IsDrawPoiseBarsChecked), value);
        }
    }

    private bool _isDrawPlayerSoundChecked;

    public bool IsDrawPlayerSoundChecked
    {
        get => _isDrawPlayerSoundChecked;
        set
        {
            if (SetProperty(ref _isDrawPlayerSoundChecked, value)) Set(nameof(IsDrawPlayerSoundChecked), value);
        }
    }

    private bool _isDrawRagdollsChecked;

    public bool IsDrawRagdollsChecked
    {
        get => _isDrawRagdollsChecked;
        set
        {
            if (SetProperty(ref _isDrawRagdollsChecked, value)) Set(nameof(IsDrawRagdollsChecked), value);
        }
    }

    private bool _isNoUpgradeCostChecked;

    public bool IsNoUpgradeCostChecked
    {
        get => _isNoUpgradeCostChecked;
        set
        {
            if (SetProperty(ref _isNoUpgradeCostChecked, value)) Set(nameof(IsNoUpgradeCostChecked), value);
        }
    }

    #endregion

    #region FPS
    private int _launchFps;

    public int LaunchFps
    {
        get => _launchFps;
        set
        {
            if (SetProperty(ref _launchFps, value))
                _aol.SetInt(nameof(LaunchFps), value);
        }
    }

    #endregion
}
