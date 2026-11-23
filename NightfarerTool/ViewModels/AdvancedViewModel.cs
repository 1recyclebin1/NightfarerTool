using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Windows.Input;
using NightfarerTool.Core;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Utilities;
using NightfarerTool.Views.Windows;
using NightfarerTool.Models;

namespace NightfarerTool.ViewModels;

public class AdvancedViewModel : BaseViewModel
{
    private readonly IItemService _itemService;

    private readonly ParamEditorViewModel _paramEditorViewModel;

    private readonly ISpEffectService _spEffectService;
    private readonly SpEffectViewModel _spEffectViewModel = new();
    private SpEffectsWindow _spEffectsWindow;

    private readonly HotkeyManager _hotkeyManager;
    private readonly IGameTickService _gameTickService;
    private readonly IAiService _aiService;
    private readonly IChrInsService _chrInsService;
    private readonly IAiWindowService _aiWindowService;

    private readonly IUtilityService _utilityService;
    private readonly ChrInsWindowViewModel _chrInsWindowViewModel;
    private ChrInsWindow _chrInsWindow;

    private ParamEditorWindow _paramEditorWindow;

    private CharacterLogViewModel _characterLogViewModel;
    private CharacterLogWindow _characterLogWindow;

    private readonly IPlayerService _playerService;
    private readonly IMultiplayerGuardService _multiplayerGuardService;

    private bool _hasNotifiedInitialOpen;

    public AdvancedViewModel(IItemService itemService, IStateService stateService,
        IParamService paramService, IParamRepository paramRepository, IMultiplayerGuardService multiplayerGuardService,
        ISpEffectService spEffectService,
        IPlayerService playerService, HotkeyManager hotkeyManager, IGameTickService gameTickService,
        IAiService aiService, IUtilityService utilityService,
        IChrInsService chrInsService, IAiWindowService aiWindowService)
    {
        _itemService = itemService;
        _spEffectService = spEffectService;
        _multiplayerGuardService = multiplayerGuardService;
        _playerService = playerService;
        _hotkeyManager = hotkeyManager;
        _gameTickService = gameTickService;

        _aiService = aiService;
        _utilityService = utilityService;
        _chrInsService = chrInsService;
        _aiWindowService = aiWindowService;

        RegisterHotkeys();

        stateService.Subscribe(State.Loaded, OnGameLoaded);
        stateService.Subscribe(State.NotLoaded, OnGameNotLoaded);
        stateService.Subscribe(State.FadedIn, OnFadedIn);
        stateService.Subscribe(State.CheatsChecking, UpdateOptionsAvailability);
        stateService.Subscribe(State.CheatsAllowed, UpdateOptionsAvailability);
        stateService.Subscribe(State.CheatsBlocked, OnCheatsBlocked);

        SwapCharaInitParamIdCommand = new DelegateCommand(() => SafeExecute(SwapCharaInitParamId));
        OpenParamEditorCommand = new DelegateCommand(() => SafeExecute(OpenParamEditor));
        ApplySpEffectCommand = new DelegateCommand(() => SafeExecute(ApplySpEffect));
        RemoveSpEffectCommand = new DelegateCommand(() => SafeExecute(RemoveSpEffect));
        AboutSpEffectsCommand = new DelegateCommand(ShowAboutSpEffects);
        OpenAiWindowCommand = new DelegateCommand(() => SafeExecute(OpenAiWindow));
        InjectScriptCommand = new DelegateCommand(() => SafeExecute(InjectScript));
        OpenCharacterLogWindowCommand = new DelegateCommand(() => SafeExecute(OpenCharacterLogWindow));

        _paramEditorViewModel = new ParamEditorViewModel(paramRepository, paramService);
        _chrInsWindowViewModel =
            new ChrInsWindowViewModel(stateService, gameTickService, playerService, chrInsService, aiWindowService);
    }


    #region Commands

    public ICommand SwapCharaInitParamIdCommand { get; set; }
    public ICommand OpenParamEditorCommand { get; set; }
    public ICommand ApplySpEffectCommand { get; set; }
    public ICommand RemoveSpEffectCommand { get; set; }
    public ICommand AboutSpEffectsCommand { get; set; }
    public ICommand OpenAiWindowCommand { get; set; }
    public ICommand OpenCharacterLogWindowCommand { get; set; }
    public ICommand InjectScriptCommand { get; set; }

    #endregion

    #region Properties

    private int _selectedChrType;

    public int SelectedChrType
    {
        get => _selectedChrType;
        set
        {
            if (SetProperty(ref _selectedChrType, value) && AreOptionsEnabled)
            {
                _chrInsService.SetChrType(_playerService.GetPlayerIns(), value);
            }
        }
    }

    private int _selectedCharacterType;

    public int SelectedCharacterType
    {
        get => _selectedCharacterType;
        set
        {
            if (SetProperty(ref _selectedCharacterType, value) && AreOptionsEnabled)
            {
                _chrInsService.SetCharacterType(_playerService.GetPlayerIns(), value);
            }
        }
    }

    private int _selectedTeamType;

    public int SelectedTeamType
    {
        get => _selectedTeamType;
        set
        {
            if (SetProperty(ref _selectedTeamType, value) && AreOptionsEnabled)
            {
                _chrInsService.SetTeamType(_playerService.GetPlayerIns(), value);
            }
        }
    }


    private string _CharaInitId;

    public string CharaInitId
    {
        get => _CharaInitId;
        set => SetProperty(ref _CharaInitId, value);
    }

    private bool _areOptionsEnabled;

    public bool AreOptionsEnabled
    {
        get => _areOptionsEnabled;
        set => SetProperty(ref _areOptionsEnabled, value);
    }

    private string _applySpEffectId;

    public string ApplySpEffectId
    {
        get => _applySpEffectId;
        set => SetProperty(ref _applySpEffectId, value);
    }

    private string _removeSpEffectId;

    public string RemoveSpEffectId
    {
        get => _removeSpEffectId;
        set => SetProperty(ref _removeSpEffectId, value);
    }

    private bool _isSpEffectWindowOpen;

    public bool IsSpEffectWindowOpen
    {
        get => _isSpEffectWindowOpen;
        set
        {
            if (SetProperty(ref _isSpEffectWindowOpen, value))
            {
                if (_isSpEffectWindowOpen)
                {
                    OpenSpEffectsWindow();
                    _gameTickService.Subscribe(SpEffectsTick);
                }
                else
                {
                    _gameTickService.Unsubscribe(SpEffectsTick);
                }
            }
        }
    }

    #endregion

    #region Private Methods

    private bool _isGameLoaded;

    private bool _isFadedIn;

    protected override bool AreToggleWritesReady => _isGameLoaded && _isFadedIn;

    public bool IsTabEnabled => _multiplayerGuardService.CanEnableCheats;

    private void UpdateOptionsAvailability()
    {
        AreOptionsEnabled = AreToggleWritesReady && _multiplayerGuardService.CanEnableCheats;
        OnPropertyChanged(nameof(IsTabEnabled));
        if (AreOptionsEnabled && _characterLogWindow != null)
            _gameTickService.Subscribe(CharacterLogTick);
        else
            _gameTickService.Unsubscribe(CharacterLogTick);
    }

    private void OnGameLoaded()
    {
        _isGameLoaded = true;
        _isFadedIn = false;
        UpdateOptionsAvailability();
        if (IsSpEffectWindowOpen) _gameTickService.Subscribe(SpEffectsTick);
    }

    private void RegisterHotkeys()
    {
        _hotkeyManager.RegisterAction(HotkeyActions.SwapCharaInitParamId,
            () => SafeExecute(SwapCharaInitParamId));
        _hotkeyManager.RegisterAction(HotkeyActions.ApplySpEffect, () => SafeExecute(ApplySpEffect));
        _hotkeyManager.RegisterAction(HotkeyActions.RemoveSpEffect, () => SafeExecute(RemoveSpEffect));
        _hotkeyManager.RegisterAction(HotkeyActions.OpenParamPatcher, () => SafeExecute(OpenParamEditor));
        _hotkeyManager.RegisterAction(HotkeyActions.OpenCharactersList, () => SafeExecute(OpenAiWindow));
        _hotkeyManager.RegisterAction(HotkeyActions.InjectAiScript, () => SafeExecute(InjectScript));
    }

    private void SafeExecute(Action action)
    {
        if (!AreToggleWritesReady)
            return;
        if (!_multiplayerGuardService.TryToEnableCheats())
            return;
        action();
    }


    private void CharacterLogTick()
    {
        if (!AreOptionsEnabled || _characterLogWindow == null)
            return;
        _characterLogViewModel.RefreshCharacters();
    }

    private void OnFadedIn()
    {
        _isGameLoaded = true;
        _isFadedIn = true;
        _multiplayerGuardService.RefreshSession();
        UpdateOptionsAvailability();
        if (!IsTabEnabled)
            if (!_multiplayerGuardService.IsCheckingFriendship)
                OnCheatsBlocked();
    }

    private void OnCheatsBlocked()
    {
        UpdateOptionsAvailability();
        _characterLogWindow?.Close();
        IsSpEffectWindowOpen = false;
        _gameTickService.Unsubscribe(SpEffectsTick);
        CloseAdvancedWindows();
    }

    private void CloseAdvancedWindows()
    {
        _chrInsWindow?.Close();
        _paramEditorWindow?.Close();
        _aiWindowService.CloseAllAiWindows();
    }

    private void OnGameNotLoaded()
    {
        _gameTickService.Unsubscribe(CharacterLogTick);
        _characterLogViewModel?.ResetTracking();
        _isGameLoaded = false;
        _isFadedIn = false;
        UpdateOptionsAvailability();
        if (IsSpEffectWindowOpen) _gameTickService.Unsubscribe(SpEffectsTick);
    }

    private void SwapCharaInitParamId()
    {
        if (!AreOptionsEnabled) return;
        if (!uint.TryParse(CharaInitId?.Trim(), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out uint charaInitId))
        {
            MsgBox.Show("Invalid CharaInitParam ID");
            return;
        }


        _playerService.ChangeCharaInit(charaInitId);
    }

    private void OpenParamEditor()
    {
        if (_paramEditorWindow != null && _paramEditorWindow.IsVisible)
        {
            _paramEditorWindow.Activate();
            return;
        }

        _paramEditorWindow = new ParamEditorWindow
        {
            Title = "Param Editor",
            DataContext = _paramEditorViewModel
        };

        _paramEditorWindow.Closed += (_, _) => _paramEditorWindow = null;
        _paramEditorWindow.Show();
        if (!_hasNotifiedInitialOpen)
        {
            _paramEditorViewModel.NotifyInitialWindowOpened();
            _hasNotifiedInitialOpen = true;
        }
    }

    private void OpenSpEffectsWindow()
    {
        if (_spEffectsWindow != null && _spEffectsWindow.IsVisible)
        {
            _spEffectsWindow.Activate();
            return;
        }


        _spEffectsWindow = new SpEffectsWindow
        {
            DataContext = _spEffectViewModel,
            Title = "Player Active Special Effects"
        };
        _spEffectsWindow.Closed += (s, e) =>
        {
            _spEffectsWindow = null;
            IsSpEffectWindowOpen = false;
        };
        _spEffectsWindow.Show();
    }


    private void ShowAboutSpEffects()
    {
        MsgBox.Show(
            "To put it simply Special Effects are effects that get applied to every entity in the game in order to achieve a specific goal in mind, that goal can quite literally be anything the devs have in mind. For example you can lock the player in a certain area, activate the effect of a talisman after the player equips it, apply a buff to the player. You can can also force a boss to follow up a specific move after an attack or trigger an entire phase through it. spEffects also control the hp and damage scaling of enemies and many more things that it's hard to explain in a small info box. If you want to learn about this I would recommend you check out Smithbox by Vawser and slowly get a grasp on how things work as most things are annotated thanks to the community effort so it will be a little easier to navigate.",
            "About Special Effects");
    }

    private void SpEffectsTick()
    {
        var spEffects = _spEffectService.GetActiveSpEffectList(_playerService.GetPlayerIns());
        _spEffectViewModel.RefreshEffects(spEffects);
    }

    private void RemoveSpEffect()
    {
        if (!uint.TryParse(RemoveSpEffectId, NumberStyles.Integer, CultureInfo.InvariantCulture,
                out uint spEffectId)) return;
        var playerIns = _playerService.GetPlayerIns();
        _spEffectService.RemoveSpEffect(playerIns, spEffectId);
    }

    private void ApplySpEffect()
    {
        if (!uint.TryParse(ApplySpEffectId, NumberStyles.Integer, CultureInfo.InvariantCulture,
                out uint spEffectId)) return;
        var playerIns = _playerService.GetPlayerIns();
        _spEffectService.ApplySpEffect(playerIns, spEffectId);
    }

    private void OpenAiWindow()
    {
        if (_chrInsWindow != null && _chrInsWindow.IsVisible)
        {
            _chrInsWindow.Activate();
            return;
        }

        _chrInsWindow = new ChrInsWindow
        {
            DataContext = _chrInsWindowViewModel,
            Title = "AI"
        };
        _chrInsWindow.Closed += (s, e) =>
        {
            _chrInsWindow = null;
            _chrInsWindowViewModel.NotifyWindowClosed();
        };

        _utilityService.PatchDebugFont();

        _chrInsWindow.Show();
        _chrInsWindowViewModel.NotifyWindowOpen();

        _chrInsWindow.Activate();
        _chrInsWindow.Focus();
    }

    private void InjectScript()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Lua files (*.lua)|*.lua",
            Title = "Inject AI Script"
        };

        if (dialog.ShowDialog() != true) return;

        if (!HasRegisterTableGoal(File.ReadLines(dialog.FileName).Take(5)))
        {
            MsgBox.Show("Did not find \"RegisterTableGoal\", please include that in the loaded file", "Invalid file");
            return;
        }

        var content = File.ReadAllText(dialog.FileName).Replace("\r\n", "\n");
        var scriptWithNullTermination = Encoding.UTF8.GetBytes(content + '\0');


        _aiService.InjectAiScript(scriptWithNullTermination);
    }


    private void OpenCharacterLogWindow()
    {
        if (_characterLogWindow != null)
        {
            _characterLogWindow.Activate();
            return;
        }

        _characterLogViewModel ??= new CharacterLogViewModel(_chrInsService);
        _characterLogWindow = new CharacterLogWindow
        {
            DataContext = _characterLogViewModel
        };
        _characterLogWindow.Closed += (_, _) =>
        {
            _characterLogWindow = null;
            _gameTickService.Unsubscribe(CharacterLogTick);
            _characterLogViewModel.ResetTracking();
        };
        _characterLogWindow.Show();
        if (AreOptionsEnabled)
            _gameTickService.Subscribe(CharacterLogTick);
    }


    private bool HasRegisterTableGoal(IEnumerable<string> firstLines) =>
        firstLines.Any(line => line.Contains("RegisterTableGoal"));

    #endregion
}