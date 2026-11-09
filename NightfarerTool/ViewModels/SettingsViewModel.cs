using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using H.Hooks;
using NightfarerTool.Core;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Utilities;
using NightfarerTool.Views.Windows;
using Key = H.Hooks.Key;
using KeyboardEventArgs = H.Hooks.KeyboardEventArgs;

namespace NightfarerTool.ViewModels;

public class SettingsViewModel : BaseViewModel
{
    private readonly ISettingsService _settingsService;
    private readonly HotkeyManager _hotkeyManager;

    private readonly Dictionary<string, HotkeyBindingViewModel> _hotkeyLookup;

    private string _currentSettingHotkeyId;
    private LowLevelKeyboardHook _tempHook;
    private Keys _currentKeys;

    public SearchableGroupedCollection<string, HotkeyBindingViewModel> Hotkeys { get; }

    public SettingsViewModel(ISettingsService settingsService, HotkeyManager hotkeyManager, IStateService stateService,
        ActivateOnLaunchViewModel activateOnLaunchViewModel)
    {
        _settingsService = settingsService;
        _hotkeyManager = hotkeyManager;
        _activateOnLaunchViewModel = activateOnLaunchViewModel;


        stateService.Subscribe(State.AppStart, OnAppStart);
        stateService.Subscribe(State.Loaded, OnGameLoaded);
        stateService.Subscribe(State.NotLoaded, OnGameNotLoaded);
        stateService.Subscribe(State.Attached, OnGameAttached);


        var groupedHotkeys = new Dictionary<string, List<HotkeyBindingViewModel>>
        {
            ["Player"] =
            [
                new("Set RFBS", HotkeyActions.SetRfbs),
                new("Set Max HP", HotkeyActions.SetMaxHp),
                new("Set Custom HP", HotkeyActions.PlayerSetCustomHp),
                new("Lock HP", HotkeyActions.LockHp),
                new("Save Position 1", HotkeyActions.SavePos1),
                new("Save Position 2", HotkeyActions.SavePos2),
                new("Restore Position 1", HotkeyActions.RestorePos1),
                new("Restore Position 2", HotkeyActions.RestorePos2),
                new("No Death", HotkeyActions.NoDeath),
                new("No Damage", HotkeyActions.NoDamage),
                new("No Hit", HotkeyActions.NoHit),
                new("Infinite Stamina", HotkeyActions.InfiniteStamina),
                new("Infinite Consumables", HotkeyActions.InfiniteConsumables),
                new("Infinite FP", HotkeyActions.InfiniteFp),
                new("One Shot", HotkeyActions.OneShot),
                new("Infinite Poise", HotkeyActions.InfinitePoise),
                new("Silent", HotkeyActions.Silent),
                new("Hidden", HotkeyActions.Hidden),
                new("Toggle Speed", HotkeyActions.TogglePlayerSpeed),
                new("Increase Speed", HotkeyActions.IncreasePlayerSpeed),
                new("Decrease Speed", HotkeyActions.DecreasePlayerSpeed),
                new("RFBS On Load", HotkeyActions.RfbsOnLoad),
                new("No Rune Loss On Death", HotkeyActions.NoRuneLossOnDeath),
                new("Rune Level 1", HotkeyActions.Level1),
                new("Max Rune Level", HotkeyActions.MaxLevel),
                new("HP Regen", HotkeyActions.HealOverTime),
                new("FP Regen", HotkeyActions.FpRegen),
                new("Set Max FP", HotkeyActions.SetMaxFp),
                new("Empty FP", HotkeyActions.EmptyFp),
                new("Set Custom FP", HotkeyActions.PlayerSetCustomFp),
                new("Level Up Player", HotkeyActions.PlayerLevelUp),
                new("Give Currency", HotkeyActions.GiveCurrency),
                new("Change Hero", HotkeyActions.ChangeHero),
                new("No Skill Cd", HotkeyActions.NoSkillCooldown),
                new("No Ultimate Cd", HotkeyActions.NoUltimateCooldown),
            ],
            ["Enemies"] =
            [
                new("All No Death", HotkeyActions.AllNoDeath),
                new("All No Damage", HotkeyActions.AllNoDamage),
                new("All No Hit", HotkeyActions.AllNoHit),
                new("All No Attack", HotkeyActions.AllNoAttack),
                new("All No Move", HotkeyActions.AllNoMove),
                new("All Disable AI", HotkeyActions.AllDisableAi),
                new("Targeting View", HotkeyActions.AllTargetingView),
                new("Draw Enemy Nav Route", HotkeyActions.DrawNavigationRoute),
                new("Lion Lightning Phase", HotkeyActions.LionLightning),
                new("Lion Frost Phase", HotkeyActions.LionFrost),
                new("Lion Wind Phase", HotkeyActions.LionWind),
                new("Lion Lock Phase", HotkeyActions.LionLockPhase),
                new("Lock Gladius Phase", HotkeyActions.GladiusLockPhase),
                new("Lock Ed Gladius Phase", HotkeyActions.EverdarkGladiusLockPhase),
                new("Toggle Gladius Phase", HotkeyActions.GladiusTogglePhase),
                new("Toggle Ed Gladius Phase", HotkeyActions.EverdarkTogglePhase),
            ],

            ["Target"] =
            [
                new("Enable Target Options", HotkeyActions.EnableTargetOptions),
                new("Kill Target", HotkeyActions.KillTarget),
                new("Set Max HP", HotkeyActions.SetTargetMaxHp),
                new("Set Target Custom HP", HotkeyActions.SetTargetCustomHp),
                new("Freeze Hp", HotkeyActions.FreezeTargetHp),
                new("Show all resistances", HotkeyActions.ShowAllResistances),
                new("Pop out resistances", HotkeyActions.PopoutResistances),
                new("Increase Speed", HotkeyActions.IncreaseTargetSpeed),
                new("Decrease Speed", HotkeyActions.DecreaseTargetSpeed),
                new("Toggle Speed", HotkeyActions.ToggleTargetSpeed),
                new("Increment Force Act", HotkeyActions.IncrementForceAct),
                new("Decrement Force Act", HotkeyActions.DecrementForceAct),
                new("Set Force Act to 0", HotkeyActions.SetForceActToZero),
                new("Disable Target AI", HotkeyActions.DisableTargetAi),
                new("Disable All AI But Target", HotkeyActions.DisableAllExceptTargetAi),
                new("No Stagger", HotkeyActions.TargetNoStagger),
                new("Repeat Act", HotkeyActions.TargetRepeatAct),
                new("Targeting View", HotkeyActions.TargetTargetingView),
                new("Open Attack Info", HotkeyActions.ShowAttackInfo),
                new("Open Defenses", HotkeyActions.ShowDefenses),
                new("Open Special Effects", HotkeyActions.ShowTargetSpEffects),
                new("No Move", HotkeyActions.TargetNoMove),
                new("No Attack", HotkeyActions.TargetNoAttack),
                new("Force Act Sequence", HotkeyActions.ForceActSequence),
                new("Play Animation", HotkeyActions.PlayAnimation),
                new("Toggle Target Poise", HotkeyActions.TogglePoise),
                new("Toggle Target Sleep", HotkeyActions.ToggleSleep),
                new("Toggle Target Poison", HotkeyActions.TogglePoison),
                new("Toggle Target Rot", HotkeyActions.ToggleRot),
                new("Toggle Target Frost", HotkeyActions.ToggleFrost),
                new("Toggle Target Bleed", HotkeyActions.ToggleBleed),
                new("Open Target AI Window", HotkeyActions.AiInfo),
                new("Draw Stance Crit", HotkeyActions.DrawStance),
                new("Draw Backstab", HotkeyActions.DrawBackstab),
                new("Kill All Except Target", HotkeyActions.KillAllExceptTarget),
                new("Reset Target Position", HotkeyActions.ResetTargetPosition),
                new("Toggle Target Madness", HotkeyActions.ToggleMadness),
                new("Toggle Target Death Blight", HotkeyActions.ToggleDeathblight),
            ],
            ["Utility"] =
            [
                new("Quitout", HotkeyActions.Quitout),
                new("End Expedition", HotkeyActions.EndExpedition),
                new("Noclip", HotkeyActions.Noclip),
                new("Increase Game Speed", HotkeyActions.IncreaseGameSpeed),
                new("Decrease Game Speed", HotkeyActions.DecreaseGameSpeed),
                new("Toggle Game Speed", HotkeyActions.ToggleGameSpeed),
                new("Toggle 7x Game Speed", HotkeyActions.ToggleSevenSpeed),
                new("Increase NoClip Speed", HotkeyActions.IncreaseNoClipSpeed),
                new("Decrease NoClip Speed", HotkeyActions.DecreaseNoClipSpeed),
                new("Toggle Free Cam", HotkeyActions.ToggleFreeCam),
                new("Toggle Freeze World", HotkeyActions.ToggleFreezeWorld),
                new("Move Free Cam to Player", HotkeyActions.MoveCamToPlayer),
                new("Move Player to Free Cam", HotkeyActions.MovePlayerToCam),
                new("Move Player when Free Cam", HotkeyActions.ToggleFreeCamPlayerMovement),
                new("Draw Hitbox", HotkeyActions.DrawHitbox),
                new("Draw Player Sound", HotkeyActions.DrawPlayerSound),
                new("Draw Ragdolls", HotkeyActions.DrawRagdolls),
                new("Draw Poise Bars", HotkeyActions.DrawPoiseBars),
                new("Draw Low Hit", HotkeyActions.DrawLowHit),
                new("Draw High Hit", HotkeyActions.DrawHighHit),
                new("Upgrade", HotkeyActions.Upgrade),
                new("Set 20 FPS", HotkeyActions.Set20Fps),
                new("Set 30 FPS", HotkeyActions.Set30Fps),
                new("Set 60 FPS", HotkeyActions.Set60Fps),
                new("Set 90 FPS", HotkeyActions.Set90Fps),
                new("Set 120 FPS", HotkeyActions.Set120Fps),
                new("Set 180 FPS", HotkeyActions.Set180Fps),
                new("Set 240 FPS", HotkeyActions.Set240Fps),
                new("Change Garb", HotkeyActions.OpenGarbShop),
                new("Hide Map", HotkeyActions.HideMap),
                new("Hide Characters", HotkeyActions.HideCharacters),
                new("Disable KB for No Clip", HotkeyActions.DisableKbForNoClip),
                new("Toggle Rain", HotkeyActions.ToggleRain),
                new("Expedition Menu", HotkeyActions.OpenCommenceExpeditionMenu),
                new("Collector's Catalogue", HotkeyActions.OpenCatalogShop),
                new("Small Jar Bazaar", HotkeyActions.OpenJarShop),
                new("Open Relic Rites", HotkeyActions.OpenRelicMenu),
                new("Crater", HotkeyActions.Crater),
                new("Mountaintop", HotkeyActions.Mountaintop),
                new("Rotted Woods", HotkeyActions.RottedWoods),
                new("Noklateo", HotkeyActions.Noklateo),
                new("Great Hollow", HotkeyActions.GreatHollow),
                new("Pass Time", HotkeyActions.PassTime),
                new("Legendary Smithing", HotkeyActions.OpenLegendaryEnhanceShop),
                new("Replicate Armament", HotkeyActions.OpenReplicateArmamentMenu),
                new("Sparring Equipment", HotkeyActions.OpenSparringEquipmentMenu),
                new("Sparring Settings", HotkeyActions.OpenSparringSettingsMenu),
            ],

            ["Event"] =
            [
                new("Draw Events", HotkeyActions.DrawEvents),
                new("Get Event State", HotkeyActions.GetEvent),
                new("Set Event State", HotkeyActions.SetEvent),
                new("Unlock All Gestures", HotkeyActions.UnlockGestures),
                new("Disable Events", HotkeyActions.DisableEvents),
                new("Open Event Logger", HotkeyActions.OpenEventLogger),
                new("Warp to Roundtable Hold", HotkeyActions.WarpToRoundtable),
                new("Warp to Spirit Shelter", HotkeyActions.WarpToSpiritShelter),
                new("Apply Selected Weather", HotkeyActions.SetSelectedWeather),
                new("Unlock All Heroes", HotkeyActions.UnlockAllHeroes),
                new("Unlock All Hero Outfits", HotkeyActions.UnlockAllHeroSkins),
                new("Unlock All Expeditions", HotkeyActions.UnlockAllExpeditions),
                new("Unlock All Shifting Earths", HotkeyActions.UnlockAllShiftingEarths),
            ],

            ["Items"] =
            [
                new("Spawn Selected Item", HotkeyActions.SpawnItem),
                new("Spawn Selected Custom Item", HotkeyActions.SpawnSelectedCustomItem),
            ],
            ["Advanced"] =
            [
                new("Apply Player SpEffect", HotkeyActions.ApplySpEffect),
                new("Remove Player SpEffect", HotkeyActions.RemoveSpEffect),
                new("Open Param Editor", HotkeyActions.OpenParamPatcher),
                new("Open Characters List", HotkeyActions.OpenCharactersList),
                new("Inject AI Script", HotkeyActions.InjectAiScript),
                new("Apply CharaInitParam ID", HotkeyActions.SwapCharaInitParamId),
            ],
        };

        Hotkeys = new SearchableGroupedCollection<string, HotkeyBindingViewModel>(
            groupedHotkeys,
            (hotkey, search) => hotkey.DisplayName.ToLower().Contains(search)
        );

        _hotkeyLookup = Hotkeys.AllItems.ToDictionary(h => h.ActionId);

        _hotkeyManager.DisplacedAction = actionId =>
        {
            if (_hotkeyLookup.TryGetValue(actionId, out var binding))
                binding.HotkeyText = "None";
        };

        LoadHotkeyDisplays();
        ClearHotkeysCommand = new DelegateCommand(() =>
        {
            var confirmed = MsgBox.ShowYesNo("Are you sure you want to clear all set hotkeys?", "Clear Hotkeys");
            if (!confirmed) return;
            ClearHotkeys();
        });
        OpenActivateOnLaunchCommand = new DelegateCommand(OpenActivateOnLaunch);
    }

    #region Commands

    public ICommand ClearHotkeysCommand { get; set; }
    public ICommand OpenActivateOnLaunchCommand { get; set; }

    #endregion

    #region Properties

    private bool _areOptionsEnabled = true;

    public bool AreOptionsEnabled
    {
        get => _areOptionsEnabled;
        set => SetProperty(ref _areOptionsEnabled, value);
    }

    private bool _isEnableHotkeysEnabled;

    public bool IsEnableHotkeysEnabled
    {
        get => _isEnableHotkeysEnabled;
        set
        {
            if (SetProperty(ref _isEnableHotkeysEnabled, value))
            {
                SettingsManager.Default.EnableHotkeys = value;
                SettingsManager.Default.Save();
                if (_isEnableHotkeysEnabled) _hotkeyManager.Start();
                else _hotkeyManager.Stop();
            }
        }
    }

    private bool _isAllowMultipleHotkeysEnabled;

    public bool IsAllowMultipleHotkeysEnabled
    {
        get => _isAllowMultipleHotkeysEnabled;
        set
        {
            if (!SetProperty(ref _isAllowMultipleHotkeysEnabled, value)) return;
            SettingsManager.Default.AllowMultipleHotkeys = value;
            SettingsManager.Default.Save();
        }
    }

    private bool _isShowUsedHotkeysEnabled;

    public bool IsShowUsedHotkeysEnabled
    {
        get => _isShowUsedHotkeysEnabled;
        set
        {
            if (!SetProperty(ref _isShowUsedHotkeysEnabled, value)) return;
            if (value)
                Hotkeys.SetAdditionalFilter(h => h.HotkeyText != "None");
            else
                Hotkeys.ClearAdditionalFilter();
        }
    }

    private bool _isHotkeyReminderEnabled;

    public bool IsHotkeyReminderEnabled
    {
        get => _isHotkeyReminderEnabled;
        set
        {
            if (SetProperty(ref _isHotkeyReminderEnabled, value))
            {
                SettingsManager.Default.HotkeyReminder = value;
                SettingsManager.Default.Save();
            }
        }
    }

    private bool _isBlockGameHotkeysEnabled;

    public bool IsBlockGameHotkeysEnabled
    {
        get => _isBlockGameHotkeysEnabled;
        set
        {
            if (SetProperty(ref _isBlockGameHotkeysEnabled, value))
            {
                SettingsManager.Default.BlockHotkeysFromGame = value;
                SettingsManager.Default.Save();
                _hotkeyManager.SetKeyboardHandling(_isBlockGameHotkeysEnabled);
            }
        }
    }

    private bool _isNoLogoEnabled;

    public bool IsNoLogoEnabled
    {
        get => _isNoLogoEnabled;
        set
        {
            if (SetProperty(ref _isNoLogoEnabled, value))
            {
                SettingsManager.Default.NoLogo = value;
                SettingsManager.Default.Save();
                _settingsService.ToggleNoLogo(_isNoLogoEnabled);
            }
        }
    }

    private bool _isAlwaysOnTopEnabled;

    public bool IsAlwaysOnTopEnabled
    {
        get => _isAlwaysOnTopEnabled;
        set
        {
            if (!SetProperty(ref _isAlwaysOnTopEnabled, value)) return;
            SettingsManager.Default.AlwaysOnTop = value;
            SettingsManager.Default.Save();
            var mainWindow = Application.Current.MainWindow;
            if (mainWindow != null) mainWindow.Topmost = _isAlwaysOnTopEnabled;
        }
    }

    private bool _isStutterFixEnabled;

    public bool IsStutterFixEnabled
    {
        get => _isStutterFixEnabled;
        set
        {
            if (!SetProperty(ref _isStutterFixEnabled, value)) return;
            SettingsManager.Default.StutterFix = value;
            SettingsManager.Default.Save();
            if (AreOptionsEnabled) _settingsService.ToggleStutterFix(_isStutterFixEnabled);
        }
    }

    private bool _isDisableAchievementsEnabled;

    public bool IsDisableAchievementsEnabled
    {
        get => _isDisableAchievementsEnabled;
        set
        {
            if (!SetProperty(ref _isDisableAchievementsEnabled, value)) return;
            SettingsManager.Default.DisableAchievements = value;
            SettingsManager.Default.Save();
            if (AreOptionsEnabled) _settingsService.ToggleDisableAchievements(_isDisableAchievementsEnabled);
        }
    }

    private bool _isMuteMusicEnabled;

    public bool IsMuteMusicEnabled
    {
        get => _isMuteMusicEnabled;
        set
        {
            if (!SetProperty(ref _isMuteMusicEnabled, value)) return;
            SettingsManager.Default.MuteMusic = value;
            SettingsManager.Default.Save();
            if (AreOptionsEnabled) _settingsService.ToggleMuteMusic(_isMuteMusicEnabled);
        }
    }

    private bool _isNoQuitMessageEnabled;

    public bool IsNoQuitMessageEnabled
    {
        get => _isNoQuitMessageEnabled;
        set
        {
            if (!SetProperty(ref _isNoQuitMessageEnabled, value)) return;
            {
                SettingsManager.Default.NoQuitMessage = value;
                SettingsManager.Default.Save();
                _settingsService.ToggleQuitMessage(_isNoQuitMessageEnabled);
            }
        }
    }

    #endregion

    #region Public Methods

    public void StartSettingHotkey(string actionId)
    {
        if (_currentSettingHotkeyId != null &&
            _hotkeyLookup.TryGetValue(_currentSettingHotkeyId, out var prev))
        {
            prev.HotkeyText = GetHotkeyDisplayText(_currentSettingHotkeyId);
        }

        _currentSettingHotkeyId = actionId;

        if (_hotkeyLookup.TryGetValue(actionId, out var current))
        {
            current.HotkeyText = "Press keys...";
        }

        _tempHook = new LowLevelKeyboardHook();
        _tempHook.IsExtendedMode = true;
        _tempHook.Down += TempHook_Down;
        _tempHook.Start();
    }

    public void ConfirmHotkey()
    {
        var currentSettingHotkeyId = _currentSettingHotkeyId;
        var currentKeys = _currentKeys;
        if (currentSettingHotkeyId == null || currentKeys == null || currentKeys.IsEmpty)
        {
            CancelSettingHotkey();
            return;
        }

        SetNewHotkey(currentSettingHotkeyId, currentKeys);
        StopSettingHotkey();
    }

    public void CancelSettingHotkey()
    {
        var actionId = _currentSettingHotkeyId;

        if (actionId != null && _hotkeyLookup.TryGetValue(actionId, out var binding))
        {
            binding.HotkeyText = "None";
            _hotkeyManager.SetHotkey(actionId, new Keys());
        }

        StopSettingHotkey();
    }

    #endregion

    #region Private Methods

    private void OnAppStart()
    {
        _isEnableHotkeysEnabled = SettingsManager.Default.EnableHotkeys;
        if (_isEnableHotkeysEnabled) _hotkeyManager.Start();
        else _hotkeyManager.Stop();
        OnPropertyChanged(nameof(IsEnableHotkeysEnabled));

        _isAllowMultipleHotkeysEnabled = SettingsManager.Default.AllowMultipleHotkeys;
        OnPropertyChanged(nameof(IsAllowMultipleHotkeysEnabled));

        IsAlwaysOnTopEnabled = SettingsManager.Default.AlwaysOnTop;
        IsBlockGameHotkeysEnabled = SettingsManager.Default.BlockHotkeysFromGame;

        _isStutterFixEnabled = SettingsManager.Default.StutterFix;
        OnPropertyChanged(nameof(IsStutterFixEnabled));

        _isDisableAchievementsEnabled = SettingsManager.Default.DisableAchievements;
        OnPropertyChanged(nameof(IsDisableAchievementsEnabled));

        _isNoLogoEnabled = SettingsManager.Default.NoLogo;
        OnPropertyChanged(nameof(IsNoLogoEnabled));
        _isMuteMusicEnabled = SettingsManager.Default.MuteMusic;
        OnPropertyChanged(nameof(IsMuteMusicEnabled));
        _isNoQuitMessageEnabled = SettingsManager.Default.NoQuitMessage;
        OnPropertyChanged(nameof(IsNoQuitMessageEnabled));

        _isHotkeyReminderEnabled = SettingsManager.Default.HotkeyReminder;
        OnPropertyChanged(nameof(IsHotkeyReminderEnabled));
    }

    private void OnGameLoaded()
    {
        //     AreOptionsEnabled = true;
        //     if (IsStutterFixEnabled) _settingsService.ToggleStutterFix(true);
        //     if (IsDisableAchievementsEnabled) _settingsService.ToggleDisableAchievements(true);
        //     if (IsMuteMusicEnabled) _settingsService.ToggleMuteMusic(true);
    }

    private void OnGameNotLoaded()
    {
        AreOptionsEnabled = false;
    }

    private void OnGameAttached()
    {
        if (IsNoLogoEnabled) _settingsService.ToggleNoLogo(true);
        if (IsNoQuitMessageEnabled) _settingsService.ToggleQuitMessage(true);
    }

    private void LoadHotkeyDisplays()
    {
        foreach (var hotkey in _hotkeyLookup.Values)
        {
            hotkey.HotkeyText = GetHotkeyDisplayText(hotkey.ActionId);
        }
    }

    private string GetHotkeyDisplayText(string actionId)
    {
        Keys keys = _hotkeyManager.GetHotkey(actionId);
        return keys != null && keys.Values.ToArray().Length > 0 ? string.Join(" + ", keys) : "None";
    }

    private void TempHook_Down(object sender, KeyboardEventArgs e)
    {
        if (_currentSettingHotkeyId == null || e.Keys.IsEmpty)
            return;

        try
        {
            bool containsEnter = e.Keys.Values.Contains(Key.Enter) || e.Keys.Values.Contains(Key.Return);

            if (containsEnter && _currentKeys != null)
            {
                _hotkeyManager.SetHotkey(_currentSettingHotkeyId, _currentKeys);
                StopSettingHotkey();
                e.IsHandled = true;
                return;
            }

            if (e.Keys.Values.Contains(Key.Escape))
            {
                CancelSettingHotkey();
                e.IsHandled = true;
                return;
            }

            if (containsEnter)
            {
                e.IsHandled = true;
                return;
            }

            if (e.Keys.IsEmpty)
                return;

            _currentKeys = e.Keys;

            if (_hotkeyLookup.TryGetValue(_currentSettingHotkeyId, out var binding))
            {
                binding.HotkeyText = e.Keys.ToString();
            }
        }
        catch (Exception ex)
        {
            if (_hotkeyLookup.TryGetValue(_currentSettingHotkeyId, out var binding))
            {
                binding.HotkeyText = "Error: Invalid key combination";
            }
        }

        e.IsHandled = true;
    }

    private void StopSettingHotkey()
    {
        var hook = _tempHook;
        _tempHook = null;
        _currentSettingHotkeyId = null;
        _currentKeys = null;

        if (hook != null)
        {
            hook.Down -= TempHook_Down;
            try
            {
                hook.Dispose();
            }
            catch (COMException)
            {
                // Already stopped - harmless
            }
        }
    }


    private void SetNewHotkey(string currentSettingHotkeyId, Keys currentKeys)
    {
        _hotkeyManager.SetHotkey(currentSettingHotkeyId, currentKeys);

        if (_hotkeyLookup.TryGetValue(currentSettingHotkeyId, out var binding))
        {
            binding.HotkeyText = new Keys(currentKeys.Values.ToArray()).ToString();
        }
    }


    private void ClearHotkeys()
    {
        _hotkeyManager.ClearAll();
        LoadHotkeyDisplays();
    }

    private readonly ActivateOnLaunchViewModel _activateOnLaunchViewModel;
    private ActivateOnLaunchWindow _activateOnLaunchWindow;

    private void OpenActivateOnLaunch()
    {
        if (_activateOnLaunchWindow != null && _activateOnLaunchWindow.IsVisible)
        {
            _activateOnLaunchWindow.Activate();
            return;
        }

        _activateOnLaunchWindow = new ActivateOnLaunchWindow(_activateOnLaunchViewModel)
        {
            DataContext = _activateOnLaunchViewModel,
            Owner = Application.Current.MainWindow
        };

        _activateOnLaunchWindow.Closed += (_, _) => _activateOnLaunchWindow = null;
        _activateOnLaunchWindow.ShowDialog();
    }

    #endregion
}