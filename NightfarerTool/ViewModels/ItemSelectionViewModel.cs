using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using NightfarerTool.Enums;
using NightfarerTool.Models;

namespace NightfarerTool.ViewModels;

public class ItemSelectionViewModel : BaseViewModel
{
    private readonly List<Item> _allItems;
    private readonly List<Magic> _allMagic;

    private static readonly CompareInfo _compareInfo = CultureInfo.InvariantCulture.CompareInfo;

    private bool _hasDlc;
    private string _preSearchCategory;
    private bool _isSearchActive;

    public bool IsSearchActive
    {
        get => _isSearchActive;
        private set => SetProperty(ref _isSearchActive, value);
    }

    public ItemSelectionViewModel(Dictionary<string, List<Item>>
            itemsByCategory,
        List<SwordArt> swordArts, List<Magic> magic, List<AttachedEffects> attachEffects)
    {
        _allItems = itemsByCategory.Values.SelectMany(x => x).ToList();

        Categories = new ObservableCollection<string>(itemsByCategory.Keys);

        AvailableSwordArts =
            new ObservableCollection<SwordArt>(swordArts.OrderBy(art => art.Name, StringComparer.OrdinalIgnoreCase));
        AvailableSwordArts.Insert(0, new SwordArt { Id = -1, Name = "None" });
        AvailableSwordArts.Insert(0, new SwordArt { Id = -2, Name = "Default Roll" });

        AvailableEffects =
            new ObservableCollection<AttachedEffects>(attachEffects.OrderBy(effect => effect.Name,
                StringComparer.OrdinalIgnoreCase));
        AvailableEffects.Insert(0, new AttachedEffects { Id = -1, Name = "None" });
        AvailableEffects.Insert(0, new AttachedEffects { Id = -2, Name = "Default Roll" });

        _allMagic = magic;

        SelectedCategory = Categories.FirstOrDefault();
    }

    public void SetDlcAvailable(bool hasDlc)
    {
        if (_hasDlc == hasDlc) return;
        
        _hasDlc = hasDlc;
        if (IsSearchActive)
            ApplyFilter();
        else
            UpdateItemsList();
    }

    #region Properties
    
    public bool IsScholar { get; set; } // bagcraft my beloved
    public ObservableCollection<string> Categories { get; }
    public List<Item> SelectedItems { get; set; } = new();

    private ObservableCollection<Item> _items = new();

    public ObservableCollection<Item> Items
    {
        get => _items;
        private set => SetProperty(ref _items, value);
    }

    public Weapon SelectedWeapon => SelectedVariant;
    public int SelectedItemUpgradeType => SelectedWeapon?.UpgradeType ?? -1;

    public ObservableCollection<SwordArt> AvailableSwordArts { get; }
    public ObservableCollection<AttachedEffects> AvailableEffects { get; }

    private string _selectedCategory;

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (!SetProperty(ref _selectedCategory, value) || value == null) return;

            if (_isSearchActive)
            {
                IsSearchActive = false;
                _searchText = string.Empty;
                OnPropertyChanged(nameof(SearchText));
                _preSearchCategory = null;
            }

            UpdateItemsList();
        }
    }

    private string _searchText = string.Empty;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (!SetProperty(ref _searchText, value)) return;

            if (string.IsNullOrEmpty(value))
            {
                IsSearchActive = false;
                if (_preSearchCategory != null)
                {
                    _selectedCategory = _preSearchCategory;
                    OnPropertyChanged(nameof(SelectedCategory));
                    UpdateItemsList();
                    _preSearchCategory = null;
                }
            }
            else
            {
                if (!_isSearchActive)
                {
                    _preSearchCategory = _selectedCategory;
                    IsSearchActive = true;
                }

                ApplyFilter();
            }
        }
    }

    private Item _selectedItem;

    public Item SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (!SetProperty(ref _selectedItem, value)) return;

            if (value is Weapon weapon)
            {
                AvailableVariants = new ObservableCollection<Weapon>(_allItems.OfType<Weapon>().Where(candidate =>
                    candidate.SourceParam == weapon.SourceParam &&
                    (weapon.GroupId != 0 ? candidate.GroupId == weapon.GroupId : candidate.Id == weapon.Id) &&
                    (_hasDlc || !candidate.IsDlc)));

                SelectedVariant = IsSearchActive
                    ? weapon
                    : AvailableVariants.FirstOrDefault(candidate => candidate.Variant == "Default") ??
                      AvailableVariants.FirstOrDefault();
            }
            else
            {
                AvailableVariants = new ObservableCollection<Weapon>();
                _selectedVariant = null;
                OnPropertyChanged(nameof(SelectedVariant));
                ConfigureSelection();
            }
        }
    }

    private ObservableCollection<Weapon> _availableVariants = new();

    // this one is I didn't know what else to name it, it's basically the last 4 digits of a custom weapon row
    // I made it initially because I didn't want to get 20 same weapon entries because it won't make sense if you don't know the id and what it contains
    // 0000 is the default for every weapon, 0050 is physical (as in no element), 0060 is rot, 0070 is sleep,
    // 0100 is a randomly selected element, 0500 is fire, 0600 is lightning, 0700 is holy, 0800 is magic,
    // 0900 is frost, 1000 is poison, 1100 is blood, 1200 is occult,
    // 5000 is cursed weapons usually I called it unique like Smithbox does to not make things too confusing, but they will be anyway
    // hero weapons are weird because they don't follow this rule, I kinda set them up separately because of that okok
    public ObservableCollection<Weapon> AvailableVariants
    {
        get => _availableVariants;
        private set => SetProperty(ref _availableVariants, value);
    }

    private Weapon _selectedVariant;

    public Weapon SelectedVariant
    {
        get => _selectedVariant;
        set
        {
            if (SetProperty(ref _selectedVariant, value)) ConfigureSelection();
        }
    }

    private ObservableCollection<Magic> _availableMagic = new();

    public ObservableCollection<Magic> AvailableMagic
    {
        get => _availableMagic;
        private set => SetProperty(ref _availableMagic, value);
    }

    // inventory
    private ObservableCollection<KeyValuePair<int, string>> _availableSpawnSlots = new();

    public ObservableCollection<KeyValuePair<int, string>> AvailableSpawnSlots
    {
        get => _availableSpawnSlots;
        private set => SetProperty(ref _availableSpawnSlots, value);
    }

    private bool _quantityEnabled;

    public bool QuantityEnabled
    {
        get => _quantityEnabled;
        private set => SetProperty(ref _quantityEnabled, value);
    }

    private bool _showQuantityOptions = false;

    public bool ShowQuantityOptions
    {
        get => _showQuantityOptions;
        private set => SetProperty(ref _showQuantityOptions, value);
    }

    private int _maxQuantity = 1;

    public int MaxQuantity
    {
        get => _maxQuantity;
        private set => SetProperty(ref _maxQuantity, value);
    }

    private int _selectedQuantity = 1;

    public int SelectedQuantity
    {
        get => _selectedQuantity;
        set
        {
            int clampedValue = Math.Max(1, Math.Min(value, MaxQuantity));
            SetProperty(ref _selectedQuantity, clampedValue);
        }
    }

    private bool _canUpgrade;

    public bool CanUpgrade
    {
        get => _canUpgrade;
        private set => SetProperty(ref _canUpgrade, value);
    }

    private bool _showUpgradeOptions;

    public bool ShowUpgradeOptions
    {
        get => _showUpgradeOptions;
        private set => SetProperty(ref _showUpgradeOptions, value);
    }


    private int _maxUpgradeLevel = 0; // Legendary weapons um

    public int MaxUpgradeLevel
    {
        get => _maxUpgradeLevel;
        private set => SetProperty(ref _maxUpgradeLevel, value);
    }

    private bool _showWeaponOptions = false;

    public bool ShowWeaponOptions
    {
        get => _showWeaponOptions;
        private set => SetProperty(ref _showWeaponOptions, value);
    }

    private bool _showSwordArtOptions = false;

    public bool ShowSwordArtOptions
    {
        get => _showSwordArtOptions;
        private set => SetProperty(ref _showSwordArtOptions, value);
    }

    private bool _showMagicOptions = false;

    public bool ShowMagicOptions
    {
        get => _showMagicOptions;
        private set => SetProperty(ref _showMagicOptions, value);
    }

    private bool _showVariantOptions = false;

    public bool ShowVariantOptions
    {
        get => _showVariantOptions;
        private set => SetProperty(ref _showVariantOptions, value);
    }

    private bool _showSpawnSlotOptions = false;

    public bool ShowSpawnSlotOptions
    {
        get => _showSpawnSlotOptions;
        private set => SetProperty(ref _showSpawnSlotOptions, value);
    }

    // the cool stuff :cutewaiting:
    private bool _showSpawnBehaviourOptions = false;

    public bool ShowSpawnBehaviourOptions
    {
        get => _showSpawnBehaviourOptions;
        private set => SetProperty(ref _showSpawnBehaviourOptions, value);
    }

    private int _selectedCursed = -1;
    // -1 = default, 0 = not cursed, 1 = cursed (cursed is short for red weapon btw)

    public int SelectedCursed
    {
        get => _selectedCursed;
        set => SetProperty(ref _selectedCursed, value);
    }

    private int _selectedMutated = -1;
    // -1 default (red is mutated, not red is not) / 0 use table 1 2 3 / 1 use table 4 5 6 (mutation table)
    // mutation is the thing that makes the weapons that drop from red enemies in don have more effects than their counterparts in vanilla nr 

    public int SelectedMutated
    {
        get => _selectedMutated;
        set => SetProperty(ref _selectedMutated, value);
    }

    // attached weapon arts, spells, and attachEffects, the way I did it in asm they override the tables
    // I'm keeping the tables anyway because I think it will be nice for a more ""advanced"" item spawn menu 
    // -2 means it will follow the values in the EquipParamCustomWeapon okak

    private int _selectedSwordArt = -2;

    public int SelectedSwordArt
    {
        get => _selectedSwordArt;
        set => SetProperty(ref _selectedSwordArt, value);
    }

    private int _selectedSwordArtTable = -2;

    public int SelectedSwordArtTable
    {
        get => _selectedSwordArtTable;
        set => SetProperty(ref _selectedSwordArtTable, value);
    }

    private int _selectedMagic1 = -2; // R1

    public int SelectedMagic1
    {
        get => _selectedMagic1;
        set => SetProperty(ref _selectedMagic1, value);
    }

    private int _selectedMagic2 = -2; // R2

    public int SelectedMagic2
    {
        get => _selectedMagic2;
        set => SetProperty(ref _selectedMagic2, value);
    }

    private int _selectedMagicTable1 = -2;

    public int SelectedMagicTable1
    {
        get => _selectedMagicTable1;
        set => SetProperty(ref _selectedMagicTable1, value);
    }

    private int _selectedMagicTable2 = -2;

    public int SelectedMagicTable2
    {
        get => _selectedMagicTable2;
        set => SetProperty(ref _selectedMagicTable2, value);
    }

    private int _selectedEffect1 = -2;

    public int SelectedEffect1
    {
        get => _selectedEffect1;
        set => SetProperty(ref _selectedEffect1, value);
    }

    private int _selectedEffect2 = -2;

    public int SelectedEffect2
    {
        get => _selectedEffect2;
        set => SetProperty(ref _selectedEffect2, value);
    }

    private int _selectedEffect3 = -2;

    public int SelectedEffect3
    {
        get => _selectedEffect3;
        set => SetProperty(ref _selectedEffect3, value);
    }

    // Regular tables
    private int _selectedEffectTable1 = -2;

    public int SelectedEffectTable1
    {
        get => _selectedEffectTable1;
        set => SetProperty(ref _selectedEffectTable1, value);
    }

    private int _selectedEffectTable2 = -2;

    public int SelectedEffectTable2
    {
        get => _selectedEffectTable2;
        set => SetProperty(ref _selectedEffectTable2, value);
    }

    private int _selectedEffectTable3 = -2;

    public int SelectedEffectTable3
    {
        get => _selectedEffectTable3;
        set => SetProperty(ref _selectedEffectTable3, value);
    }

    // Mutation tables
    private int _selectedEffectTable4 = -2;

    public int SelectedEffectTable4
    {
        get => _selectedEffectTable4;
        set => SetProperty(ref _selectedEffectTable4, value);
    }

    private int _selectedEffectTable5 = -2;

    public int SelectedEffectTable5
    {
        get => _selectedEffectTable5;
        set => SetProperty(ref _selectedEffectTable5, value);
    }

    private int _selectedEffectTable6 = -2;

    public int SelectedEffectTable6
    {
        get => _selectedEffectTable6;
        set => SetProperty(ref _selectedEffectTable6, value);
    }

    private SpawnBehaviour _selectedSpawnBehaviour;

    public SpawnBehaviour SelectedSpawnBehaviour
    {
        get => _selectedSpawnBehaviour;
        set => SetProperty(ref _selectedSpawnBehaviour, value);
    }

    private int _selectedSpawnSlot;

    public int SelectedSpawnSlot
    {
        get => _selectedSpawnSlot;
        set => SetProperty(ref _selectedSpawnSlot, value);
    }

    private int _selectedUpgrade;
    // -1 copy whatever the param has
    // noting logic for later: 0-3 common, 0-2 uncommon, 0-1 rare, can't upgrade legendary or cursed

    public int SelectedUpgrade
    {
        get => _selectedUpgrade;
        set => SetProperty(ref _selectedUpgrade, Math.Max(0, Math.Min(value, MaxUpgradeLevel)));
    }

    #endregion

    #region Private Methods

    private void UpdateItemsList()
    {
        var items = _allItems.Where(item =>
            item.CategoryName == SelectedCategory &&
            (_hasDlc || !item.IsDlc));

        var groupedItems = items.GroupBy(item => (
            item.SourceParam,
            item.CategoryName,
            IsWeapon: item is Weapon,
            GroupId: item is Weapon weapon && weapon.GroupId != 0
                ? weapon.GroupId
                : item.Id));

        Items = new ObservableCollection<Item>(
            groupedItems
                .Select(group =>
                    group.FirstOrDefault(item =>
                        item is Weapon weapon &&
                        weapon.Variant == "Default") ?? group.First())
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase));

        SelectedItems.Clear();
        SelectedItem = Items.FirstOrDefault();
    }

    private void ApplyFilter()
    {
        string search = SearchText.Trim();

        var items = _allItems.Where(item =>
            (_hasDlc || !item.IsDlc) &&
            (_compareInfo.IndexOf(
                 item.Name,
                 search,
                 CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0 ||
             item is Weapon weapon &&
             _compareInfo.IndexOf(
                 weapon.Variant ?? string.Empty,
                 search,
                 CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0));

        var groupedItems = items.GroupBy(item => (
            item.SourceParam,
            item.CategoryName,
            IsWeapon: item is Weapon,
            GroupId: item is Weapon weapon && weapon.GroupId != 0
                ? weapon.GroupId
                : item.Id));

        Items = new ObservableCollection<Item>(
            groupedItems
                .Select(group => group.First())
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase));

        SelectedItems.Clear();
        SelectedItem = Items.FirstOrDefault();
    }


    // big method, maybe turn it into smaller methods for easier readability, it's fine as is for now ig
    private void ConfigureSelection()
    {
        OnPropertyChanged(nameof(SelectedWeapon));
        OnPropertyChanged(nameof(SelectedItemUpgradeType));

        ResetSpawnOptions();
        ConfigureQuantity(SelectedItem);
        ConfigureForWeapon(SelectedWeapon);
        ConfigureSpawnSlots(SelectedWeapon, SelectedItem);
    }

    private void ResetSpawnOptions()
    {
        SelectedCursed = -1;
        SelectedMutated = -1;
        SelectedSwordArt = -2;
        SelectedMagic1 = -2;
        SelectedMagic2 = -2;
        SelectedEffect1 = -2;
        SelectedEffect2 = -2;
        SelectedEffect3 = -2;
        SelectedSwordArtTable = -2;
        SelectedMagicTable1 = -2;
        SelectedMagicTable2 = -2;
        SelectedEffectTable1 = -2;
        SelectedEffectTable2 = -2;
        SelectedEffectTable3 = -2;
        SelectedEffectTable4 = -2;
        SelectedEffectTable5 = -2;
        SelectedEffectTable6 = -2;
    }

    private void ConfigureQuantity(Item item)
    {
        bool isGoods = item?.CategoryName == "Goods";
        ShowQuantityOptions = isGoods;
        QuantityEnabled = isGoods;
        MaxQuantity = isGoods ? short.MaxValue : 1;
        if (isGoods)
        {
            int stackSize = IsScholar
                ? item.BagcraftStackSize ?? item.StackSize
                : item.StackSize;

            SelectedQuantity = Math.Max(1, stackSize);
        }
        else
        {
            SelectedQuantity = 1;
        }
    }

    private void ConfigureForWeapon(Weapon weapon)
    {
        ShowWeaponOptions = weapon != null;
        ShowVariantOptions = weapon != null && AvailableVariants.Count > 1;
        CanUpgrade = weapon != null && weapon.UpgradeType < 3;
        ShowUpgradeOptions = CanUpgrade;
        MaxUpgradeLevel = weapon == null
            ? 0
            : CanUpgrade
                ? 3 - weapon.UpgradeType
                : weapon.OverrideLevel ?? weapon.CurrentLevel ?? 0;
        SelectedUpgrade = weapon?.OverrideLevel ?? weapon?.CurrentLevel ?? 0;

        ConfigureMagicOptions(weapon);
        ApplyWeaponDefaults(weapon);
    }

    private void ConfigureMagicOptions(Weapon weapon)
    {
        ShowMagicOptions = weapon != null && (weapon.CanCastMagic || weapon.CanCastIncantation);

        ShowSwordArtOptions = weapon != null && !ShowMagicOptions;


        // Build the complete list before publishing it to the bound dropdowns.
        var options = new List<Magic>
        {
            new Magic { Id = -2, Name = "Default Roll" },
            new Magic { Id = -1, Name = "None" }
        };
        options.AddRange(_allMagic.Where(magic => weapon != null &&
                (magic.MagicType == 0 && weapon.CanCastMagic ||
                 magic.MagicType == 1 && weapon.CanCastIncantation))
            .OrderBy(magic => magic.Name, StringComparer.OrdinalIgnoreCase));
        AvailableMagic = new ObservableCollection<Magic>(options);
        SelectedMagic1 = -2;
        SelectedMagic2 = -2;
        // Reapply even if the backing IDs were already -2 before the list changed.
        OnPropertyChanged(nameof(SelectedMagic1));
        OnPropertyChanged(nameof(SelectedMagic2));
    }

    private void ApplyWeaponDefaults(Weapon weapon)
    {
        if (weapon != null)
        {
            SelectedSwordArt = weapon.OverrideSwordArt ?? -2;
            if (weapon.OverrideEffects != null)
            {
                SelectedEffect1 = weapon.OverrideEffects[0];
                SelectedEffect2 = weapon.OverrideEffects[1];
                SelectedEffect3 = weapon.OverrideEffects[2];
            }
        }
    }

    public IEnumerable<SpawnBehaviour> AvailableSpawnBehaviours =>
        SelectedItem?.CategoryName == "Goods"
            ? new[] { SpawnBehaviour.DropNewWhenFull, SpawnBehaviour.AlwaysDropNew }
            : (SpawnBehaviour[])Enum.GetValues(typeof(SpawnBehaviour));

    private void ConfigureSpawnSlots(Weapon weapon, Item item)
    {
        OnPropertyChanged(nameof(AvailableSpawnBehaviours));
        bool isGoods = item?.CategoryName == "Goods";
        bool isTalisman = item?.SourceParam == Param.EquipParamAccessory;
        ShowSpawnSlotOptions = weapon != null || isTalisman;
        ShowSpawnBehaviourOptions = weapon != null || isTalisman || isGoods;
        var slots = weapon != null
            ? Enumerable.Range(0, 6).Select(slot => new KeyValuePair<int, string>(slot, $"Slot {slot + 1}"))
            : isTalisman
                ? new[] { new KeyValuePair<int, string>(21, "Slot 1"), new KeyValuePair<int, string>(22, "Slot 2") }
                : Enumerable.Empty<KeyValuePair<int, string>>();
        AvailableSpawnSlots = new ObservableCollection<KeyValuePair<int, string>>(slots);
        SelectedSpawnSlot = AvailableSpawnSlots.FirstOrDefault().Key;
        OnPropertyChanged(nameof(SelectedSpawnSlot));
        SelectedSpawnBehaviour = isGoods
            ? SpawnBehaviour.DropNewWhenFull
            : SpawnBehaviour.DropOldWhenFull;
    }

    #endregion
}