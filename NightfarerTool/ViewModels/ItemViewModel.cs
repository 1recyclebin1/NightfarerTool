// 

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using NightfarerTool.Core;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Models;
using NightfarerTool.Utilities;

namespace NightfarerTool.ViewModels;

public class ItemViewModel : BaseViewModel
{
    private readonly IItemService _itemService;
    private readonly IDlcService _dlcService;
    private readonly IEventService _eventService;
    private readonly IMultiplayerGuardService _multiplayerGuardService;
    private readonly IPlayerService _playerService;
    private readonly IGameTickService _gameTickService;

    private readonly Dictionary<string, List<Item>> _itemsByCategory;

    private readonly List<SwordArt> _swordArts;
    private readonly List<Magic> _magic;
    private readonly List<AttachedEffects> _attachedEffects;


    private CancellationTokenSource _spawnCancellation;

    private bool _loaded;

    private bool _spawningBatch;
    private const uint RoundtableArea = 10;

    private bool _expeditionSpawnPending;
    private bool _fadedIn;

    public ItemSelectionViewModel ItemSelection { get; }

    public CustomItemsViewModel CustomItems { get; }

    public bool IsTabEnabled => _multiplayerGuardService.CanEnableCheats;
    public bool AreOptionsEnabled => _loaded && _fadedIn && !_spawningBatch && IsTabEnabled;


    public ItemViewModel(IItemService itemService, IDlcService dlcService,
        IStateService stateService, IEventService eventService, IMultiplayerGuardService multiplayerGuardService,
        IPlayerService playerService,
        IGameTickService gameTickService, HotkeyManager hotkeyManager)
    {
        _itemService = itemService;
        _dlcService = dlcService;
        _eventService = eventService;
        _multiplayerGuardService = multiplayerGuardService;
        _playerService = playerService;
        _gameTickService = gameTickService;

        _itemsByCategory = LoadItemData();
        WeaponList = GetStartingWeapons();
        SelectedAutoSpawnWeapon = WeaponList.FirstOrDefault();
        _swordArts = DataLoader.GetSwordArts();
        _magic = DataLoader.GetMagic();
        _attachedEffects = DataLoader.GetAttachedEffects();
        ItemSelection = new ItemSelectionViewModel(
            _itemsByCategory, _swordArts, _magic, _attachedEffects);


        SpawnItemCommand = new DelegateCommand(SpawnItem,
            () => AreOptionsEnabled && ItemSelection.SelectedItem != null);
        ItemSelection.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ItemSelection.SelectedItem)) RefreshCommands();
        };

        hotkeyManager.RegisterAction(HotkeyActions.SpawnItem, () =>
        {
            if (SpawnItemCommand.CanExecute(null)) SpawnItemCommand.Execute(null);
        });

        CustomItems = new CustomItemsViewModel(SpawnCustomItem, _swordArts, _magic, _attachedEffects);

        hotkeyManager.RegisterAction(HotkeyActions.SpawnSelectedCustomItem, () =>
        {
            if (CustomItems.SpawnItemCommand.CanExecute(null)) CustomItems.SpawnItemCommand.Execute(null);
        });

        stateService.Subscribe(State.Loaded, OnGameLoaded);
        stateService.Subscribe(State.NotLoaded, OnGameNotLoaded);
        stateService.Subscribe(State.Detached, () =>
        {
            _expeditionSpawnPending = false;
            OnGameNotLoaded();
        });
        stateService.Subscribe(State.FadedIn, OnFadedIn);
        stateService.Subscribe(State.CheatsChecking, UpdateOptionsAvailability);
        stateService.Subscribe(State.CheatsAllowed, UpdateOptionsAvailability);
        stateService.Subscribe(State.CheatsBlocked, OnCheatsBlocked);
        stateService.Subscribe(State.FirstLoaded, OnGameFirstLoaded);
    }

    #region Commands

    public ICommand SpawnItemCommand { get; set; }

    #endregion

    #region Properties

    private bool _autoSpawnEnabled;

    public bool AutoSpawnEnabled
    {
        get => _autoSpawnEnabled;
        set => SetProperty(ref _autoSpawnEnabled, value);
    }

    private Item _selectedAutoSpawnWeapon;

    public Item SelectedAutoSpawnWeapon
    {
        get => _selectedAutoSpawnWeapon;
        set => SetProperty(ref _selectedAutoSpawnWeapon, value);
    }

    private List<Item> _weaponList;

    public List<Item> WeaponList
    {
        get => _weaponList;
        private set => SetProperty(ref _weaponList, value);
    }

    #endregion

    #region Private Methods

    private void OnGameLoaded()
    {
        _spawnCancellation?.Dispose();
        _spawnCancellation = new CancellationTokenSource();
        ItemSelection.IsScholar = _playerService.GetHeroId() == Heroes.HeroId.Scholar;
        if (!_loaded) _gameTickService.Subscribe(ItemTick);
        _loaded = true;
        RefreshCommands();
    }

    private void OnGameNotLoaded()
    {
        if (_loaded) _gameTickService.Unsubscribe(ItemTick);
        _loaded = false;
        _fadedIn = false;
        _spawnCancellation?.Cancel();
        RefreshCommands();
    }

    private void OnGameFirstLoaded()
    {
        var hasDlc = _dlcService.IsDlcAvailable;
        ItemSelection.SetDlcAvailable(hasDlc);
    }

    private void OnFadedIn()
    {
        _fadedIn = true;
        _multiplayerGuardService.RefreshSession();
        UpdateOptionsAvailability();
        if (!IsTabEnabled)
            if (!_multiplayerGuardService.IsCheckingFriendship)
                OnCheatsBlocked();
    }

    private void UpdateOptionsAvailability()
    {
        OnPropertyChanged(nameof(IsTabEnabled));
        RefreshCommands();
    }

    private void OnCheatsBlocked()
    {
        _expeditionSpawnPending = false;
        _spawnCancellation?.Cancel();
        UpdateOptionsAvailability();
    }

    private void SpawnCustomItem(ItemSpawnRequest request)
    {
        if (!AreOptionsEnabled)
            return;
        if (!_multiplayerGuardService.TryToEnableCheats())
            return;
        _itemService.SpawnItem(request);
    }

    // A whole tick service for this bum :bigsad: 
    // now no longer only for that :steamjolly:
    private void ItemTick()
    {
        ItemSelection.IsScholar = _playerService.GetHeroId() == Heroes.HeroId.Scholar;

        if (AutoSpawnEnabled)
        {
            TrySpawnAtExpeditionStart();
        }
        else
            _expeditionSpawnPending = false;
    }

    private async void TrySpawnAtExpeditionStart()
    {
        uint area = _playerService.GetBlockId() >> 24;

        if (area == RoundtableArea)
        {
            _expeditionSpawnPending = true;
            return;
        }

        if (!_expeditionSpawnPending || !_fadedIn || !AreOptionsEnabled ||
            area < 20 || area == 0xFF)
            return;

        _expeditionSpawnPending = false;

        var requests = CreateSelectedSpawnRequests();
        bool firstTalisman = true;

        foreach (var request in requests)
        {
            if (request.Item.SourceParam != Param.EquipParamAccessory) continue;

            request.PreferredSlot = 21;
            request.Behaviour = firstTalisman
                ? SpawnBehaviour.DiscardOldWhenFull
                : SpawnBehaviour.DropNewWhenFull;
            firstTalisman = false;
        }

        await SpawnRequestsAsync(requests, replaceOldWeapons: true);
    }

    private void RefreshCommands()
    {
        OnPropertyChanged(nameof(AreOptionsEnabled));
        CustomItems.AreOptionsEnabled = AreOptionsEnabled;
        ((DelegateCommand)SpawnItemCommand).RaiseCanExecuteChanged();
    }


    private Dictionary<string, List<Item>> LoadItemData() => new()
    {
        ["Goods"] = DataLoader.GetGoods(),
        ["Talismans"] = DataLoader.GetItems("Talismans", "Talismans", Param.EquipParamAccessory),
        ["Key Items"] = DataLoader.GetItems("KeyItems", "Key Items"),
        ["Outfits"] = DataLoader.GetItems("Outfits", "Outfits"),
        ["Vessels"] = DataLoader.GetItems("Vessels", "Vessels"),
        ["Weapons"] = DataLoader.GetWeapons().Cast<Item>().ToList()
    };


    private List<Item> GetStartingWeapons()
    {
        return _itemsByCategory["Weapons"].OfType<Weapon>()
            .GroupBy(weapon => (weapon.SourceParam, weapon.GroupId != 0 ? weapon.GroupId : weapon.Id))
            .Select(group => (Item)(group.FirstOrDefault(weapon => weapon.Variant == "Default") ?? group.First()))
            .OrderBy(weapon => weapon.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async void SpawnItem()
    {
        if (!AreOptionsEnabled)
            return;
        if (!_multiplayerGuardService.TryToEnableCheats())
            return;
        var requests = CreateSelectedSpawnRequests();
        bool replaceOldWeapons = requests.Count > 1 &&
                                 ItemSelection.SelectedSpawnBehaviour == SpawnBehaviour.DiscardOldWhenFull;

        await SpawnRequestsAsync(requests, replaceOldWeapons);
    }

    private List<ItemSpawnRequest> CreateSelectedSpawnRequests()
    {
        var selectedItem = ItemSelection.SelectedItem;

        if (ItemSelection.SelectedItems.Count > 1)
        {
            return ItemSelection.SelectedItems
                .Select(item => CreateSpawnRequest(item, ReferenceEquals(item, selectedItem)))
                .ToList();
        }

        return selectedItem == null
            ? new List<ItemSpawnRequest>()
            : new List<ItemSpawnRequest> { CreateSpawnRequest(selectedItem, useSelection: true) };
    }


    private ItemSpawnRequest CreateSpawnRequest(Item item, bool useSelection)
    {
        if (useSelection && item is Weapon) item = ItemSelection.SelectedWeapon;
        var weapon = item as Weapon;
        bool isGoods = item.CategoryName == "Goods";
        int stackSize = ItemSelection.IsScholar
            ? item.BagcraftStackSize ?? item.StackSize
            : item.StackSize;

        var request = new ItemSpawnRequest
        {
            Item = item,
            Quantity = isGoods ? Math.Max(1, stackSize) : 1,
            PreferredSlot = item.SourceParam == Param.EquipParamAccessory ? 21 : 0,
            Behaviour = isGoods ? SpawnBehaviour.DropNewWhenFull : SpawnBehaviour.DropOldWhenFull
        };

        if (weapon != null)
        {
            request.Reinforcement = weapon.OverrideLevel ??
                                    (weapon.UpgradeType < 3 ? weapon.CurrentLevel ?? 0 : -1);
            request.SwordArt = weapon.OverrideSwordArt ?? -2;
            if (weapon.OverrideEffects != null)
            {
                request.Effect1 = weapon.OverrideEffects[0];
                request.Effect2 = weapon.OverrideEffects[1];
                request.Effect3 = weapon.OverrideEffects[2];
            }
        }

        if (useSelection)
        {
            request.Quantity = isGoods ? ItemSelection.SelectedQuantity : 1;
            request.PreferredSlot = ItemSelection.SelectedSpawnSlot;
            request.Behaviour = ItemSelection.SelectedSpawnBehaviour;
            if (weapon != null)
            {
                request.Reinforcement = ItemSelection.CanUpgrade || weapon.OverrideLevel.HasValue
                    ? ItemSelection.SelectedUpgrade
                    : -1;
                request.Cursed = ItemSelection.SelectedCursed;
                request.Mutated = ItemSelection.SelectedMutated;

                request.SwordArt = ItemSelection.SelectedSwordArt;
                request.SwordArtTable = ItemSelection.SelectedSwordArtTable;

                request.Magic1 = ItemSelection.SelectedMagic1;
                request.Magic2 = ItemSelection.SelectedMagic2;
                request.MagicTable1 = ItemSelection.SelectedMagicTable1;
                request.MagicTable2 = ItemSelection.SelectedMagicTable2;

                request.Effect1 = ItemSelection.SelectedEffect1;
                request.Effect2 = ItemSelection.SelectedEffect2;
                request.Effect3 = ItemSelection.SelectedEffect3;
                request.EffectTable1 = ItemSelection.SelectedEffectTable1;
                request.EffectTable2 = ItemSelection.SelectedEffectTable2;
                request.EffectTable3 = ItemSelection.SelectedEffectTable3;
                request.EffectTable4 = ItemSelection.SelectedEffectTable4;
                request.EffectTable5 = ItemSelection.SelectedEffectTable5;
                request.EffectTable6 = ItemSelection.SelectedEffectTable6;
            }
        }

        return request;
    }

    private async Task SpawnRequestsAsync(List<ItemSpawnRequest> requests, bool replaceOldWeapons = false)
    {
        if (!AreOptionsEnabled || !_multiplayerGuardService.CanEnableCheats)
            return;

        if (_spawnCancellation == null || _spawnCancellation.IsCancellationRequested)
        {
            _spawnCancellation?.Dispose();
            _spawnCancellation = new CancellationTokenSource();
        }

        var cancellationToken = _spawnCancellation.Token;


        if (requests.Count == 1 && !replaceOldWeapons)
        {
            _itemService.SpawnItem(requests[0]);
        }
        else if (requests.Count > 0)
        {
            _spawningBatch = true;
            RefreshCommands();

            await _itemService.SpawnItemsAsync(requests, cancellationToken, replaceOldWeapons);

            _spawningBatch = false;
            RefreshCommands();
        }
    }

    #endregion
}