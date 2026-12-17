using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Services;
using NightfarerTool.Utilities;
using NightfarerTool.ViewModels;
using NightfarerTool.Views.Tabs;
using static NightfarerTool.Memory.Offsets;
using UtilityTab = NightfarerTool.Views.Tabs.UtilityTab;

namespace NightfarerTool
{
    using UtilityTab = Views.Tabs.UtilityTab;

    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow
    {
        private readonly IMemoryService _memoryService;
        private readonly IStateService _stateService;
        private readonly IDlcService _dlcService;
        private readonly IMultiplayerGuardService _multiplayerGuardService;

        private readonly DispatcherTimer _gameLoadedTimer;

        public MainWindow()
        {
            _memoryService = new MemoryService();
            _memoryService.StartAutoAttach();
            InitializeComponent();

            var savedLeft = SettingsManager.Default.WindowLeft;
            var savedTop = SettingsManager.Default.WindowTop;
            if ((savedLeft != 0 || savedTop != 0) && IsOnVisibleScreen(savedLeft, savedTop))
            {
                Left = savedLeft;
                Top = savedTop;
            }
            else WindowStartupLocation = WindowStartupLocation.CenterScreen;

            _stateService = new StateService(_memoryService);

            var hookManager = new HookManager(_memoryService, _stateService);
            var hotkeyManager = new HotkeyManager(_memoryService);

            IActionRequestService actionRequestService = new ActionRequestService(_memoryService, hookManager);
            IParamService paramService = new ParamService(_memoryService);
            IChrInsService chrInsService = new ChrInsService(_memoryService);
            IPlayerService playerService =
                new PlayerService(_memoryService, hookManager, chrInsService, actionRequestService);
            IMultiplayerGuardService multiplayerGuardService =
                new MultiplayerGuardService(_memoryService, hookManager, _stateService);
            _multiplayerGuardService = multiplayerGuardService;
            _stateService.Subscribe(State.Detached, () => multiplayerGuardService.ResetSession());
            _stateService.Subscribe(State.Attached, () =>
            {
                bool installed = multiplayerGuardService.InstallMatchmakingHooks();
                System.Diagnostics.Debug.WriteLine(
                    $"[Guard] Install={installed} Cave={CodeCaveOffsets.Base:X}");
            });
            Closed += (_, _) =>
            {
                multiplayerGuardService.UninstallMatchmakingHooks();
                playerService.UninstallPlayerUpdateHooks();
            };
            IUtilityService utilityService =
                new UtilityService(_memoryService, hookManager, playerService, actionRequestService);
            IEventService eventService = new EventService(_memoryService, hookManager);
            IAttackInfoService attackInfoService = new AttackInfoService(_memoryService, hookManager);
            ITargetService targetService =
                new TargetService(_memoryService, hookManager, playerService, chrInsService);
            IEnemyService enemyService = new EnemyService(_memoryService, hookManager);
            ISettingsService settingsService = new SettingsService(_memoryService);
            IEzStateService ezStateService = new EzStateService(_memoryService);
            IItemService itemService = new ItemService(_memoryService, hookManager);
            ISpEffectService spEffectService = new SpEffectService(_memoryService);
            IEmevdService emevdService = new EmevdService(_memoryService);
            IEventLogReader eventLogReader = new EventLogReader(_memoryService);
            IParamRepository paramRepository = new ParamRepository();
            IGameTickService gameTickService = new GameTickService(_stateService);
            IAiService aiService = new AiService(_memoryService);
            IAiWindowService aiWindowService = new AiWindowService(aiService, gameTickService, spEffectService);
            IDamageService damageService = new DamageService(_memoryService, hookManager);

            _dlcService = new DlcService(_memoryService);

            PlayerViewModel playerViewModel = new PlayerViewModel(
                playerService, _stateService, hotkeyManager, gameTickService, multiplayerGuardService, damageService,
                chrInsService
            );


            EnemyViewModel enemyViewModel = new EnemyViewModel(
                enemyService, _stateService, hotkeyManager, emevdService,
                spEffectService, paramService, multiplayerGuardService, chrInsService, _dlcService
            );

            TargetViewModel targetViewModel = new TargetViewModel(
                targetService, _stateService, multiplayerGuardService, enemyService,
                attackInfoService, hotkeyManager, spEffectService,
                emevdService, gameTickService, aiWindowService
            );

            EventViewModel eventViewModel = new EventViewModel(
                eventService, _stateService, itemService, _dlcService,
                ezStateService, multiplayerGuardService, emevdService, hotkeyManager,
                utilityService, eventLogReader, playerService, gameTickService, spEffectService
            );

            UtilityViewModel utilityViewModel = new UtilityViewModel(
                utilityService, _stateService, ezStateService,
                playerService, hotkeyManager, playerViewModel,
                _dlcService, multiplayerGuardService, eventService
            );

            ItemViewModel itemViewModel = new ItemViewModel(
                itemService, _dlcService, _stateService, multiplayerGuardService, playerService, gameTickService, hotkeyManager
            );

            AdvancedViewModel advancedViewModel = new AdvancedViewModel(
                itemService, _stateService,
                paramService, paramRepository, multiplayerGuardService, spEffectService, playerService,
                hotkeyManager, gameTickService, aiService,
                utilityService, chrInsService, aiWindowService
            );

            var activateOnLaunchManager = new ActivateOnLaunchManager();

            ActivateOnLaunchViewModel activateOnLaunchViewModel = new ActivateOnLaunchViewModel(
                playerViewModel, enemyViewModel, utilityViewModel, activateOnLaunchManager, _stateService, multiplayerGuardService
            );

            var optionPersistenceManager = new OptionPersistenceManager(
                playerViewModel, enemyViewModel, utilityViewModel, eventViewModel, itemViewModel, _stateService
            );

            SettingsViewModel settingsViewModel = new SettingsViewModel(
                settingsService, hotkeyManager, _stateService, activateOnLaunchViewModel, optionPersistenceManager
            );

            var playerTab = new PlayerTab(playerViewModel);
            var enemyTab = new EnemyTab(enemyViewModel);
            var targetTab = new TargetTab(targetViewModel);
            var utilityTab = new UtilityTab(utilityViewModel);
            var itemTab = new ItemTab(itemViewModel);
            var eventTab = new EventTab(eventViewModel);
            var advancedTab = new AdvancedTab(advancedViewModel);
            var settingsTab = new SettingsTab(settingsViewModel);


            MainTabControl.Items.Add(new TabItem { Header = "Player", Content = playerTab });
            MainTabControl.Items.Add(new TabItem { Header = "Enemies", Content = enemyTab });
            MainTabControl.Items.Add(new TabItem { Header = "Target", Content = targetTab });
            MainTabControl.Items.Add(new TabItem { Header = "Utility", Content = utilityTab });
            MainTabControl.Items.Add(new TabItem { Header = "Event", Content = eventTab });
            MainTabControl.Items.Add(new TabItem { Header = "Items", Content = itemTab });
            MainTabControl.Items.Add(new TabItem { Header = "Advanced", Content = advancedTab });
            MainTabControl.Items.Add(new TabItem { Header = "Settings", Content = settingsTab });

            MainTabControl.SelectionChanged += MainTabControl_SelectionChanged;

            _stateService.Publish(State.AppStart);

            Closing += MainWindow_Closing;

            _gameLoadedTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(25)
            };
            _gameLoadedTimer.Tick += Timer_Tick;
            _gameLoadedTimer.Start();

            VersionChecker.UpdateVersionText(AppVersion);

            if (SettingsManager.Default.EnableUpdateChecks)
            {
                VersionChecker.CheckForUpdates(this);
            }
        }

        private bool _loaded;
        private bool _hasAllocatedMemory;
        private bool _appliedOneTimeFeatures;
        private bool _hasPublishedLoaded;
        private bool _hasPublishedFadedIn;
        private bool _hasCheckedPatch;
        private DateTime? _attachedTime;

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (_memoryService.IsAttached)
            {
                IsAttachedText.Text = "Attached to game";
                IsAttachedText.Foreground = (SolidColorBrush)Application.Current.Resources["AttachedBrush"];

                LaunchGameButton.IsEnabled = false;

                if (!_attachedTime.HasValue)
                {
                    _attachedTime = DateTime.Now;
                    return;
                }

                if ((DateTime.Now - _attachedTime.Value).TotalSeconds < 2)
                    return;

                if (!_hasCheckedPatch)
                {
                    if (!PatchManager.Initialize(_memoryService))
                    {
                        //          var aobScanner = new AobScanner(_memoryService);
                        //           aobScanner.QueueFallbackPatterns();
                        //           aobScanner.Run();
                    }

#if DEBUG
                    Print(_memoryService.BaseAddress);
                    Console.WriteLine($@"Base: 0x{(long)_memoryService.BaseAddress:X}");
#endif
                    _hasCheckedPatch = true;
                }


                if (!_hasAllocatedMemory)
                {
                    _memoryService.AllocCodeCave();
#if DEBUG
                    Console.WriteLine($@"Code cave: 0x{(long)CodeCaveOffsets.Base:X}");
#endif
                    _stateService.Publish(State.Attached);
                    _hasAllocatedMemory = true;
                }
                
                _multiplayerGuardService.RefreshSession();

                if (_stateService.IsLoaded())
                {
                    if (!_hasPublishedFadedIn && _hasPublishedLoaded && IsFadedIn())
                    {
                        _stateService.Publish(State.FadedIn);
                        _hasPublishedFadedIn = true;
                    }

                    if (_loaded) return;
                    _loaded = true;
                    _dlcService.CheckDlc();
                    _stateService.Publish(State.Loaded);
                    _hasPublishedLoaded = true;
                    CheckIfGameStart();
                    if (_appliedOneTimeFeatures) return;
                    _stateService.Publish(State.FirstLoaded);
                    _appliedOneTimeFeatures = true;
                }
                else if (_loaded)
                {
                    _stateService.Publish(State.NotLoaded);
                    _loaded = false;
                    _hasPublishedLoaded = false;
                    _hasPublishedFadedIn = false;
                }
            }
            else
            {
                if (_loaded) _stateService.Publish(State.NotLoaded);
                _hasCheckedPatch = false;
                _loaded = false;
                _attachedTime = null;
                _hasAllocatedMemory = false;
                _appliedOneTimeFeatures = false;
                _hasPublishedLoaded = false;
                _hasPublishedFadedIn = false;
                _stateService.Publish(State.Detached);
                IsAttachedText.Text = "Not attached";
                IsAttachedText.Foreground = (SolidColorBrush)Application.Current.Resources["NotAttachedBrush"];
                LaunchGameButton.IsEnabled = true;
            }
        }

        private bool IsFadedIn() =>
            _memoryService.Read<byte>(_memoryService.Read<nint>(Offsets.MenuMan.Base) + Offsets.MenuMan.IsFading) == 0;

        private void CheckIfGameStart()
        {
            var igt = _memoryService.Read<uint>(_memoryService.Read<nint>(Offsets.GameDataMan.Base) +
                                                Offsets.GameDataMan.Igt);
            if (igt < 5000) _stateService.Publish(State.OnNewGameStart);
        }

        private void MainWindow_Closing(object sender, CancelEventArgs e)
        {
            var bounds = WindowState == WindowState.Normal
                ? new Rect(Left, Top, ActualWidth, ActualHeight)
                : RestoreBounds;
            SettingsManager.Default.WindowLeft = bounds.Left;
            SettingsManager.Default.WindowTop = bounds.Top;
            SettingsManager.Default.Save();
        }

        private static bool IsOnVisibleScreen(double left, double top)
        {
            const double minVisibleX = 100;
            const double minVisibleY = 30;
            var vLeft = SystemParameters.VirtualScreenLeft;
            var vTop = SystemParameters.VirtualScreenTop;
            var vRight = vLeft + SystemParameters.VirtualScreenWidth;
            var vBottom = vTop + SystemParameters.VirtualScreenHeight;
            return left + minVisibleX > vLeft
                   && left < vRight - minVisibleX
                   && top + minVisibleY > vTop
                   && top < vBottom - minVisibleY;
        }

        private void LaunchGame_Click(object sender, RoutedEventArgs e) => Task.Run(ExeManager.LaunchGame);

        private void CheckUpdate_Click(object sender, RoutedEventArgs e) =>
            VersionChecker.CheckForUpdates(this, true);

        private void MainTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.Source is TabControl && MainTabControl.SelectedItem is TabItem selectedTab)
            {
                if (selectedTab.Header.ToString() == "Event")
                {
                    _stateService.Publish(State.EventTabActivated);
                }

                if (selectedTab.Header.ToString() == "Enemies")
                {
                    _stateService.Publish(State.EnemiesTabActivated);
                }
            }
        }
    }
}