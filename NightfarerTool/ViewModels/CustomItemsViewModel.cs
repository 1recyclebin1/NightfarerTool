using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows.Input;
using NightfarerTool.Core;
using NightfarerTool.Enums;
using NightfarerTool.Models;
using NightfarerTool.Services;
using NightfarerTool.Utilities;

namespace NightfarerTool.ViewModels;

public class CustomItemsViewModel : BaseViewModel
{
    #region Fields

    private readonly Action<ItemSpawnRequest> _spawnItem;
    private Dictionary<Param, List<ParamEntry>> _catalogs;
    private readonly Dictionary<Param, List<KeyValuePair<int, string>>> _defaultNames;
    private List<Item> _allItems = new();

    #endregion

    #region Constructor

    public CustomItemsViewModel(Action<ItemSpawnRequest> spawnItem,
        List<SwordArt> swordArts, List<Magic> magic, List<AttachedEffects> attachedEffects)
    {
        _spawnItem = spawnItem;
        _defaultNames = new Dictionary<Param, List<KeyValuePair<int, string>>>
        {
            [Param.SwordArtsParam] = swordArts.Select(row => new KeyValuePair<int, string>(row.Id, row.Name)).ToList(),
            [Param.Magic] = magic.Select(row => new KeyValuePair<int, string>(row.Id, row.Name)).ToList(),
            [Param.AttachEffectParam] =
                attachedEffects.Select(row => new KeyValuePair<int, string>(row.Id, row.Name)).ToList()
        };
        _selectedDirectory = SettingsManager.Default.CustomItemsDirectory;
        SelectDirectoryCommand = new DelegateCommand(SelectDirectory);
        ClearDirectoryCommand = new DelegateCommand(ClearDirectory);
        ReloadCsvCommand = new DelegateCommand(ReloadCatalogs);
        SpawnItemCommand = new DelegateCommand(SpawnItem,
            () => AreOptionsEnabled && SelectedItem != null);
        ReloadCatalogs();
    }

    #endregion

    #region Commands

    public ICommand SelectDirectoryCommand { get; }
    public ICommand ClearDirectoryCommand { get; }
    public ICommand ReloadCsvCommand { get; }
    public ICommand SpawnItemCommand { get; }

    #endregion

    #region Properties

    public ObservableCollection<string> Categories { get; } = new() { "Weapons", "Goods", "Talismans" };
    private string _selectedDirectory;

    public string SelectedDirectory
    {
        get => _selectedDirectory;
        private set => SetProperty(ref _selectedDirectory, value);
    }

    private bool _editRawIds;

    public bool EditRawIds
    {
        get => _editRawIds;
        set => SetProperty(ref _editRawIds, value);
    }

    private bool _areOptionsEnabled;

    public bool AreOptionsEnabled
    {
        get => _areOptionsEnabled;
        set
        {
            if (SetProperty(ref _areOptionsEnabled, value))
                ((DelegateCommand)SpawnItemCommand).RaiseCanExecuteChanged();
        }
    }

    private string _selectedCategory = "Weapons";

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (!SetProperty(ref _selectedCategory, value)) return;
            _searchText = string.Empty;
            OnPropertyChanged(nameof(SearchText));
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
            if (string.IsNullOrWhiteSpace(value)) UpdateItemsList();
            else ApplyFilter();
        }
    }

    private ObservableCollection<Item> _items = new();

    public ObservableCollection<Item> Items
    {
        get => _items;
        private set => SetProperty(ref _items, value);
    }

    private Item _selectedItem;

    public Item SelectedItem
    {
        get => _selectedItem;
        set
        {
            bool sameItem = _selectedItem != null && value != null &&
                            _selectedItem.SourceParam == value.SourceParam && _selectedItem.Id == value.Id;
            if (!SetProperty(ref _selectedItem, value)) return;
            OnPropertyChanged(nameof(ShowWeaponOptions));
            OnPropertyChanged(nameof(ShowQuantityOptions));
            OnPropertyChanged(nameof(ShowSlotOptions));
            OnPropertyChanged(nameof(AvailableSpawnBehaviours));
            if (!sameItem) ResetOverrides();
            ConfigureSpawnSlots(sameItem);
            ((DelegateCommand)SpawnItemCommand).RaiseCanExecuteChanged();
        }
    }

    public bool ShowWeaponOptions => SelectedItem?.SourceParam == Param.EquipParamCustomWeapon;
    public bool ShowQuantityOptions => SelectedItem?.SourceParam == Param.EquipParamGoods;
    public bool ShowSlotOptions => ShowWeaponOptions || SelectedItem?.SourceParam == Param.EquipParamAccessory;
    private ObservableCollection<KeyValuePair<int, string>> _availableSpawnSlots = new();

    public ObservableCollection<KeyValuePair<int, string>> AvailableSpawnSlots
    {
        get => _availableSpawnSlots;
        private set => SetProperty(ref _availableSpawnSlots, value);
    }

    public IEnumerable<SpawnBehaviour> AvailableSpawnBehaviours => ShowQuantityOptions
        ? new[] { SpawnBehaviour.DropNewWhenFull, SpawnBehaviour.AlwaysDropNew }
        : (SpawnBehaviour[])Enum.GetValues(typeof(SpawnBehaviour));

    private readonly Dictionary<Param, IReadOnlyList<KeyValuePair<int, string>>> _options = new();
    public IReadOnlyList<KeyValuePair<int, string>> SwordArtOptions => _options[Param.SwordArtsParam];
    public IReadOnlyList<KeyValuePair<int, string>> SwordArtTableOptions => _options[Param.SwordArtsTableParam];
    public IReadOnlyList<KeyValuePair<int, string>> MagicOptions => _options[Param.Magic];
    public IReadOnlyList<KeyValuePair<int, string>> MagicTableOptions => _options[Param.MagicTableParam];
    public IReadOnlyList<KeyValuePair<int, string>> EffectOptions => _options[Param.AttachEffectParam];
    public IReadOnlyList<KeyValuePair<int, string>> EffectTableOptions => _options[Param.AttachEffectTableParam];

    private int _selectedQuantity = 1;

    public int SelectedQuantity
    {
        get => _selectedQuantity;
        set => SetProperty(ref _selectedQuantity, value);
    }

    private int _selectedUpgrade = -1;

    public int SelectedUpgrade
    {
        get => _selectedUpgrade;
        set => SetProperty(ref _selectedUpgrade, value);
    }

    private int _selectedCursed = -1;

    public int SelectedCursed
    {
        get => _selectedCursed;
        set => SetProperty(ref _selectedCursed, value);
    }

    private int _selectedMutated = -1;

    public int SelectedMutated
    {
        get => _selectedMutated;
        set => SetProperty(ref _selectedMutated, value);
    }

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

    private int _selectedMagic1 = -2;

    public int SelectedMagic1
    {
        get => _selectedMagic1;
        set => SetProperty(ref _selectedMagic1, value);
    }

    private int _selectedMagic2 = -2;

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

    private int _selectedSpawnSlot = 0;

    public int SelectedSpawnSlot
    {
        get => _selectedSpawnSlot;
        set => SetProperty(ref _selectedSpawnSlot, value);
    }

    private SpawnBehaviour _selectedSpawnBehaviour = SpawnBehaviour.DropNewWhenFull;

    public SpawnBehaviour SelectedSpawnBehaviour
    {
        get => _selectedSpawnBehaviour;
        set => SetProperty(ref _selectedSpawnBehaviour, value);
    }

    #endregion

    #region Private Methods

    private void SelectDirectory()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Select folder containing custom item CSVs",
            FileName = "Select this folder",
            Filter = "Folder selection|*.folder",
            CheckFileExists = false,
            CheckPathExists = true,
            OverwritePrompt = false
        };
        if (Directory.Exists(SelectedDirectory)) dialog.InitialDirectory = SelectedDirectory;
        if (dialog.ShowDialog() != true) return;
        SelectedDirectory = Path.GetDirectoryName(dialog.FileName);
        SettingsManager.Default.CustomItemsDirectory = SelectedDirectory;
        SettingsManager.Default.Save();
        ReloadCatalogs();
    }

    private void ClearDirectory()
    {
        SelectedDirectory = string.Empty;
        SettingsManager.Default.CustomItemsDirectory = string.Empty;
        SettingsManager.Default.Save();
        ReloadCatalogs();
    }

    private void ReloadCatalogs()
    {
        var result = CustomItemCsvLoader.Load(SelectedDirectory);
        _catalogs = result.Catalogs;
        foreach (var param in CustomItemCsvLoader.SupportedParams) _options[param] = GetOptions(param);
        _allItems = new List<Item>();
        foreach (var catalog in _catalogs)
        {
            string category = catalog.Key switch
            {
                Param.EquipParamCustomWeapon => "Weapons",
                Param.EquipParamGoods => "Goods",
                Param.EquipParamAccessory => "Talismans",
                _ => null
            };
            if (category == null) continue;
            _allItems.AddRange(catalog.Value.Select(entry => new Item
            {
                Id = unchecked((int)entry.Id),
                Name = entry.Name,
                SourceParam = catalog.Key,
                CategoryName = category,
                StackSize = 1
            }));
        }

        foreach (string property in new[]
                 {
                     nameof(SwordArtOptions), nameof(SwordArtTableOptions),
                     nameof(MagicOptions), nameof(MagicTableOptions), nameof(EffectOptions), nameof(EffectTableOptions)
                 })
            OnPropertyChanged(property);
        if (string.IsNullOrWhiteSpace(SearchText)) UpdateItemsList();
        else ApplyFilter();
        foreach (string property in new[]
                 {
                     nameof(SelectedSwordArt), nameof(SelectedSwordArtTable),
                     nameof(SelectedMagic1), nameof(SelectedMagic2), nameof(SelectedMagicTable1),
                     nameof(SelectedMagicTable2),
                     nameof(SelectedEffect1), nameof(SelectedEffect2), nameof(SelectedEffect3),
                     nameof(SelectedEffectTable1), nameof(SelectedEffectTable2), nameof(SelectedEffectTable3),
                     nameof(SelectedEffectTable4), nameof(SelectedEffectTable5), nameof(SelectedEffectTable6)
                 })
            OnPropertyChanged(property);
        if (result.Errors.Count > 0) MsgBox.Show(string.Join(Environment.NewLine, result.Errors), "Custom Items");
    }

    private IReadOnlyList<KeyValuePair<int, string>> GetOptions(Param param)
    {
        IEnumerable<KeyValuePair<int, string>> names = _defaultNames.TryGetValue(param, out var defaults)
            ? defaults
            : Enumerable.Empty<KeyValuePair<int, string>>();
        var options = names.Concat(_catalogs[param].Select(entry =>
                new KeyValuePair<int, string>(unchecked((int)entry.Id), entry.Name)))
            .GroupBy(row => row.Key).Select(group => group.First())
            .OrderBy(row => unchecked((uint)row.Key)).ToList();
        bool isTable = param is Param.MagicTableParam
            or Param.AttachEffectTableParam
            or Param.SwordArtsTableParam;

        options.Insert(0, new KeyValuePair<int, string>(-1, "None"));
        options.Insert(0, new KeyValuePair<int, string>(
            -2, isTable ? "Default Table" : "Default Pool Roll"));

        return options;
    }

    private void UpdateItemsList()
    {
        Items = new ObservableCollection<Item>(_allItems
            .Where(item => item.CategoryName == SelectedCategory)
            .OrderBy(item => unchecked((uint)item.Id)));
        SelectedItem = Items.FirstOrDefault(item => SelectedItem != null &&
                                                    item.SourceParam == SelectedItem.SourceParam &&
                                                    item.Id == SelectedItem.Id) ?? Items.FirstOrDefault();
    }

    private void ApplyFilter()
    {
        string search = SearchText.Trim();
        Items = new ObservableCollection<Item>(_allItems
            .Where(item => item.CategoryName == SelectedCategory &&
                           (item.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            item.Id.ToString().Contains(search)))
            .OrderBy(item => unchecked((uint)item.Id)));
        SelectedItem = Items.FirstOrDefault(item => SelectedItem != null &&
                                                    item.SourceParam == SelectedItem.SourceParam &&
                                                    item.Id == SelectedItem.Id) ?? Items.FirstOrDefault();
    }

    private void ConfigureSpawnSlots(bool keepSelection)
    {
        var slots = ShowWeaponOptions
            ? Enumerable.Range(0, 6).Select(slot => new KeyValuePair<int, string>(slot, $"Slot {slot + 1}"))
            : SelectedItem?.SourceParam == Param.EquipParamAccessory
                ? new[] { new KeyValuePair<int, string>(21, "Slot 1"), new KeyValuePair<int, string>(22, "Slot 2") }
                : Enumerable.Empty<KeyValuePair<int, string>>();
        AvailableSpawnSlots = new ObservableCollection<KeyValuePair<int, string>>(slots);
        if (!keepSelection || !AvailableSpawnSlots.Any(slot => slot.Key == SelectedSpawnSlot))
            SelectedSpawnSlot = AvailableSpawnSlots.FirstOrDefault().Key;
        OnPropertyChanged(nameof(SelectedSpawnSlot));
    }

    private void ResetOverrides()
    {
        SelectedQuantity = 1;
        SelectedUpgrade = -1;
        SelectedCursed = -1;
        SelectedMutated = -1;
        SelectedSwordArt = -2;
        SelectedSwordArtTable = -2;
        SelectedMagic1 = -2;
        SelectedMagic2 = -2;
        SelectedMagicTable1 = -2;
        SelectedMagicTable2 = -2;
        SelectedEffect1 = -2;
        SelectedEffect2 = -2;
        SelectedEffect3 = -2;
        SelectedEffectTable1 = -2;
        SelectedEffectTable2 = -2;
        SelectedEffectTable3 = -2;
        SelectedEffectTable4 = -2;
        SelectedEffectTable5 = -2;
        SelectedEffectTable6 = -2;
        SelectedSpawnBehaviour = SpawnBehaviour.DropNewWhenFull;
    }

    private void SpawnItem()
    {
        _spawnItem(new ItemSpawnRequest
        {
            Item = SelectedItem,
            Quantity = ShowQuantityOptions ? SelectedQuantity : 1,
            PreferredSlot = SelectedSpawnSlot,
            Behaviour = SelectedSpawnBehaviour,
            Reinforcement = SelectedUpgrade,
            Cursed = SelectedCursed,
            Mutated = SelectedMutated,
            SwordArt = SelectedSwordArt,
            SwordArtTable = SelectedSwordArtTable,
            Magic1 = SelectedMagic1,
            Magic2 = SelectedMagic2,
            MagicTable1 = SelectedMagicTable1,
            MagicTable2 = SelectedMagicTable2,
            Effect1 = SelectedEffect1,
            Effect2 = SelectedEffect2,
            Effect3 = SelectedEffect3,
            EffectTable1 = SelectedEffectTable1,
            EffectTable2 = SelectedEffectTable2,
            EffectTable3 = SelectedEffectTable3,
            EffectTable4 = SelectedEffectTable4,
            EffectTable5 = SelectedEffectTable5,
            EffectTable6 = SelectedEffectTable6
        });
    }

    #endregion
}