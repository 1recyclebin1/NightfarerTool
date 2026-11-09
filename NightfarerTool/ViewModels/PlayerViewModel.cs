using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using System.Windows.Media;
using NightfarerTool.Core;
using NightfarerTool.Enums;
using NightfarerTool.GameIds;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Models;
using NightfarerTool.Utilities;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.ViewModels
{
    public class PlayerViewModel : BaseViewModel
    {
        private bool _customHpHasBeenSet = !string.IsNullOrWhiteSpace(SettingsManager.Default.SaveCustomHp);
        private bool _customFpHasBeenSet = !string.IsNullOrWhiteSpace(SettingsManager.Default.SaveCustomFp);

        private float _playerDesiredSpeed = -1f;
        private const float DefaultSpeed = 1f;
        private const float Epsilon = 0.0001f;

        private bool _pauseUpdates = true;

        private Heroes.HeroId _currentHeroId;

        private readonly IPlayerService _playerService;
        private readonly IParamService _paramService;

        private CharacterState _pendingRestoreState;
        private readonly CharacterState _saveState1 = new();
        private readonly CharacterState _saveState2 = new();

        private readonly HotkeyManager _hotkeyManager;
        private readonly IEventService _eventService;
        private readonly ISpEffectService _spEffectService;
        private readonly IEmevdService _emevdService;
        private readonly IDlcService _dlcService;
        private readonly IEzStateService _ezStateService;
        private readonly IGameTickService _gameTickService;
        private readonly IDamageService _damageService;
        private readonly IChrInsService _chrInsService;

        public static readonly long[] NewGameEventIds = [50, 51, 52, 53, 54, 55, 56, 57];

        public RevenantSummonViewModel[] RevenantSummons { get; } =
        [
            new("Helen", 137030000),
            new("Fredrick", 143400000),
            new("Sebastian", 149610000)
        ];


        public PlayerViewModel(IPlayerService playerService, IStateService stateService, HotkeyManager hotkeyManager,
            IEventService eventService, ISpEffectService spEffectService, IEmevdService emevdService,
            IDlcService dlcService, IEzStateService ezStateService, IGameTickService gameTickService,
            IParamService paramService, IDamageService damageService, IChrInsService chrInsService)
        {
            _playerService = playerService;
            _hotkeyManager = hotkeyManager;
            _eventService = eventService;
            _spEffectService = spEffectService;
            _emevdService = emevdService;
            _dlcService = dlcService;
            _ezStateService = ezStateService;
            _gameTickService = gameTickService;
            _paramService = paramService;
            _damageService = damageService;
            _chrInsService = chrInsService;

            RegisterHotkeys();

            stateService.Subscribe(State.Loaded, OnGameLoaded);
            stateService.Subscribe(State.FirstLoaded, OnGameFirstLoaded);
            stateService.Subscribe(State.NotLoaded, OnGameNotLoaded);
            stateService.Subscribe(State.FadedIn, OnFadedIn);

            SetRfbsCommand = new DelegateCommand(SetRfbs);
            SetMaxHpCommand = new DelegateCommand(SetMaxHp);
            SetCustomHpCommand = new DelegateCommand(SetCustomHp);
            DieCommand = new DelegateCommand(Die);

            EmptyFpCommand = new DelegateCommand(EmptyFp);
            SetMaxFpCommand = new DelegateCommand(SetMaxFp);
            SetCustomFpCommand = new DelegateCommand(SetCustomFp);

            SavePositionCommand = new DelegateCommand(SavePosition);
            RestorePositionCommand = new DelegateCommand(RestorePosition);

            GiveCurrencyCommand = new DelegateCommand(GiveCurrency);
            ApplyRuneArcCommand = new DelegateCommand(ApplyRuneArc);
            RestCommand = new DelegateCommand(Rest);

            SetMaxLevelCommand = new DelegateCommand(SetMaxLevel);
            SetRuneLevelOneCommand = new DelegateCommand(SetRuneLevelOne);
            LevelUpCommand = new DelegateCommand(LevelUp);
            GetPlayerInsCommand = new DelegateCommand(GetPlayerIns);
            ChangeHeroCommand = new DelegateCommand(ChangeHero);

            ApplyPrefs();
        }

        private bool _isDamageMultiplierEnabled;

        public bool IsDamageMultiplierEnabled
        {
            get => _isDamageMultiplierEnabled;
            set
            {
                if (SetProperty(ref _isDamageMultiplierEnabled, value))
                {
                    _damageService.ToggleDamageMultiplier(_isDamageMultiplierEnabled, OutgoingDamageMultiplier,
                        IncomingDamageMultiplier);
                }
            }
        }

        private float _outgoingDamageMultiplier = 1f;

        public float OutgoingDamageMultiplier
        {
            get => _outgoingDamageMultiplier;
            set
            {
                if (SetProperty(ref _outgoingDamageMultiplier, value))
                {
                    if (!IsDamageMultiplierEnabled) return;
                    _damageService.SetOutgoingMultiplier(_outgoingDamageMultiplier);
                }
            }
        }

        private float _incomingDamageMultiplier = 1f;

        public float IncomingDamageMultiplier
        {
            get => _incomingDamageMultiplier;
            set
            {
                if (SetProperty(ref _incomingDamageMultiplier, value))
                {
                    if (!IsDamageMultiplierEnabled) return;
                    _damageService.SetIncomingMultiplier(_incomingDamageMultiplier);
                }
            }
        }


        private bool _isPoiseDamageMultiplierEnabled;

        public bool IsPoiseDamageMultiplierEnabled
        {
            get => _isPoiseDamageMultiplierEnabled;
            set
            {
                if (SetProperty(ref _isPoiseDamageMultiplierEnabled, value))
                {
                    _damageService.TogglePoiseDamageMultiplier(_isPoiseDamageMultiplierEnabled,
                        OutgoingPoiseDamageMultiplier, IncomingDamageMultiplier);
                }
            }
        }

        private float _outgoingPoiseDamageMultiplier = 1f;

        public float OutgoingPoiseDamageMultiplier
        {
            get => _outgoingPoiseDamageMultiplier;
            set
            {
                if (SetProperty(ref _outgoingPoiseDamageMultiplier, value))
                {
                    if (!IsPoiseDamageMultiplierEnabled) return;
                    _damageService.SetPoiseOutgoingMultiplier(_outgoingPoiseDamageMultiplier);
                }
            }
        }

        private float _incomingPoiseDamageMultiplier = 1f;

        public float IncomingPoiseDamageMultiplier
        {
            get => _incomingPoiseDamageMultiplier;
            set
            {
                if (SetProperty(ref _incomingPoiseDamageMultiplier, value))
                {
                    if (!IsPoiseDamageMultiplierEnabled) return;
                    _damageService.SetPoiseIncomingMultiplier(_incomingPoiseDamageMultiplier);
                }
            }
        }


        #region Commands

        public ICommand SetRfbsCommand { get; set; }
        public ICommand SetMaxHpCommand { get; set; }
        public ICommand SetCustomHpCommand { get; set; }
        public ICommand DieCommand { get; set; }
        public ICommand EmptyFpCommand { get; set; }
        public ICommand SetMaxFpCommand { get; set; }
        public ICommand SetCustomFpCommand { get; set; }
        public ICommand SavePositionCommand { get; set; }
        public ICommand RestorePositionCommand { get; set; }

        public ICommand GiveCurrencyCommand { get; set; }
        public ICommand ApplyRuneArcCommand { get; set; }
        public ICommand RestCommand { get; set; }

        public ICommand SetMaxLevelCommand { get; set; }
        public ICommand SetRuneLevelOneCommand { get; set; }
        public ICommand LevelUpCommand { get; set; }

        public ICommand GetPlayerInsCommand { get; set; }
        public ICommand ChangeHeroCommand { get; set; }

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

        private int _currentHp;

        public int CurrentHp
        {
            get => _currentHp;
            set => SetProperty(ref _currentHp, value);
        }

        private int _currentMaxHp;

        public int CurrentMaxHp
        {
            get => _currentMaxHp;
            set => SetProperty(ref _currentMaxHp, value);
        }

        private string _customHp = SettingsManager.Default.SaveCustomHp;

        public string CustomHp
        {
            get => _customHp;
            set
            {
                if (SetProperty(ref _customHp, value))
                {
                    _customHpHasBeenSet = true;
                }
            }
        }

        private int _currentFp;

        public int CurrentFp
        {
            get => _currentFp;
            set => SetProperty(ref _currentFp, value);
        }

        private int _currentMaxFp;

        public int CurrentMaxFp
        {
            get => _currentMaxFp;
            set => SetProperty(ref _currentMaxFp, value);
        }

        private string _customFp = SettingsManager.Default.SaveCustomFp;

        public string CustomFp
        {
            get => _customFp;
            set
            {
                if (SetProperty(ref _customFp, value))
                {
                    _customFpHasBeenSet = true;
                }
            }
        }

        private bool _isHotEnabled;

        public bool IsHotEnabled
        {
            get => _isHotEnabled;
            set => SetProperty(ref _isHotEnabled, value);
        }

        private bool _isFpRegenEnabled;

        public bool IsFpRegenEnabled
        {
            get => _isFpRegenEnabled;
            set => SetProperty(ref _isFpRegenEnabled, value);
        }

        private bool _isNoSkillCooldownEnabled;

        public bool IsNoSkillCooldownEnabled
        {
            get => _isNoSkillCooldownEnabled;
            set
            {
                if (SetProperty(ref _isNoSkillCooldownEnabled, value))
                {
                    TryApplyNoSkillCooldown();
                    _playerService.NoSkillCooldown(_isNoSkillCooldownEnabled);
                }
            }
        }

        private bool _isNoUltimateCooldownEnabled;

        public bool IsNoUltimateCooldownEnabled
        {
            get => _isNoUltimateCooldownEnabled;
            set
            {
                if (SetProperty(ref _isNoUltimateCooldownEnabled, value))
                {
                    TryApplyNoUltimateCooldown();
                    _playerService.NoUltimateCooldown(_isNoUltimateCooldownEnabled);
                }
            }
        }

        public Heroes.HeroId[] HeroOptions { get; } =
            (Heroes.HeroId[])Enum.GetValues(typeof(Heroes.HeroId));

        private Heroes.HeroId _selectedHeroId = Heroes.HeroId.Wylder;

        public Heroes.HeroId SelectedHeroId
        {
            get => _selectedHeroId;
            set
            {
                if (SetProperty(ref _selectedHeroId, value))
                    OnPropertyChanged(nameof(OutfitOptions));
            }
        }

        private bool _isHpLocked;

        public bool IsHpLocked
        {
            get => _isHpLocked;
            set
            {
                if (SetProperty(ref _isHpLocked, value))
                {
                    _playerService.ToggleLockHp(_isHpLocked);
                    _playerService.ToggleNoDamage(_isHpLocked);
                    if (!_isHpLocked && !IsNoDamageEnabled)
                    {
                        _playerService.ToggleNoDamage(false);
                    }
                }
            }
        }
        
        private bool _isSetRfbsOnLoadEnabled;

        public bool IsSetRfbsOnLoadEnabled
        {
            get => _isSetRfbsOnLoadEnabled;
            set => SetProperty(ref _isSetRfbsOnLoadEnabled, value);
        }


        private bool _isPos1Saved;

        public bool IsPos1Saved
        {
            get => _isPos1Saved;
            set => SetProperty(ref _isPos1Saved, value);
        }

        private bool _isPos2Saved;

        public bool IsPos2Saved
        {
            get => _isPos2Saved;
            set => SetProperty(ref _isPos2Saved, value);
        }

        private bool _isStateIncluded;

        public bool IsStateIncluded
        {
            get => _isStateIncluded;
            set => SetProperty(ref _isStateIncluded, value);
        }

        private float _posX;

        public float PosX
        {
            get => _posX;
            set => SetProperty(ref _posX, value);
        }

        private float _posY;

        public float PosY
        {
            get => _posY;
            set => SetProperty(ref _posY, value);
        }

        private float _posZ;

        public float PosZ
        {
            get => _posZ;
            set => SetProperty(ref _posZ, value);
        }

        private bool _isNoDeathEnabled;

        public bool IsNoDeathEnabled
        {
            get => _isNoDeathEnabled;
            set
            {
                if (SetProperty(ref _isNoDeathEnabled, value))
                {
                    _playerService.ToggleNoDeath(_isNoDeathEnabled);
                }
            }
        }

        private bool _isNoDamageEnabled;

        public bool IsNoDamageEnabled
        {
            get => _isNoDamageEnabled;
            set
            {
                if (SetProperty(ref _isNoDamageEnabled, value))
                {
                    _playerService.ToggleNoDamage(_isNoDamageEnabled);
                }
            }
        }

        private bool _isNoHitEnabled;

        public bool IsNoHitEnabled
        {
            get => _isNoHitEnabled;
            set
            {
                if (SetProperty(ref _isNoHitEnabled, value))
                {
                    _playerService.ToggleNoHit(_isNoHitEnabled);
                }
            }
        }

        private bool _isInfiniteStaminaEnabled;

        public bool IsInfiniteStaminaEnabled
        {
            get => _isInfiniteStaminaEnabled;
            set
            {
                if (SetProperty(ref _isInfiniteStaminaEnabled, value))
                {
                    _playerService.ToggleDebugFlag(ChrDbgFlags.InfiniteStam, _isInfiniteStaminaEnabled);
                }
            }
        }

        private bool _isInfiniteConsumablesEnabled;

        public bool IsInfiniteConsumablesEnabled
        {
            get => _isInfiniteConsumablesEnabled;
            set
            {
                if (SetProperty(ref _isInfiniteConsumablesEnabled, value))
                {
                    _playerService.ToggleDebugFlag(Offsets.ChrDbgFlags.InfiniteGoods, _isInfiniteConsumablesEnabled);
                }
            }
        }


        private bool _isInfiniteFpEnabled;

        public bool IsInfiniteFpEnabled
        {
            get => _isInfiniteFpEnabled;
            set
            {
                if (SetProperty(ref _isInfiniteFpEnabled, value))
                {
                    _playerService.ToggleDebugFlag(ChrDbgFlags.InfiniteFp, _isInfiniteFpEnabled);
                }
            }
        }

        private bool _isOneShotEnabled;

        public bool IsOneShotEnabled
        {
            get => _isOneShotEnabled;
            set
            {
                if (SetProperty(ref _isOneShotEnabled, value))
                {
                    _playerService.ToggleDebugFlag(Offsets.ChrDbgFlags.OneShot, _isOneShotEnabled);
                }
            }
        }

        private bool _isInfinitePoiseEnabled;

        public bool IsInfinitePoiseEnabled
        {
            get => _isInfinitePoiseEnabled;
            set
            {
                if (SetProperty(ref _isInfinitePoiseEnabled, value))
                {
                    _playerService.ToggleInfinitePoise(_isInfinitePoiseEnabled);
                }
            }
        }

        private bool _isSilentEnabled;

        public bool IsSilentEnabled
        {
            get => _isSilentEnabled;
            set
            {
                if (SetProperty(ref _isSilentEnabled, value))
                {
                    _playerService.ToggleDebugFlag(Offsets.ChrDbgFlags.Silent, _isSilentEnabled, true);
                }
            }
        }

        private bool _isHiddenEnabled;

        public bool IsHiddenEnabled
        {
            get => _isHiddenEnabled;
            set
            {
                if (SetProperty(ref _isHiddenEnabled, value))
                {
                    _playerService.ToggleDebugFlag(Offsets.ChrDbgFlags.Hidden, _isHiddenEnabled, true);
                }
            }
        }

        private bool _isNoRuneLossEnabled;

        public bool IsNoRuneLossEnabled
        {
            get => _isNoRuneLossEnabled;
            set
            {
                if (SetProperty(ref _isNoRuneLossEnabled, value))
                {
                    _playerService.ToggleNoRuneLoss(_isNoRuneLossEnabled);
                }
            }
        }

        public Heroes.HeroId CurrentHeroId
        {
            get => _currentHeroId;
            private set
            {
                if (SetProperty(ref _currentHeroId, value))
                {
                    OnPropertyChanged(nameof(CurrentHeroName));
                    OnPropertyChanged(nameof(IsRevenant));
                    OnPropertyChanged(nameof(IsRecluse));
                }
            }
        }

        public string CurrentHeroName => Heroes.GetName(CurrentHeroId);

        public bool IsRevenant => CurrentHeroId == Heroes.HeroId.Revenant;

        public bool IsRecluse => CurrentHeroId == Heroes.HeroId.Recluse;

        public Ingredient[] MixcraftIngredientOptions { get; } =
            (Ingredient[])Enum.GetValues(typeof(Ingredient));

        public KeyValuePair<Cocktail, string>[] MixcraftCocktailOptions { get; } =
            Enum.GetValues(typeof(Cocktail))
                .Cast<Cocktail>()
                .OrderBy(cocktail => (int)cocktail)
                .Select(cocktail => new KeyValuePair<Cocktail, string>(
                    cocktail, cocktail.GetName()))
                .ToArray();


        private bool CanEditMixcraft => AreOptionsEnabled && !_pauseUpdates && IsRecluse;

        private Cocktail? _currentCocktail;

        public Cocktail? CurrentCocktail
        {
            get => _currentCocktail;
            set
            {
                if (!SetProperty(ref _currentCocktail, value)) return;
                if (!CanEditMixcraft || !value.HasValue) return;

                _playerService.SetMixcraftCocktail(value.Value);
                RefreshMixcraft();
            }
        }

        private Ingredient _mixcraftIngredient1;

        public Ingredient MixcraftIngredient1
        {
            get => _mixcraftIngredient1;
            set => SetMixcraftIngredient(ref _mixcraftIngredient1, value, 0, nameof(MixcraftIngredient1));
        }

        private Ingredient _mixcraftIngredient2;

        public Ingredient MixcraftIngredient2
        {
            get => _mixcraftIngredient2;
            set => SetMixcraftIngredient(ref _mixcraftIngredient2, value, 1, nameof(MixcraftIngredient2));
        }

        private Ingredient _mixcraftIngredient3;

        public Ingredient MixcraftIngredient3
        {
            get => _mixcraftIngredient3;
            set => SetMixcraftIngredient(ref _mixcraftIngredient3, value, 2, nameof(MixcraftIngredient3));
        }


        private int _runeLevel;

        public int RuneLevel
        {
            get => _runeLevel;
            private set => SetProperty(ref _runeLevel, value);
        }

        private int _vigor;

        public int Vigor
        {
            get => _vigor;
            set => SetProperty(ref _vigor, value);
        }

        private int _mind;

        public int Mind
        {
            get => _mind;
            set => SetProperty(ref _mind, value);
        }

        private int _endurance;

        public int Endurance
        {
            get => _endurance;
            set => SetProperty(ref _endurance, value);
        }

        private int _strength;

        public int Strength
        {
            get => _strength;
            set => SetProperty(ref _strength, value);
        }

        private int _dexterity;

        public int Dexterity
        {
            get => _dexterity;
            set => SetProperty(ref _dexterity, value);
        }

        private int _intelligence;

        public int Intelligence
        {
            get => _intelligence;
            set => SetProperty(ref _intelligence, value);
        }

        private int _faith;

        public int Faith
        {
            get => _faith;
            set => SetProperty(ref _faith, value);
        }

        private int _arcane;

        public int Arcane
        {
            get => _arcane;
            set => SetProperty(ref _arcane, value);
        }

        private int _scadu;

        public int Scadu
        {
            get => _scadu;
            set => SetProperty(ref _scadu, value);
        }

        private int _spiritAsh;

        public int SpiritAsh
        {
            get => _spiritAsh;
            set => SetProperty(ref _spiritAsh, value);
        }

        public KeyValuePair<Currency, string>[] CurrencyOptions { get; } =
        [
            new(Currency.Runes, "Runes"),
            new(Currency.Murk, "Murk"),
            new(Currency.SovereignSigils, "Sovereign Sigils")
        ];

        private Currency _selectedCurrency = Currency.Runes;

        public Currency SelectedCurrency
        {
            get => _selectedCurrency;
            set => SetProperty(ref _selectedCurrency, value);
        }

        private int _currencyAmount = 10000;

        public int CurrencyAmount
        {
            get => _currencyAmount;
            set => SetProperty(ref _currencyAmount, value);
        }


        private int _currentAnimation;

        public int CurrentAnimation
        {
            get => _currentAnimation;
            set => SetProperty(ref _currentAnimation, value);
        }

        private float _playerSpeed;

        public float PlayerSpeed
        {
            get => _playerSpeed;
            set
            {
                if (SetProperty(ref _playerSpeed, value))
                {
                    _playerService.SetSpeed(value);
                    if (IsRememberSpeedEnabled && Math.Abs(value - DefaultSpeed) > Epsilon)
                    {
                        SettingsManager.Default.PlayerSpeed = value;
                    }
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
                        SettingsManager.Default.RememberPlayerSpeed = _isRememberSpeedEnabled;

                        if (Math.Abs(PlayerSpeed - DefaultSpeed) > Epsilon)
                        {
                            SettingsManager.Default.PlayerSpeed = PlayerSpeed;
                        }
                    }
                    else
                    {
                        SettingsManager.Default.PlayerSpeed = DefaultSpeed;
                        SettingsManager.Default.RememberPlayerSpeed = _isRememberSpeedEnabled;
                    }
                }
            }
        }

        private bool _isAutoSetNewGameSevenEnabled;

        public bool IsAutoSetNewGameSevenEnabled
        {
            get => _isAutoSetNewGameSevenEnabled;
            set => SetProperty(ref _isAutoSetNewGameSevenEnabled, value);
        }

        private bool _isResetWorldIncluded;

        public bool IsResetWorldIncluded
        {
            get => _isResetWorldIncluded;
            set => SetProperty(ref _isResetWorldIncluded, value);
        }

        private MapLocation _mapLocation;

        public MapLocation MapLocation
        {
            get => _mapLocation;
            set => SetProperty(ref _mapLocation, value);
        }

        private bool _showPlayerLocation;

        public bool ShowPlayerLocation
        {
            get => _showPlayerLocation;
            set => SetProperty(ref _showPlayerLocation, value);
        }

        #endregion

        #region Public Methods

        public void PauseUpdates() => _pauseUpdates = true;
        public void ResumeUpdates() => _pauseUpdates = false;
        public void SetHp(int hp) => _playerService.SetHp(hp);
        public void SetFp(int fp) => _playerService.SetFp(fp);

        public void SetStat(string statName, int value)
        {
            if (Enum.TryParse<Offsets.GameDataMan.PlayerGameDataOffsets>(statName, out var offset))
            {
                _playerService.SetStat((int)offset, value);
            }
        }

        public void SetSpeed(float value) => PlayerSpeed = value;

        #endregion

        #region Private Methods

        private void OnGameLoaded()
        {
            AreOptionsEnabled = true;

            RefreshHeroStats(true);
            _gameTickService.Subscribe(PlayerTick);
            _pauseUpdates = false;
            IsDlcAvailable = _dlcService.IsDlcAvailable;
        }

        private void OnFadedIn()
        {
            if (IsSetRfbsOnLoadEnabled) SetRfbs();
            if (IsNoDeathEnabled) _playerService.ToggleNoDeath(true);
            if (IsNoDamageEnabled) _playerService.ToggleNoDamage(true);
            if (IsNoHitEnabled) _playerService.ToggleNoHit(true);
            if (IsNoSkillCooldownEnabled) _playerService.NoSkillCooldown(true);
            if (IsNoUltimateCooldownEnabled) _playerService.NoUltimateCooldown(true);
            if (IsInfiniteStaminaEnabled) _playerService.ToggleDebugFlag(ChrDbgFlags.InfiniteStam, true);
            if (IsInfiniteFpEnabled) _playerService.ToggleDebugFlag(ChrDbgFlags.InfiniteFp, true);
            RestoreSavedState();
        }

        private void OnGameFirstLoaded()
        {
            if (IsInfiniteConsumablesEnabled) _playerService.ToggleDebugFlag(Offsets.ChrDbgFlags.InfiniteGoods, true);
            if (IsOneShotEnabled) _playerService.ToggleDebugFlag(Offsets.ChrDbgFlags.OneShot, true);
            if (IsInfinitePoiseEnabled) _playerService.ToggleInfinitePoise(true);
            if (IsSilentEnabled) _playerService.ToggleDebugFlag(Offsets.ChrDbgFlags.Silent, true);
            if (IsHiddenEnabled) _playerService.ToggleDebugFlag(Offsets.ChrDbgFlags.Hidden, true);

            if (IsDamageMultiplierEnabled)
                _damageService.ToggleDamageMultiplier(true, OutgoingDamageMultiplier, IncomingDamageMultiplier);
            if (IsPoiseDamageMultiplierEnabled)
                _damageService.TogglePoiseDamageMultiplier(true, OutgoingPoiseDamageMultiplier,
                    IncomingDamageMultiplier);
            _pauseUpdates = false;
        }

        private void OnGameNotLoaded()
        {
            AreOptionsEnabled = false;
            _pauseUpdates = true;
            _gameTickService.Unsubscribe(PlayerTick);
            CurrentHeroId = default;
            ClearRevenantSummons();
            RefreshMixcraft();
        }

        private void RegisterHotkeys()
        {
            _hotkeyManager.RegisterAction(HotkeyActions.SetMaxFp,
                () => SafeExecute(SetMaxFp));
            _hotkeyManager.RegisterAction(HotkeyActions.EmptyFp,
                () => SafeExecute(EmptyFp));
            _hotkeyManager.RegisterAction(HotkeyActions.PlayerSetCustomFp,
                () => SafeExecute(SetCustomFp));
            _hotkeyManager.RegisterAction(HotkeyActions.PlayerLevelUp,
                () => SafeExecute(LevelUp));
            _hotkeyManager.RegisterAction(HotkeyActions.GiveCurrency,
                () => SafeExecute(GiveCurrency));
            _hotkeyManager.RegisterAction(HotkeyActions.ChangeHero,
                () => SafeExecute(ChangeHero));
            _hotkeyManager.RegisterAction(HotkeyActions.NoSkillCooldown,
                () => SafeExecute(() => IsNoSkillCooldownEnabled = !IsNoSkillCooldownEnabled));
            _hotkeyManager.RegisterAction(HotkeyActions.NoUltimateCooldown,
                () => SafeExecute(() => IsNoUltimateCooldownEnabled = !IsNoUltimateCooldownEnabled));
            _hotkeyManager.RegisterAction(HotkeyActions.SetRfbs, SetRfbs);
            _hotkeyManager.RegisterAction(HotkeyActions.SetMaxHp, SetMaxHp);
            _hotkeyManager.RegisterAction(HotkeyActions.SavePos1, () => SavePosition(0));
            _hotkeyManager.RegisterAction(HotkeyActions.SavePos2, () => SavePosition(1));
            _hotkeyManager.RegisterAction(HotkeyActions.RestorePos1, () => RestorePosition(0));
            _hotkeyManager.RegisterAction(HotkeyActions.RestorePos2, () => RestorePosition(1));
            _hotkeyManager.RegisterAction(HotkeyActions.NoDeath,
                () => { IsNoDeathEnabled = !IsNoDeathEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.NoDamage,
                () => { IsNoDamageEnabled = !IsNoDamageEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.InfiniteStamina,
                () => { IsInfiniteStaminaEnabled = !IsInfiniteStaminaEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.InfiniteConsumables,
                () => { IsInfiniteConsumablesEnabled = !IsInfiniteConsumablesEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.InfiniteFp,
                () => { IsInfiniteFpEnabled = !IsInfiniteFpEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.OneShot, () => { IsOneShotEnabled = !IsOneShotEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.InfinitePoise,
                () => { IsInfinitePoiseEnabled = !IsInfinitePoiseEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.Silent, () => { IsSilentEnabled = !IsSilentEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.Hidden, () => { IsHiddenEnabled = !IsHiddenEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.TogglePlayerSpeed, ToggleSpeed);
            _hotkeyManager.RegisterAction(HotkeyActions.IncreasePlayerSpeed,
                () => SetSpeed(Math.Min(10, PlayerSpeed + 0.25f)));
            _hotkeyManager.RegisterAction(HotkeyActions.DecreasePlayerSpeed,
                () => SetSpeed(Math.Max(0, PlayerSpeed - 0.25f)));
            _hotkeyManager.RegisterAction(HotkeyActions.PlayerSetCustomHp, SetCustomHp);
            _hotkeyManager.RegisterAction(HotkeyActions.NoHit, () => { IsNoHitEnabled = !IsNoHitEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.HealOverTime, () => { IsHotEnabled = !IsHotEnabled; });

            _hotkeyManager.RegisterAction(HotkeyActions.RfbsOnLoad,
                () => { IsSetRfbsOnLoadEnabled = !IsSetRfbsOnLoadEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.NoRuneLossOnDeath,
                () => { IsNoRuneLossEnabled = !IsNoRuneLossEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.Level1, SetRuneLevelOne);
            _hotkeyManager.RegisterAction(HotkeyActions.MaxLevel, SetMaxLevel);
            _hotkeyManager.RegisterAction(HotkeyActions.FpRegen, () => { IsFpRegenEnabled = !IsFpRegenEnabled; });
            _hotkeyManager.RegisterAction(HotkeyActions.LockHp, () => { IsHpLocked = !IsHpLocked; });
        }

        private void SafeExecute(Action action)
        {
            if (!AreOptionsEnabled) return;
            action();
        }

        private void PlayerTick()
        {
            if (_pauseUpdates) return;
            if (_playerService.GetPlayerIns() == 0) return;

            if (IsHotEnabled) TryApplyHot();

            if (IsFpRegenEnabled) TryApplyFpRegen();

            CurrentHp = _playerService.GetCurrentHp();
            CurrentMaxHp = _playerService.GetMaxHp();
            CurrentFp = _playerService.GetCurrentFp();
            CurrentMaxFp = _playerService.GetMaxFp();
            PlayerSpeed = _playerService.GetSpeed();
            CurrentAnimation = _playerService.GetCurrentAnimation();
            if (ShowPlayerLocation) MapLocation = _playerService.GetMapLocation();
            if (IsNoSkillCooldownEnabled) TryApplyNoSkillCooldown();
            if (IsNoUltimateCooldownEnabled) TryApplyNoUltimateCooldown();
            RefreshHeroStats();
            RefreshRevenantSummons();
            RefreshMixcraft();
        }

        private void ChangeHero()
        {
            if (!AreOptionsEnabled || _pauseUpdates) return;

            _playerService.ChangeHero(SelectedHeroId, SelectedOutfit);
            RefreshHeroStats(true);
        }

        public KeyValuePair<Heroes.Outfit, string>[] OutfitOptions =>
            Enum.GetValues(typeof(Heroes.Outfit))
                .Cast<Heroes.Outfit>()
                .OrderBy(outfit => (int)outfit)
                .Select(outfit => new KeyValuePair<Heroes.Outfit, string>(
                    outfit, Heroes.GetOutfitName(SelectedHeroId, outfit)))
                .ToArray();


        private Heroes.Outfit _selectedOutfit = Heroes.Outfit.LastEquipped;

        public Heroes.Outfit SelectedOutfit
        {
            get => _selectedOutfit;
            set => SetProperty(ref _selectedOutfit, value);
        }

        private void TryApplyHot()
        {
            int currentHp = _playerService.GetCurrentHp();
            int maxHp = _playerService.GetMaxHp();

            if (currentHp >= maxHp) return;
            int hpToSet = Math.Min(currentHp + (int)(maxHp * 0.033), maxHp);
            _playerService.SetHp(hpToSet);
        }

        private void TryApplyFpRegen()
        {
            int currentFp = _playerService.GetCurrentFp();
            int maxFp = _playerService.GetMaxFp();

            if (currentFp >= maxFp) return;
            int fpToSet = Math.Min(currentFp + (int)(maxFp * 0.033), maxFp);
            _playerService.SetFp(fpToSet);
        }

        private void TryApplyNoSkillCooldown()
        {
            float currentSkillCooldown = _playerService.GetCurrentSkillTimer();
            float maxSkillCooldown = _playerService.GetMaxSkillTimer();

            if (currentSkillCooldown == 0f) return;
            _playerService.SetCurrentSkillTimer(maxSkillCooldown);
        }

        private void TryApplyNoUltimateCooldown()
        {
            float currentUltimateCooldown = _playerService.GetCurrentUltimateTimer();
            float maxUltimateCooldown = _playerService.GetMaxUltimateTimer();

            if (currentUltimateCooldown >= maxUltimateCooldown) return;
            _playerService.SetCurrentUltimateTimer(maxUltimateCooldown);
        }

        private void RefreshHeroStats(bool refresh = false)
        {
            var heroId = _playerService.GetHeroId();
            int runeLevel = _playerService.GetRuneLevel();

            if (!refresh && CurrentHeroId == heroId && RuneLevel == runeLevel) return;

            CurrentHeroId = heroId;
            RuneLevel = runeLevel;
            LoadStats();
        }

        private void RefreshRevenantSummons()
        {
            if (!IsRevenant)
            {
                ClearRevenantSummons();
                return;
            }

            var entries = _chrInsService.GetNearbyChrInsEntries();

            foreach (var summon in RevenantSummons)
            {
                var entry = entries.FirstOrDefault(entry =>
                    entry.ChrIns != 0 &&
                    _chrInsService.GetNpcParamId(entry.ChrIns) == summon.NpcParamId);

                if (entry == null)
                {
                    summon.Clear();
                    continue;
                }

                summon.Update(
                    _chrInsService.GetCurrentHp(entry.ChrIns),
                    _chrInsService.GetMaxHp(entry.ChrIns));

                summon.OnHeal = HealRevenantSummon;
            }
        }

        private void ClearRevenantSummons()
        {
            foreach (var summon in RevenantSummons)
                summon.Clear();
        }

        private void SetMixcraftIngredient(ref Ingredient field,
            Ingredient value, int slot, string propertyName)
        {
            if (!SetProperty(ref field, value, propertyName)) return;
            if (!CanEditMixcraft) return;

            _playerService.SetMixcraftIngredient(slot, value);
            RefreshMixcraft();
        }

        private void RefreshMixcraft()
        {
            var ingredients = IsRecluse
                ? _playerService.GetMixcraftIngredients()
                : null;

            Ingredient first = ingredients?[0] ?? Ingredient.Empty;
            Ingredient second = ingredients?[1] ?? Ingredient.Empty;
            Ingredient third = ingredients?[2] ?? Ingredient.Empty;

            Cocktail? cocktail = ingredients == null
                ? null
                : RecluseMixcraft.GetCocktail(first, second, third);

            SetProperty(ref _mixcraftIngredient1, first, nameof(MixcraftIngredient1));
            SetProperty(ref _mixcraftIngredient2, second, nameof(MixcraftIngredient2));
            SetProperty(ref _mixcraftIngredient3, third, nameof(MixcraftIngredient3));
            SetProperty(ref _currentCocktail, cocktail, nameof(CurrentCocktail));
        }

        private void LoadStats()
        {
            Stats stats = _playerService.GetStats();
            Vigor = stats.Vigor;
            Mind = stats.Mind;
            Endurance = stats.Endurance;
            Strength = stats.Strength;
            Dexterity = stats.Dexterity;
            Intelligence = stats.Intelligence;
            Faith = stats.Faith;
            Arcane = stats.Arcane;
        }

        private ChrInsEntry GetRevenantSummon(RevenantSummonViewModel summon)
        {
            if (!AreOptionsEnabled || _pauseUpdates || !IsRevenant)
                return null;

            var entries = _chrInsService.GetNearbyChrInsEntries()
                .Where(entry =>
                    entry.ChrIns != 0 &&
                    _chrInsService.GetNpcParamId(entry.ChrIns) == summon.NpcParamId)
                .Take(2)
                .ToArray();

            return entries.Length == 1 ? entries[0] : null;
        }

        private void HealRevenantSummon(RevenantSummonViewModel summon)
        {
            var entry = GetRevenantSummon(summon);
            if (entry == null) return;

            int currentHp = _chrInsService.GetCurrentHp(entry.ChrIns);
            int maxHp = _chrInsService.GetMaxHp(entry.ChrIns);

            if (currentHp <= 0 || maxHp <= 0) return;

            _chrInsService.SetHp(entry.ChrIns, maxHp);
            summon.Update(_chrInsService.GetCurrentHp(entry.ChrIns), maxHp);
        }

        private void SetRfbs() => _playerService.SetRfbs();
        private void SetMaxHp() => _playerService.SetFullHp();
        private void SetMaxFp() => _playerService.SetFullFp();
        private void EmptyFp() => _playerService.SetFp(0);
        private void Die() => _playerService.SetHp(0);

        private void SetCustomHp()
        {
            if (!_customHpHasBeenSet) return;
            var (customHp, error) = ParseCustomVal(CustomHp, CurrentMaxHp);
            if (customHp == null)
            {
                MsgBox.Show(error, "Invalid Input");
                return;
            }

            if (customHp > CurrentMaxHp)
                customHp = CurrentMaxHp;

            _playerService.SetHp(customHp.Value);
            SettingsManager.Default.SaveCustomHp = CustomHp;
            SettingsManager.Default.Save();
        }

        private void SetCustomFp()
        {
            if (!_customFpHasBeenSet) return;
            var (customFp, error) = ParseCustomVal(CustomFp, CurrentMaxFp);
            if (customFp == null)
            {
                MsgBox.Show(error, "Invalid Input");
                return;
            }

            if (customFp > CurrentMaxFp)
                customFp = CurrentMaxFp;

            _playerService.SetFp(customFp.Value);
            SettingsManager.Default.SaveCustomFp = CustomFp;
            SettingsManager.Default.Save();
        }

        private (int? value, string error) ParseCustomVal(string input, int maxValue)
        {
            input = input?.Trim();
            if (string.IsNullOrEmpty(input))
                return (null, "Please enter a value");

            if (input.EndsWith("%"))
            {
                if (double.TryParse(input.TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture,
                        out var percent))
                    return ((int)(percent / 100.0 * maxValue), null);
                return (null, "Invalid percentage format");
            }

            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var absolute))
                return (absolute, null);

            return (null, "Enter a number or percentage (e.g. 545 or 40%)");
        }

        private void SavePosition(object parameter)
        {
            int index = Convert.ToInt32(parameter);
            var state = index == 0 ? _saveState1 : _saveState2;
            if (index == 0) IsPos1Saved = true;
            else IsPos2Saved = true;

            state.IncludesState = IsStateIncluded;
            if (IsStateIncluded)
            {
                state.Hp = CurrentHp;
                state.Fp = _playerService.GetCurrentFp();
                state.Sp = _playerService.GetCurrentSp();
            }

            _playerService.SavePos(index);
        }

        private void RestorePosition(object parameter)
        {
            int index = Convert.ToInt32(parameter);

            if (!AreOptionsEnabled || _pauseUpdates) return;
            if (index == 0 && !IsPos1Saved) return;
            if (index == 1 && !IsPos2Saved) return;

            if (!_playerService.RestorePos(index, out bool requiresLoading))
            {
                return;
            }

            var saved = index == 0 ? _saveState1 : _saveState2;
            if (!IsStateIncluded || !saved.IncludesState) return;

            _pendingRestoreState = new CharacterState { Hp = saved.Hp, Fp = saved.Fp, Sp = saved.Sp };

            if (!requiresLoading) RestoreSavedState();
        }
        
        private void RestoreSavedState()
        {
            if (_pendingRestoreState != null)
            {
                var state = _pendingRestoreState;
                _pendingRestoreState = null;

                _playerService.SetHp(state.Hp);
                _playerService.SetFp(state.Fp);
                _playerService.SetSp(state.Sp);
            }
        }

        private void ApplyRuneArc()
        {
            var playerIns = _playerService.GetPlayerIns();
            _spEffectService.ApplySpEffect(playerIns, SpEffect.RuneArc);
        }


        private void GiveCurrency()
        {
            if (!AreOptionsEnabled || _pauseUpdates) return;

            switch (SelectedCurrency)
            {
                case Currency.Runes:
                    _playerService.GiveRunes(CurrencyAmount);
                    break;

                case Currency.Murk:
                    _playerService.GiveMurks(CurrencyAmount);
                    break;

                case Currency.SovereignSigils:
                    _playerService.GiveSovereignSigils(CurrencyAmount);
                    break;
            }
        }

        private void ToggleSpeed()
        {
            if (!AreOptionsEnabled) return;

            if (!IsApproximately(PlayerSpeed, DefaultSpeed))
            {
                _playerDesiredSpeed = PlayerSpeed;
                SetSpeed(DefaultSpeed);
            }
            else if (_playerDesiredSpeed >= 0)
            {
                SetSpeed(_playerDesiredSpeed);
            }
        }

        private bool IsApproximately(float a, float b)
        {
            return Math.Abs(a - b) < Epsilon;
        }

        private void Rest()
        {
            if (IsResetWorldIncluded) _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.FadeOutAndPassTime(true));
            else _emevdService.ExecuteEmevdCommand(Emevd.EmevdCommands.Rest);
        }


        private void ApplyPrefs()
        {
            _isRememberSpeedEnabled = SettingsManager.Default.RememberPlayerSpeed;
            OnPropertyChanged(nameof(IsRememberSpeedEnabled));
            if (_isRememberSpeedEnabled) _playerDesiredSpeed = SettingsManager.Default.PlayerSpeed;
        }


        private void SetRuneLevelOne()
        {
            _playerService.SetRuneLevel(1);
        }

        private void LevelUp()
        {
            var currentLevel = _playerService.GetRuneLevel();
            if (currentLevel < 1 || currentLevel >= 15) return;
            _playerService.SetRuneLevel(currentLevel + 1);
        }

        private void SetMaxLevel()
        {
            _playerService.SetRuneLevel(15);
        }


        private static readonly Brush FoundColour = Brushes.Chartreuse;
        private static readonly Brush NotFoundColour = Brushes.Red;

        private string _playerInsText;

        public string PlayerInsText
        {
            get => _playerInsText;
            set => SetProperty(ref _playerInsText, value);
        }

        private Brush _playerInsColour;

        public Brush PlayerInsColour
        {
            get => _playerInsColour;
            set => SetProperty(ref _playerInsColour, value);
        }

        private void GetPlayerIns()
        {
            var playerIns = _playerService.GetPlayerIns();

            if (playerIns == 0)
            {
                PlayerInsText = "Not Found";
                PlayerInsColour = NotFoundColour;
                return;
            }

            PlayerInsText = "0x" + playerIns.ToString("X");
            PlayerInsColour = FoundColour;

#if DEBUG
            Console.WriteLine(PlayerInsText);
#endif
        }

        #endregion
    }
}