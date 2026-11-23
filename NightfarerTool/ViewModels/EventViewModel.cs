using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media;
using NightfarerTool.Core;
using NightfarerTool.Enums;
using NightfarerTool.GameIds;
using NightfarerTool.Interfaces;
using NightfarerTool.Models;
using NightfarerTool.Utilities;
using NightfarerTool.Views.Windows;

namespace NightfarerTool.ViewModels
{
    public class EventViewModel : BaseViewModel
    {
        private readonly IEventService _eventService;
        private readonly IItemService _itemService;
        private readonly IDlcService _dlcService;
        private readonly IEzStateService _ezStateService;
        private readonly IMultiplayerGuardService _multiplayerGuardService;
        private readonly IEmevdService _emevdService;
        private readonly HotkeyManager _hotkeyManager;
        private readonly IUtilityService _utilityService;
        private readonly IEventLogReader _eventLogReader;

        private readonly List<int> _gestureIds;

        private readonly List<long> _baseHeroes;
        private readonly List<long> _dlcHeroes;

        private readonly List<long> _baseHeroSkins;
        private readonly List<long> _dlcHeroSkins;

        private readonly List<long> _baseExpeditions;
        private readonly List<long> _dlcExpeditions;

        private readonly List<long> _baseShiftingEarths;

        private readonly EventLogViewModel _eventLogViewModel = new();
        private EventLogWindow _eventLogWindow;

        private static readonly Brush OnColor = (Brush)new BrushConverter().ConvertFrom("#3DBE5A");
        private static readonly Brush OffColor = (Brush)new BrushConverter().ConvertFrom("#E8453C");

        public EventViewModel(IEventService eventService, IStateService stateService, IItemService itemService,
            IDlcService dlcService, IEzStateService ezStateService, IMultiplayerGuardService multiplayerGuardService,
            IEmevdService emevdService,
            HotkeyManager hotkeyManager, IUtilityService utilityService, IEventLogReader eventLogReader)
        {
            _eventService = eventService;
            _itemService = itemService;
            _dlcService = dlcService;
            _ezStateService = ezStateService;
            _multiplayerGuardService = multiplayerGuardService;
            _emevdService = emevdService;
            _hotkeyManager = hotkeyManager;
            _utilityService = utilityService;
            _eventLogReader = eventLogReader;

            stateService.Subscribe(State.Loaded, OnGameLoaded);
            stateService.Subscribe(State.NotLoaded, OnGameNotLoaded);
            stateService.Subscribe(State.FirstLoaded, OnGameFirstLoaded);
            stateService.Subscribe(State.FadedIn, OnFadedIn);
            stateService.Subscribe(State.CheatsChecking, UpdateOptionsAvailability);
            stateService.Subscribe(State.CheatsAllowed, OnCheatsAllowed);
            stateService.Subscribe(State.CheatsBlocked, OnCheatsBlocked);

            SetEventCommand = new DelegateCommand(() => SafeExecute(SetEvent));
            GetEventCommand = new DelegateCommand(() => SafeExecute(GetEvent));
            UnlockAllHeroesCommand = new DelegateCommand(() => SafeExecute(UnlockAllHeroes));
            UnlockAllHeroSkinsCommand = new DelegateCommand(() => SafeExecute(UnlockAllHeroSkins));
            UnlockAllExpeditionsCommand = new DelegateCommand(() => SafeExecute(UnlockAllExpeditions));
            UnlockAllShiftingEarthsCommand = new DelegateCommand(() => SafeExecute(UnlockAllShiftingEarths));
            UnlockGesturesCommand = new DelegateCommand(() => SafeExecute(UnlockGestures));

            SetWeatherCommand = new DelegateCommand(() => SafeExecute(SetWeather));
            WarpToRoundtableCommand = new DelegateCommand(() => SafeExecute(WarpToRoundtable));
            WarpToSpiritShelterCommand = new DelegateCommand(() => SafeExecute(WarpToSpiritShelter));

            _gestureIds =
                DataLoader.GetSimpleList("Gestures", s => int.Parse(s, CultureInfo.InvariantCulture));

            _baseHeroes =
                DataLoader.GetSimpleList("BaseHeroes", s => long.Parse(s, CultureInfo.InvariantCulture));
            _dlcHeroes =
                DataLoader.GetSimpleList("DlcHeroes", s => long.Parse(s, CultureInfo.InvariantCulture));

            _baseHeroSkins =
                DataLoader.GetSimpleList("BaseHeroSkins", s => long.Parse(s, CultureInfo.InvariantCulture));
            _dlcHeroSkins =
                DataLoader.GetSimpleList("DlcHeroSkins", s => long.Parse(s, CultureInfo.InvariantCulture));

            _baseExpeditions =
                DataLoader.GetSimpleList("BaseExpeditions", s => long.Parse(s, CultureInfo.InvariantCulture));
            _dlcExpeditions =
                DataLoader.GetSimpleList("DlcExpeditions", s => long.Parse(s, CultureInfo.InvariantCulture));

            _baseShiftingEarths =
                DataLoader.GetSimpleList("BaseShiftingEarths", s => long.Parse(s, CultureInfo.InvariantCulture));

            SelectedWeatherType = WeatherTypes.FirstOrDefault();

            RegisterHotkeys();

            _eventLogReader.EntriesReceived += OnLogEntriesReceived;
        }

        #region Commands

        public ICommand SetEventCommand { get; set; }
        public ICommand GetEventCommand { get; set; }
        public ICommand UnlockGesturesCommand { get; set; }
        public ICommand UnlockAllHeroesCommand { get; set; }
        public ICommand UnlockAllHeroSkinsCommand { get; set; }
        public ICommand UnlockAllExpeditionsCommand { get; set; }
        public ICommand UnlockAllShiftingEarthsCommand { get; set; }
        public ICommand SetWeatherCommand { get; set; }
        public ICommand WarpToRoundtableCommand { get; set; }
        public ICommand WarpToSpiritShelterCommand { get; set; }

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

        // Surely works

        private bool _preOrderGesture;

        public bool PreOrderGesture
        {
            get => _preOrderGesture;
            set => SetProperty(ref _preOrderGesture, value);
        }

        private void UnlockAllHeroes()
        {
            _eventService.SetEvents(_baseHeroes, true);
            if (IsDlcAvailable) _eventService.SetEvents(_dlcHeroes, true);
        }

        private const int GoodsItemType = 3;

        private readonly List<Item> _outfits = DataLoader.GetItems("Outfits", "Outfits");
        private CancellationTokenSource? _unlockSkinsCancellation;

        private async void UnlockAllHeroSkins()
        {
            if (_unlockSkinsCancellation != null)
                return;

            _eventService.SetEvents(_baseHeroSkins, true);
            if (IsDlcAvailable) _eventService.SetEvents(_dlcHeroSkins, true);

            var requests = new List<ItemSpawnRequest>();

            foreach (var outfit in _outfits)
            {
                if (outfit.IsDlc && !IsDlcAvailable)
                    continue;

                var result = _ezStateService.EnvQuery(
                    EzState.EnvQueries.DoesPlayerHaveItem, GoodsItemType, outfit.Id);

                if (result.IsInt && result.IntValue == 0)
                    requests.Add(new ItemSpawnRequest { Item = outfit, Quantity = 1 });
            }

            if (requests.Count == 0)
                return;

            using var cancellation = new CancellationTokenSource();
            _unlockSkinsCancellation = cancellation;

            var batch = _itemService.SpawnItemsAsync(requests, cancellation.Token);
            await Task.WhenAny(batch);

            _unlockSkinsCancellation = null;
        }

        private void UnlockAllExpeditions()
        {
            _eventService.SetEvents(_baseExpeditions, true);
            if (IsDlcAvailable) _eventService.SetEvents(_dlcExpeditions, true);
        }

        private void UnlockAllShiftingEarths()
        {
            _eventService.SetEvents(_baseShiftingEarths, true);
            if (IsDlcAvailable) _eventService.SetEvent(6074, true); // Great Hollow
        }

        private string _setFlagId;

        public string SetFlagId
        {
            get => _setFlagId;
            set => SetProperty(ref _setFlagId, value);
        }

        private int _flagStateIndex;

        public int FlagStateIndex
        {
            get => _flagStateIndex;
            set => SetProperty(ref _flagStateIndex, value);
        }

        private string _getFlagId;

        public string GetFlagId
        {
            get => _getFlagId;
            set => SetProperty(ref _getFlagId, value);
        }

        private string _eventStatusText;

        public string EventStatusText
        {
            get => _eventStatusText;
            set => SetProperty(ref _eventStatusText, value);
        }

        private Brush _eventStatusColor;

        public Brush EventStatusColor
        {
            get => _eventStatusColor;
            set => SetProperty(ref _eventStatusColor, value);
        }

        private bool _isDrawEventsEnabled;

        public bool IsDrawEventsEnabled
        {
            get => _isDrawEventsEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isDrawEventsEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                if (_isDrawEventsEnabled)
                {
                    _utilityService.PatchDebugFont();
                    _eventService.PatchEventEnable();
                }

                _eventService.ToggleDrawEvents(_isDrawEventsEnabled);
            }
        }

        private bool _isDisableEventsEnabled;

        public bool IsDisableEventsEnabled
        {
            get => _isDisableEventsEnabled;
            set
            {
                if (!TrySetGuardedProperty(ref _isDisableEventsEnabled, value, _multiplayerGuardService))
                    return;
                if (!AreToggleWritesReady)
                    return;
                _eventService.ToggleDisableEvents(_isDisableEventsEnabled);
            }
        }

        private bool _isEventLoggerEnabled;

        public bool IsEventLoggerEnabled
        {
            get => _isEventLoggerEnabled;
            set
            {
                if (!SetProperty(ref _isEventLoggerEnabled, value)) return;

                _eventService.ToggleEventLogger(value);

                if (value)
                {
                    OpenEventLogWindow();
                    _eventLogViewModel.Reset();
                    _eventLogReader.Start();
                }
                else
                {
                    _eventLogReader.Stop();
                    _eventLogWindow?.Close();
                }
            }
        }

        public IReadOnlyList<Weather> WeatherTypes { get; } = DataLoader.GetWeatherTypes().ToList();

        private Weather _selectedWeatherType;

        public Weather SelectedWeatherType
        {
            get => _selectedWeatherType;
            set => SetProperty(ref _selectedWeatherType, value);
        }

        #endregion

        #region Private Methods

        private void OnGameLoaded()
        {
            _isGameLoaded = true;
            _isFadedIn = false;
            PreOrderGesture = _dlcService.IsPreOrderGestureAvailable;
            IsDlcAvailable = _dlcService.IsDlcAvailable;
            UpdateOptionsAvailability();
        }

        private void OnGameNotLoaded()
        {
            _unlockSkinsCancellation?.Cancel();
            _isGameLoaded = false;
            _isFadedIn = false;
            _waitingForFriendCheck = false;
            UpdateOptionsAvailability();
        }

        private void OnGameFirstLoaded()
        {
            if (IsDrawEventsEnabled)
            {
                _utilityService.PatchDebugFont();
                _eventService.PatchEventEnable();
                _eventService.ToggleDrawEvents(true);
            }

            if (IsDisableEventsEnabled) _eventService.ToggleDisableEvents(true);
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
            if (IsDrawEventsEnabled)
                _eventService.ToggleDrawEvents(true);
            if (IsDisableEventsEnabled)
                _eventService.ToggleDisableEvents(true);
        }

        private void OnCheatsBlocked()
        {
            UpdateOptionsAvailability();
            _unlockSkinsCancellation?.Cancel();
            if (AreToggleWritesReady)
            {
                IsDrawEventsEnabled = false;
                IsDisableEventsEnabled = false;
            }

            _gestureSelectionWindow?.Close();
        }

        private GestureSelectionWindow _gestureSelectionWindow;

        private bool _isGameLoaded;

        private bool _isFadedIn;

        protected override bool AreToggleWritesReady => _isGameLoaded && _isFadedIn;

        public bool IsTabEnabled => _multiplayerGuardService.CanEnableCheats;

        private void UpdateOptionsAvailability()
        {
            AreOptionsEnabled = AreToggleWritesReady && _multiplayerGuardService.CanEnableCheats;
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
            _hotkeyManager.RegisterAction(HotkeyActions.WarpToRoundtable, () => SafeExecute(WarpToRoundtable));
            _hotkeyManager.RegisterAction(HotkeyActions.WarpToSpiritShelter, () => SafeExecute(WarpToSpiritShelter));
            _hotkeyManager.RegisterAction(HotkeyActions.SetSelectedWeather, () => SafeExecute(SetWeather));
            _hotkeyManager.RegisterAction(HotkeyActions.UnlockAllHeroes, () => SafeExecute(UnlockAllHeroes));
            _hotkeyManager.RegisterAction(HotkeyActions.UnlockAllHeroSkins, () => SafeExecute(UnlockAllHeroSkins));
            _hotkeyManager.RegisterAction(HotkeyActions.UnlockAllExpeditions, () => SafeExecute(UnlockAllExpeditions));
            _hotkeyManager.RegisterAction(HotkeyActions.UnlockAllShiftingEarths,
                () => SafeExecute(UnlockAllShiftingEarths));
            _hotkeyManager.RegisterAction(HotkeyActions.DrawEvents,
                () => SafeExecute(() => IsDrawEventsEnabled = !IsDrawEventsEnabled));
            _hotkeyManager.RegisterAction(HotkeyActions.GetEvent, () => SafeExecute(GetEvent));
            _hotkeyManager.RegisterAction(HotkeyActions.SetEvent, () => SafeExecute(SetEvent));
            _hotkeyManager.RegisterAction(HotkeyActions.DisableEvents,
                () => SafeExecute(() => IsDisableEventsEnabled = !IsDisableEventsEnabled));
            _hotkeyManager.RegisterAction(HotkeyActions.OpenEventLogger,
                () => IsEventLoggerEnabled = !IsEventLoggerEnabled);
            _hotkeyManager.RegisterAction(HotkeyActions.UnlockGestures, () => SafeExecute(UnlockAllGesturesInternal));
        }

        private void SafeExecute(Action action)
        {
            if (!AreToggleWritesReady)
                return;
            if (!_multiplayerGuardService.TryToEnableCheats())
                return;
            action();
        }


        private void UnlockGestures()
        {
            var vm = new GestureSelectionViewModel(_ezStateService, _gestureIds, IsDlcAvailable, PreOrderGesture);
            _gestureSelectionWindow?.Close();
            _gestureSelectionWindow = new GestureSelectionWindow
            {
                DataContext = vm
            };
            _gestureSelectionWindow.Closed += (_, _) => _gestureSelectionWindow = null;
            _gestureSelectionWindow.Show();
        }

        private void UnlockAllGesturesInternal()
        {
            var vm = new GestureSelectionViewModel(_ezStateService, _gestureIds, IsDlcAvailable, PreOrderGesture);
            vm.UnlockAllCommand.Execute(null);
        }

        // NumberStyles.Integer already allows leading/trailing spaces, and TryParse(null) is just false
        private void SetEvent()
        {
            if (!long.TryParse(SetFlagId, NumberStyles.Integer, CultureInfo.InvariantCulture,
                    out long flagIdValue) || flagIdValue <= 0)
                return;

            _eventService.SetEvent(flagIdValue, FlagStateIndex == 0);
        }

        private void GetEvent()
        {
            if (!long.TryParse(GetFlagId, NumberStyles.Integer, CultureInfo.InvariantCulture,
                    out long flagIdValue) || flagIdValue <= 0)
                return;

            var isOn = _eventService.GetEvent(flagIdValue);
            (EventStatusText, EventStatusColor) = isOn ? ("True", OnColor) : ("False", OffColor);
        }

        private void SetWeather() =>
            _emevdService.ExecuteEmevdCommand(Emevd.EmevdCommands.SetWeather(SelectedWeatherType.Type));

        private void OpenEventLogWindow()
        {
            _eventLogWindow = new EventLogWindow()
            {
                DataContext = _eventLogViewModel,
                Title = "Event Log"
            };
            _eventLogWindow.Closed += (s, e) =>
            {
                _eventLogWindow = null;
                if (_isEventLoggerEnabled)
                {
                    _isEventLoggerEnabled = false;
                    OnPropertyChanged(nameof(IsEventLoggerEnabled));
                    _eventLogReader.Stop();
                    _eventService.ToggleEventLogger(false);
                }
            };
            _eventLogWindow.Show();
        }

        private void OnLogEntriesReceived(List<EventLogEntry> events) =>
            _eventLogViewModel.RefreshEventLogs(events);

        private void WarpToRoundtable() =>
            _emevdService.ExecuteEmevdCommand(Emevd.EmevdCommands.WarpPlayerWithPlayerNo(10, 0, 0, 0, 10004000));

        private void WarpToSpiritShelter() =>
            _emevdService.ExecuteEmevdCommand(Emevd.EmevdCommands.WarpPlayerWithPlayerNo(12, 0, 0, 0, 12002800));
        //  _emevdService.ExecuteEmevdCommand(Emevd.EmevdCommands.WarpPlayerToScenarioBattle(16, 11,0,0,0,0));

        #endregion
    }
}