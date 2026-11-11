using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using NightfarerTool.Core;
using NightfarerTool.Enums;
using NightfarerTool.GameIds;
using NightfarerTool.Interfaces;
using NightfarerTool.Models;
using NightfarerTool.Utilities;
using NightfarerTool.Views.Windows;

namespace NightfarerTool.ViewModels
{
    public class UtilityViewModel : BaseViewModel
    {
        private const float DefaultNoclipMultiplier = 1f;

        private float _desiredGameSpeed = -1f;
        private const float DefaultGameSpeed = 1f;
        private const float Epsilon = 0.0001f;

        private bool _wasNoDeathEnabled;

        private readonly IUtilityService _utilityService;
        private readonly IEzStateService _ezStateService;
        private readonly IPlayerService _playerService;
        private readonly HotkeyManager _hotkeyManager;
        private readonly PlayerViewModel _playerViewModel;
        private readonly IDlcService _dlcService;
        private readonly ISpEffectService _spEffectService;
        private readonly IParamService _paramService;
        private readonly IMultiplayerGuardService _multiplayerGuardService;
        private readonly IEventService _eventService;

        public const int MaterialId01Offset = 0x0;


        public const int ItemNum01Offset = 0x20;
        private List<byte[]>? _originalMaterialIds;
        private List<byte[]>? _originalItemNums;

        public const int ReinforcePriceRateOffset = 0x68;
        public const int BaseChangePriceRateOffset = 0x6C;
        private List<byte[]>? _originalReinforcePriceRate;
        private List<byte[]>? _originalBaseChangePriceRate;

        public bool AreTogglesEnabled =>
            !AreToggleWritesReady || _multiplayerGuardService.CanEnableCheats;


        private readonly List<EquipMtrlUpgrades> _equipMtrlUpgrades = DataLoader.GetEquipMtrlUpgrades();
        private readonly Dictionary<uint, (int Material, int ItemNum)> _originalEquipMtrlUpgradeMaterials = new();

        public UtilityViewModel(IUtilityService utilityService, IStateService stateService,
            IEzStateService ezStateService, IPlayerService playerService, HotkeyManager hotkeyManager,
            PlayerViewModel playerViewModel, IDlcService dlcService,
            ISpEffectService spEffectService, IParamService paramService,
            IMultiplayerGuardService multiplayerGuardService,
            IEventService eventService)
        {
            _utilityService = utilityService;
            _ezStateService = ezStateService;
            _playerService = playerService;
            _hotkeyManager = hotkeyManager;
            _playerViewModel = playerViewModel;
            _dlcService = dlcService;
            _spEffectService = spEffectService;
            _paramService = paramService;
            _multiplayerGuardService = multiplayerGuardService;
            _eventService = eventService;

            stateService.Subscribe(State.AppStart, OnAppStart);
            stateService.Subscribe(State.Loaded, OnGameLoaded);
            stateService.Subscribe(State.NotLoaded, OnGameNotLoaded);
            stateService.Subscribe(State.FirstLoaded, OnGameFirstLoaded);
            stateService.Subscribe(State.FadedIn, OnFadedIn);
            stateService.Subscribe(State.CheatsAllowed, OnCheatsAllowed);
            stateService.Subscribe(State.CheatsChecking, UpdateOptionsAvailability);
            stateService.Subscribe(State.CheatsBlocked, OnCheatsBlocked);


            OpenUpgradeCommand = new DelegateCommand(() => SafeExecute(OpenUpgrade));
            OpenSellCommand = new DelegateCommand(() => SafeExecute(OpenSell));
            OpenGarbShopCommand = new DelegateCommand(() => SafeExecute(OpenGarbShop));
            OpenSparringEquipmentMenuCommand = new DelegateCommand(() => SafeExecute(OpenSparringEquipmentMenu));
            OpenSparringSettingsMenuCommand = new DelegateCommand(() => SafeExecute(OpenSparringSettingsMenu));
            OpenCommenceExpeditionMenuCommand = new DelegateCommand(() => SafeExecute(OpenCommenceExpeditionMenu));

            OpenCatalogShopCommand = new DelegateCommand(() => SafeExecute(OpenCatalogShop));
            OpenJarShopCommand = new DelegateCommand(() => SafeExecute(OpenJarShop));
            OpenRelicMenuCommand = new DelegateCommand(() => SafeExecute(OpenRelicMenu));
            ConjureShiftingEarthCommand =
                new DelegateCommand<string>(selection => SafeExecute(() => ConjureShiftingEarth(selection)));
            PassTimeCommand = new DelegateCommand(() => SafeExecute(PassTime));
            OpenLegendaryEnhanceShopCommand = new DelegateCommand(() => SafeExecute(OpenLegendaryEnhanceShop));
            OpenReplicateArmamentMenuCommand = new DelegateCommand(() => SafeExecute(OpenReplicateArmamentMenu));


            MoveCamToPlayerCommand = new DelegateCommand(() => SafeExecute(MoveCamToPlayer));
            MovePlayerToCamCommand = new DelegateCommand(() => SafeExecute(MovePlayerToCam));
            QuitoutCommand = new DelegateCommand(() => SafeExecute(() => _utilityService.Quitout()));
            EndExpeditionCommand = new DelegateCommand(() => SafeExecute(() => _utilityService.EndExpedition()));


            RegisterHotkeys();
            ApplyPrefs();
        }

        #region Commands

        public ICommand OpenLevelUpCommand { get; set; }
        public ICommand OpenUpgradeCommand { get; set; }
        public ICommand OpenSellCommand { get; set; }
        public ICommand OpenGarbShopCommand { get; }
        public ICommand OpenSparringEquipmentMenuCommand { get; }
        public ICommand OpenSparringSettingsMenuCommand { get; }
        public ICommand OpenCommenceExpeditionMenuCommand { get; }
        public ICommand MoveCamToPlayerCommand { get; }
        public ICommand MovePlayerToCamCommand { get; }
        public ICommand QuitoutCommand { get; set; }
        public ICommand EndExpeditionCommand { get; set; }
        public ICommand OpenCatalogShopCommand { get; }
        public ICommand OpenJarShopCommand { get; }
        public ICommand OpenRelicMenuCommand { get; }
        public ICommand ConjureShiftingEarthCommand { get; }
        public ICommand PassTimeCommand { get; }
        public ICommand OpenLegendaryEnhanceShopCommand { get; }
        public ICommand OpenReplicateArmamentMenuCommand { get; }

        #endregion

        #region Properties

        private bool _areOptionsEnabled;

        public bool AreOptionsEnabled
        {
            get => _areOptionsEnabled;
            set => SetProperty(ref _areOptionsEnabled, value);
        }

        private bool _isDlcAvailable;

        public bool IsDlcAvailable
        {
            get => _isDlcAvailable;
            set => SetProperty(ref _isDlcAvailable, value);
        }

        private bool _isNoClipEnabled;

        public bool IsNoClipEnabled
        {
            get => _isNoClipEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isNoClipEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                if (_isNoClipEnabled)
                {
                    _utilityService.WriteNoClipSpeed(NoClipSpeed);

                    _wasNoDeathEnabled = _playerViewModel.IsNoDeathEnabled;
                    _playerViewModel.IsNoDeathEnabled = true;


                    _utilityService.ToggleNoClip(_isNoClipEnabled, IsNoClipKeyboardDisableEnabled);
                }
                else
                {
                    _utilityService.ToggleNoClip(_isNoClipEnabled, IsNoClipKeyboardDisableEnabled);

                    _playerViewModel.IsNoDeathEnabled = _wasNoDeathEnabled && _multiplayerGuardService.CanEnableCheats;
                }
            }
        }

        private float _noClipSpeedMultiplier = DefaultNoclipMultiplier;

        public float NoClipSpeed
        {
            get => _noClipSpeedMultiplier;
            set
            {
                if (SetProperty(ref _noClipSpeedMultiplier, value))
                {
                    if (!AreToggleWritesReady || !_multiplayerGuardService.CanEnableCheats || !IsNoClipEnabled)
                        return;
                    _utilityService.WriteNoClipSpeed(_noClipSpeedMultiplier);
                }
            }
        }

        private bool _isNoClipKeyboardDisableEnabled;

        public bool IsNoClipKeyboardDisableEnabled
        {
            get => _isNoClipKeyboardDisableEnabled;
            set
            {
                if (!SetProperty(ref _isNoClipKeyboardDisableEnabled, value)) return;
                if (AreToggleWritesReady && _multiplayerGuardService.CanEnableCheats && IsNoClipEnabled)
                {
                    _utilityService.ToggleNoclipKeyboardHook(_isNoClipKeyboardDisableEnabled);
                }

                SettingsManager.Default.IsNoClipKeyboardDisabled = _isNoClipKeyboardDisableEnabled;
                SettingsManager.Default.Save();
            }
        }


        private float _gameSpeed;

        public float GameSpeed
        {
            get => _gameSpeed;
            set
            {
                if (!AreToggleWritesReady)
                    return;
                if (!_multiplayerGuardService.TryToEnableCheats())
                    return;
                if (SetProperty(ref _gameSpeed, value))
                {
                    _utilityService.SetSpeed(value);
                    if (IsRememberSpeedEnabled && Math.Abs(value - DefaultGameSpeed) > Epsilon)
                    {
                        SettingsManager.Default.GameSpeed = value;
                    }
                }
            }
        }

        private int _fps;

        public int Fps
        {
            get => _fps;
            set
            {
                if (SetProperty(ref _fps, value))
                {
                    _utilityService.SetFps(_fps);
                }
            }
        }

        private bool _isRememberSpeedEnabled;

        public bool IsRememberSpeedEnabled
        {
            get => _isRememberSpeedEnabled;
            set
            {
                if (SetProperty(ref _isRememberSpeedEnabled, value))
                {
                    if (_isRememberSpeedEnabled)
                    {
                        SettingsManager.Default.RememberGameSpeed = _isRememberSpeedEnabled;

                        if (Math.Abs(GameSpeed - DefaultGameSpeed) > Epsilon)
                        {
                            SettingsManager.Default.GameSpeed = GameSpeed;
                        }
                    }
                    else
                    {
                        SettingsManager.Default.GameSpeed = DefaultGameSpeed;
                        SettingsManager.Default.RememberGameSpeed = _isRememberSpeedEnabled;
                    }
                }
            }
        }

        private bool _isFreeCamEnabled;

        public bool IsFreeCamEnabled
        {
            get => _isFreeCamEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isFreeCamEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                if (_isFreeCamEnabled)
                {
                    IsNoClipEnabled = false;
                }
                else
                {
                    _isPlayerMovementEnabled = false;
                    OnPropertyChanged(nameof(IsPlayerMovementEnabled));
                }

                _utilityService.ToggleFreeCam(_isFreeCamEnabled);
            }
        }

        private bool _isPlayerMovementEnabled;

        public bool IsPlayerMovementEnabled
        {
            get => _isPlayerMovementEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isPlayerMovementEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                if (!IsFreeCamEnabled) return;
                _utilityService.TogglePlayerMovementForFreeCam(_isPlayerMovementEnabled);
            }
        }

        private bool _isRainToggleEnabled;

        public bool IsRainToggleEnabled
        {
            get => _isRainToggleEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isRainToggleEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                _utilityService.ToggleRain(_isRainToggleEnabled);
            }
        }

        private bool _isFreezeWorldEnabled;

        public bool IsFreezeWorldEnabled
        {
            get => _isFreezeWorldEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isFreezeWorldEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                _utilityService.ToggleFreezeWorld(_isFreezeWorldEnabled);
            }
        }

        private bool _isDrawHitboxEnabled;

        public bool IsDrawHitboxEnabled
        {
            get => _isDrawHitboxEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isDrawHitboxEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                _utilityService.ToggleDrawHitbox(_isDrawHitboxEnabled);
            }
        }

        private bool _isDrawLowHitEnabled;

        public bool IsDrawLowHitEnabled
        {
            get => _isDrawLowHitEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isDrawLowHitEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                _utilityService.SetColDrawMode(_isDrawLowHitEnabled ? ColDrawMode : 0);
                _utilityService.ToggleDrawLowHit(_isDrawLowHitEnabled);
            }
        }

        private bool _isDrawHighHitEnabled;

        public bool IsDrawHighHitEnabled
        {
            get => _isDrawHighHitEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isDrawHighHitEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                _utilityService.SetColDrawMode(_isDrawHighHitEnabled ? ColDrawMode : 0);
                _utilityService.ToggleDrawHighHit(_isDrawHighHitEnabled);
            }
        }

        private int _colDrawMode = 1;

        public int ColDrawMode
        {
            get => _colDrawMode;
            set
            {
                if (!SetProperty(ref _colDrawMode, value))
                    return;
                if (!AreToggleWritesReady || !_multiplayerGuardService.CanEnableCheats)
                    return;
                if (!IsDrawHighHitEnabled && !IsDrawLowHitEnabled) return;
                _utilityService.SetColDrawMode(_colDrawMode);
            }
        }

        private bool _isDrawRagdollEnabled;

        public bool IsDrawRagdollsEnabled
        {
            get => _isDrawRagdollEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isDrawRagdollEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                _utilityService.ToggleDrawRagdolls(_isDrawRagdollEnabled);
            }
        }

        private bool _isDrawPoiseBarsEnabled;

        public bool IsDrawPoiseBarsEnabled
        {
            get => _isDrawPoiseBarsEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isDrawPoiseBarsEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;

                if (_isDrawPoiseBarsEnabled)
                {
                    _utilityService.PatchDebugFont();
                }

                _utilityService.ToggleDrawPoiseBars(_isDrawPoiseBarsEnabled);
            }
        }

        private bool _isDrawPlayerSoundEnabled;

        public bool IsDrawPlayerSoundEnabled
        {
            get => _isDrawPlayerSoundEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isDrawPlayerSoundEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                if (_isDrawPlayerSoundEnabled)
                {
                    _utilityService.PatchDebugFont();
                }

                _utilityService.TogglePlayerSound(_isDrawPlayerSoundEnabled);
            }
        }


        private bool _isHideCharactersEnabled;

        public bool IsHideCharactersEnabled
        {
            get => _isHideCharactersEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isHideCharactersEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                _utilityService.ToggleHideChr(_isHideCharactersEnabled);
            }
        }

        private bool _isHideMapEnabled;

        public bool IsHideMapEnabled
        {
            get => _isHideMapEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isHideMapEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                _utilityService.ToggleHideMap(_isHideMapEnabled);
            }
        }

        private const float FastGameSpeed = 7f;
        private bool _is7xSpeedActive;

        private void Toggle7xSpeed()
        {
            if (!AreOptionsEnabled) return;

            if (_is7xSpeedActive)
            {
                SetSpeed(DefaultGameSpeed);
                _is7xSpeedActive = false;
            }
            else
            {
                SetSpeed(FastGameSpeed);
                _is7xSpeedActive = true;
            }
        }

        private bool _isNoUpgradeCostEnabled;

        public bool IsNoUpgradeCostEnabled
        {
            get => _isNoUpgradeCostEnabled;
            set
            {
                if (!SetProperty(ref _isNoUpgradeCostEnabled, value)) return;

                _ = Task.Run(() =>
                {
                    const int equipMtrlSetParamTableIndex = (int)Param.EquipMtrlSetParam;
                    const int reinforceParamWeaponTableIndex = (int)Param.ReinforceParamWeapon;

                    var ids = _equipMtrlUpgrades.Select(e => e.Id).ToList();
                    var equipRowSize =
                        _paramService.GetRowSize(equipMtrlSetParamTableIndex);
                    var reinforceRowSize =
                        _paramService.GetRowSize(reinforceParamWeaponTableIndex);

                    if (_isNoUpgradeCostEnabled)
                    {
                        foreach (var entry in _equipMtrlUpgrades)
                        {
                            if (!_originalEquipMtrlUpgradeMaterials.ContainsKey(entry.Id))
                                _originalEquipMtrlUpgradeMaterials[entry.Id] = (entry.Material, entry.ItemNum);
                        }

                        _originalReinforcePriceRate ??= _paramService.ReadFieldFromAllRows(
                            reinforceParamWeaponTableIndex, ReinforcePriceRateOffset,
                            sizeof(float));
                        _originalBaseChangePriceRate ??= _paramService.ReadFieldFromAllRows(
                            reinforceParamWeaponTableIndex, BaseChangePriceRateOffset,
                            sizeof(float));

                        _paramService.WriteFieldsToSpecificRows(equipMtrlSetParamTableIndex,
                            ids, MaterialId01Offset, BitConverter.GetBytes(-1), equipRowSize);
                        _paramService.WriteFieldsToSpecificRows(equipMtrlSetParamTableIndex,
                            ids, ItemNum01Offset, BitConverter.GetBytes(-1), equipRowSize);
                        _paramService.WriteFieldToAllRows(reinforceParamWeaponTableIndex,
                            ReinforcePriceRateOffset, BitConverter.GetBytes(0f), reinforceRowSize);
                        _paramService.WriteFieldToAllRows(reinforceParamWeaponTableIndex,
                            BaseChangePriceRateOffset, BitConverter.GetBytes(0f), reinforceRowSize);
                    }
                    else
                    {
                        var materialRestoreIds = _originalEquipMtrlUpgradeMaterials.ToDictionary(
                            kvp => kvp.Key,
                            kvp => BitConverter.GetBytes(kvp.Value.Material)
                        );
                        var itemNumRestoreIds = _originalEquipMtrlUpgradeMaterials.ToDictionary(
                            kvp => kvp.Key,
                            kvp => BitConverter.GetBytes(kvp.Value.ItemNum)
                        );


                        _paramService.RestoreFieldsToSpecificRows(equipMtrlSetParamTableIndex,
                            materialRestoreIds, MaterialId01Offset, equipRowSize);
                        _paramService.RestoreFieldsToSpecificRows(equipMtrlSetParamTableIndex,
                            itemNumRestoreIds, ItemNum01Offset, equipRowSize);
                        _paramService.RestoreFieldToAllRows(reinforceParamWeaponTableIndex,
                            ReinforcePriceRateOffset, _originalReinforcePriceRate,
                            reinforceRowSize);
                        _paramService.RestoreFieldToAllRows(reinforceParamWeaponTableIndex,
                            BaseChangePriceRateOffset, _originalBaseChangePriceRate,
                            reinforceRowSize);
                    }
                });
            }
        }

        #endregion

        #region Public Methods

        public bool AreFpsOptionsEnabled => _isGameLoaded;

        public void SetSpeed(float value) => GameSpeed = value;

        #endregion

        #region Private Methods

        private bool _isGameLoaded;

        private bool _isFadedIn;

        protected override bool AreToggleWritesReady => _isGameLoaded && _isFadedIn;

        public bool IsTabEnabled => _multiplayerGuardService.CanEnableCheats;

        private void OnAppStart()
        {
            IsNoClipKeyboardDisableEnabled = SettingsManager.Default.IsNoClipKeyboardDisabled;
        }

        private void OnGameLoaded()
        {
            _isGameLoaded = true;
            _isFadedIn = false;
            SetProperty(ref _gameSpeed, _utilityService.GetSpeed(), nameof(GameSpeed));
            SetProperty(ref _fps, _utilityService.GetFps(), nameof(Fps));
            UpdateOptionsAvailability();
            OnPropertyChanged(nameof(AreFpsOptionsEnabled));
            _ezStateService.RequestNewNpcTalk();
        }


        private void SafeExecuteFps(Action action)
        {
            if (_isGameLoaded)
                action();
        }

        private void UpdateOptionsAvailability()
        {
            AreOptionsEnabled = AreToggleWritesReady && _multiplayerGuardService.CanEnableCheats;
            OnPropertyChanged(nameof(IsTabEnabled));
        }

        private bool _waitingForFriendCheck;

        private void OnCheatsAllowed()
        {
            UpdateOptionsAvailability();
            if (!_waitingForFriendCheck || !AreToggleWritesReady)
                return;
            _waitingForFriendCheck = false;
            ApplyEnabledOptions();
        }

        private void ApplyEnabledOptions()
        {
            if (IsNoClipEnabled)
            {
                _utilityService.WriteNoClipSpeed(NoClipSpeed);
                _wasNoDeathEnabled = _playerViewModel.IsNoDeathEnabled;
                _playerViewModel.IsNoDeathEnabled = true;
                _utilityService.ToggleNoClip(true, IsNoClipKeyboardDisableEnabled);
            }

            if (IsFreeCamEnabled)
            {
                IsNoClipEnabled = false;
                _utilityService.ToggleFreeCam(true);
                if (IsPlayerMovementEnabled)
                    _utilityService.TogglePlayerMovementForFreeCam(true);
            }

            if (IsRainToggleEnabled)
                _utilityService.ToggleRain(true);
            if (IsFreezeWorldEnabled)
                _utilityService.ToggleFreezeWorld(true);
            if (IsDrawHitboxEnabled)
                _utilityService.ToggleDrawHitbox(true);
            if (IsDrawLowHitEnabled)
                _utilityService.ToggleDrawLowHit(true);
            if (IsDrawHighHitEnabled)
                _utilityService.ToggleDrawHighHit(true);
            if (IsDrawLowHitEnabled || IsDrawHighHitEnabled)
                _utilityService.SetColDrawMode(ColDrawMode);
            if (IsDrawRagdollsEnabled)
                _utilityService.ToggleDrawRagdolls(true);
            if (IsDrawPoiseBarsEnabled)
                _utilityService.ToggleDrawPoiseBars(true);
            if (IsDrawPlayerSoundEnabled)
                _utilityService.TogglePlayerSound(true);
            if (IsHideCharactersEnabled)
                _utilityService.ToggleHideChr(true);
            if (IsHideMapEnabled)
                _utilityService.ToggleHideMap(true);
        }


        private void OnCheatsBlocked()
        {
            UpdateOptionsAvailability();
            if (!AreToggleWritesReady)
                return;
            IsNoClipEnabled = false;
            IsPlayerMovementEnabled = false;
            IsFreeCamEnabled = false;
            IsRainToggleEnabled = false;
            IsFreezeWorldEnabled = false;
            IsDrawHitboxEnabled = false;
            IsDrawLowHitEnabled = false;
            IsDrawHighHitEnabled = false;
            IsDrawRagdollsEnabled = false;
            IsDrawPoiseBarsEnabled = false;
            IsDrawPlayerSoundEnabled = false;
            IsHideCharactersEnabled = false;
            IsHideMapEnabled = false;
            IsNoUpgradeCostEnabled = false;
            _is7xSpeedActive = false;
            _utilityService.SetSpeed(DefaultGameSpeed);
            SetProperty(ref _gameSpeed, DefaultGameSpeed, nameof(GameSpeed));
        }

        private void OnGameNotLoaded()
        {
            IsFreeCamEnabled = false;
            _isGameLoaded = false;
            _isFadedIn = false;
            _waitingForFriendCheck = false;
            UpdateOptionsAvailability();
            OnPropertyChanged(nameof(AreFpsOptionsEnabled));
            if (IsDrawLowHitEnabled)
            {
                _utilityService.ToggleDrawLowHit(false);
                _utilityService.SetColDrawMode(0);
            }

            if (IsDrawHighHitEnabled)
            {
                _utilityService.ToggleDrawHighHit(false);
                _utilityService.SetColDrawMode(0);
            }
        }


        private void OnGameFirstLoaded()
        {
            if (IsDrawPlayerSoundEnabled)
            {
                _utilityService.PatchDebugFont();
                _utilityService.TogglePlayerSound(true);
            }


            IsDlcAvailable = _dlcService.IsDlcAvailable;
        }

        private void OnFadedIn()
        {
            _waitingForFriendCheck = false;
            _isFadedIn = true;
            _multiplayerGuardService.RefreshSession();
            UpdateOptionsAvailability();
            if (!IsTabEnabled)
            {
                _waitingForFriendCheck = _multiplayerGuardService.IsCheckingFriendship;
                if (!_multiplayerGuardService.IsCheckingFriendship)
                    OnCheatsBlocked();
                return;
            }

            ApplyEnabledOptions();
        }

        private void RegisterHotkeys()
        {
            _hotkeyManager.RegisterAction(HotkeyActions.DisableKbForNoClip,
                () => SafeExecute(() => IsNoClipKeyboardDisableEnabled = !IsNoClipKeyboardDisableEnabled));
            _hotkeyManager.RegisterAction(HotkeyActions.ToggleRain,
                () => SafeExecute(() => IsRainToggleEnabled = !IsRainToggleEnabled));
            _hotkeyManager.RegisterAction(HotkeyActions.OpenCommenceExpeditionMenu,
                () => SafeExecute(OpenCommenceExpeditionMenu));
            _hotkeyManager.RegisterAction(HotkeyActions.OpenCatalogShop, () => SafeExecute(OpenCatalogShop));
            _hotkeyManager.RegisterAction(HotkeyActions.OpenJarShop, () => SafeExecute(OpenJarShop));
            _hotkeyManager.RegisterAction(HotkeyActions.OpenRelicMenu, () => SafeExecute(OpenRelicMenu));
            _hotkeyManager.RegisterAction(HotkeyActions.PassTime, () => SafeExecute(PassTime));
            _hotkeyManager.RegisterAction(HotkeyActions.OpenLegendaryEnhanceShop,
                () => SafeExecute(OpenLegendaryEnhanceShop));
            _hotkeyManager.RegisterAction(HotkeyActions.OpenReplicateArmamentMenu,
                () => SafeExecute(OpenReplicateArmamentMenu));
            _hotkeyManager.RegisterAction(HotkeyActions.Noclip, () => { IsNoClipEnabled = !IsNoClipEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.IncreaseNoClipSpeed, () => SafeExecute(() =>
            {
                if (IsNoClipEnabled)
                    NoClipSpeed = Math.Min(5, NoClipSpeed + 0.50f);
            }));
            _hotkeyManager.RegisterAction(HotkeyActions.DecreaseNoClipSpeed, () => SafeExecute(() =>
            {
                if (IsNoClipEnabled)
                    NoClipSpeed = Math.Max(0.5f, NoClipSpeed - 0.50f);
            }));
            _hotkeyManager.RegisterAction(HotkeyActions.ToggleGameSpeed, () => SafeExecute(ToggleSpeed));
            _hotkeyManager.RegisterAction(HotkeyActions.ToggleSevenSpeed, () => SafeExecute(Toggle7xSpeed));
            _hotkeyManager.RegisterAction(HotkeyActions.IncreaseGameSpeed,
                () => SafeExecute(() => SetSpeed(Math.Min(10, GameSpeed + 0.50f))));
            _hotkeyManager.RegisterAction(HotkeyActions.DecreaseGameSpeed,
                () => SafeExecute(() => SetSpeed(Math.Max(0.5f, GameSpeed - 0.50f))));
            _hotkeyManager.RegisterAction(HotkeyActions.ToggleFreeCam, () => IsFreeCamEnabled = !IsFreeCamEnabled);
            _hotkeyManager.RegisterAction(HotkeyActions.ToggleFreezeWorld,
                () => IsFreezeWorldEnabled = !IsFreezeWorldEnabled);
            _hotkeyManager.RegisterAction(HotkeyActions.MoveCamToPlayer, () => SafeExecute(() =>
            {
                if (!IsFreeCamEnabled)
                    return;
                MoveCamToPlayer();
            }));
            _hotkeyManager.RegisterAction(HotkeyActions.MovePlayerToCam, () => SafeExecute(() =>
            {
                if (!IsFreeCamEnabled)
                    return;
                MovePlayerToCam();
            }));
            _hotkeyManager.RegisterAction(HotkeyActions.DrawHitbox, () => IsDrawHitboxEnabled = !IsDrawHitboxEnabled);
            _hotkeyManager.RegisterAction(HotkeyActions.DrawPlayerSound,
                () => IsDrawPlayerSoundEnabled = !IsDrawPlayerSoundEnabled);
            _hotkeyManager.RegisterAction(HotkeyActions.DrawRagdolls,
                () => IsDrawRagdollsEnabled = !IsDrawRagdollsEnabled);
            _hotkeyManager.RegisterAction(HotkeyActions.DrawLowHit, () => IsDrawLowHitEnabled = !IsDrawLowHitEnabled);
            _hotkeyManager.RegisterAction(HotkeyActions.DrawHighHit,
                () => IsDrawHighHitEnabled = !IsDrawHighHitEnabled);
            _hotkeyManager.RegisterAction(HotkeyActions.Upgrade, () => SafeExecute(OpenUpgrade));
            _hotkeyManager.RegisterAction(HotkeyActions.ToggleFreeCamPlayerMovement, () => SafeExecute(() =>
            {
                if (!IsFreeCamEnabled)
                    return;
                IsPlayerMovementEnabled = !IsPlayerMovementEnabled;
            }));
            _hotkeyManager.RegisterAction(HotkeyActions.DrawPoiseBars,
                () => IsDrawPoiseBarsEnabled = !IsDrawPoiseBarsEnabled);
            _hotkeyManager.RegisterAction(HotkeyActions.Set20Fps, () => SafeExecuteFps(() => Fps = 20));
            _hotkeyManager.RegisterAction(HotkeyActions.Set30Fps, () => SafeExecuteFps(() => Fps = 30));
            _hotkeyManager.RegisterAction(HotkeyActions.Set60Fps, () => SafeExecuteFps(() => Fps = 60));
            _hotkeyManager.RegisterAction(HotkeyActions.Set90Fps, () => SafeExecuteFps(() => Fps = 90));
            _hotkeyManager.RegisterAction(HotkeyActions.Set120Fps, () => SafeExecuteFps(() => Fps = 120));
            _hotkeyManager.RegisterAction(HotkeyActions.Set180Fps, () => SafeExecuteFps(() => Fps = 180));
            _hotkeyManager.RegisterAction(HotkeyActions.Set240Fps, () => SafeExecuteFps(() => Fps = 240));
            _hotkeyManager.RegisterAction(HotkeyActions.NoUpgradeCost,
                () => SafeExecute(() => { IsNoUpgradeCostEnabled = !IsNoUpgradeCostEnabled; }));
            _hotkeyManager.RegisterAction(HotkeyActions.HideMap, () => IsHideMapEnabled = !IsHideMapEnabled);
            _hotkeyManager.RegisterAction(HotkeyActions.HideCharacters,
                () => IsHideCharactersEnabled = !IsHideCharactersEnabled);
            _hotkeyManager.RegisterAction(HotkeyActions.OpenGarbShop, () => SafeExecute(OpenGarbShop));
            _hotkeyManager.RegisterAction(HotkeyActions.OpenSparringEquipmentMenu,
                () => SafeExecute(OpenSparringEquipmentMenu));
            _hotkeyManager.RegisterAction(HotkeyActions.OpenSparringSettingsMenu,
                () => SafeExecute(OpenSparringSettingsMenu));
            _hotkeyManager.RegisterAction(HotkeyActions.Quitout, () => SafeExecute(_utilityService.Quitout));
            _hotkeyManager.RegisterAction(HotkeyActions.EndExpedition,
                () => SafeExecute(_utilityService.EndExpedition));
            _hotkeyManager.RegisterAction(HotkeyActions.Crater, () => SafeExecute(() => ConjureShiftingEarth("0")));
            _hotkeyManager.RegisterAction(HotkeyActions.Mountaintop,
                () => SafeExecute(() => ConjureShiftingEarth("1")));
            _hotkeyManager.RegisterAction(HotkeyActions.RottedWoods,
                () => SafeExecute(() => ConjureShiftingEarth("2")));
            _hotkeyManager.RegisterAction(HotkeyActions.Noklateo, () => SafeExecute(() => ConjureShiftingEarth("3")));
            _hotkeyManager.RegisterAction(HotkeyActions.GreatHollow,
                () => SafeExecute(() => ConjureShiftingEarth("4")));
        }

        private void SafeExecute(Action action)
        {
            if (!AreToggleWritesReady)
                return;
            if (!_multiplayerGuardService.TryToEnableCheats())
                return;
            action();
        }


        private void SafeExecuteIfNotBusy(Action action, bool isBusy)
        {
            if (!AreOptionsEnabled || isBusy) return;
            action();
        }

        private void ApplyPrefs()
        {
            _isRememberSpeedEnabled = SettingsManager.Default.RememberGameSpeed;
            OnPropertyChanged(nameof(IsRememberSpeedEnabled));
            if (_isRememberSpeedEnabled) _desiredGameSpeed = SettingsManager.Default.GameSpeed;
        }


        private void ToggleSpeed()
        {
            if (!AreOptionsEnabled) return;

            if (!IsApproximately(GameSpeed, DefaultGameSpeed))
            {
                _desiredGameSpeed = GameSpeed;
                SetSpeed(DefaultGameSpeed);
            }
            else if (_desiredGameSpeed >= 0)
            {
                SetSpeed(_desiredGameSpeed);
            }
        }

        private bool IsApproximately(float a, float b)
        {
            return Math.Abs(a - b) < Epsilon;
        }

        private void OpenGarbShop()
        {
            bool additionalGarbs = _eventService.GetEvent(6060);

            var additionalStart = additionalGarbs ? 14000 : -1;
            var additionalEnd = additionalGarbs ? 14999 : -1;

            _ezStateService.ExecuteTalkCommand(
                EzState.TalkCommands.OpenGarbShop(additionalStart, additionalEnd));
        }

        private void OpenSparringEquipmentMenu() =>
            _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.OpenSparringEquipmentMenu);

        private void OpenSparringSettingsMenu() =>
            _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.OpenSparringSettingsMenu);

        private void OpenCommenceExpeditionMenu() =>
            _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.OpenCommenceExpeditionMenu);


        private void OpenUpgrade()
        {
            _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.ClearTalkActionState);
            _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.OpenUpgrade);
        }

        private static readonly long[] ShiftingEarthFlags =
            [6070, 6071, 6072, 6073, 6074];

        private void OpenCatalogShop()
        {
            _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.OpenCatalogShop, _playerService.GetHandle());
        }

        private void OpenJarShop()
        {
            _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.OpenJarShop, _playerService.GetHandle());
        }

        private void OpenRelicMenu()
        {
            _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.OpenRelicMenu);
        }

        private bool IsAtRoundtable() =>
            AreOptionsEnabled && (_playerService.GetBlockId() >> 24) == 10;

        private void ConjureShiftingEarth(string? selection)
        {
            if (!IsAtRoundtable() ||
                !int.TryParse(selection, out int index) ||
                (uint)index >= (uint)ShiftingEarthFlags.Length)
                return;

            if (index == 4 && !IsDlcAvailable)
                return;

            _eventService.SetEvents(ShiftingEarthFlags, false);
            _eventService.SetEvents([6080, 6081, 6082, 6083], false);
            _eventService.SetEvents([6085, 6086, 6087, 6088], false);

            _eventService.SetEvent(ShiftingEarthFlags[index], true);
            _eventService.SetEvent(10002170, true);
            _eventService.SetEvent(10002171, true);
            _eventService.SetEvent(10001900 + index, true);
        }

        private void PassTime()
        {
            if (!IsAtRoundtable() ||
                !ShiftingEarthFlags.Any(flag => _eventService.GetEvent(flag)))
                return;

            long requestFlag = _eventService.GetEvent(10002171)
                ? 10002172
                : 10002160;

            _eventService.SetEvent(requestFlag, true);
        }

        private void OpenLegendaryEnhanceShop()
        {
            _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.ClearTalkActionState);
            _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.OpenLegendaryEnhanceShop);
        }

        private void OpenReplicateArmamentMenu()
        {
            _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.ClearTalkActionState);
            _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.OpenReplicateArmamentMenu);
        }

        private void OpenSell()
        {
            var playerHandle = _playerService.GetHandle();
            _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.OpenSell, playerHandle);
        }


        private void MoveCamToPlayer() => _utilityService.MoveCamToPlayer();
        private void MovePlayerToCam() => _utilityService.MovePlayerToCam();


        private static List<byte[]> SetBitInAll(List<byte[]> originals, int mask, bool set)
        {
            var result = new List<byte[]>(originals.Count);
            foreach (var b in originals)
            {
                byte val = set ? (byte)(b[0] | mask) : (byte)(b[0] & ~mask);
                result.Add(new byte[] { val });
            }

            return result;
        }

        #endregion
    }
}