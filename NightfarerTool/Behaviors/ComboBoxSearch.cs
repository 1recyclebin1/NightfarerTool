using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

namespace NightfarerTool.Behaviors;

public static class ComboBoxSearch
{
    #region Attached Properties

    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(ComboBoxSearch), new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject obj) => (bool)obj.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject obj, bool value) => obj.SetValue(IsEnabledProperty, value);

    public static readonly DependencyProperty QueryProperty = DependencyProperty.RegisterAttached(
        "Query", typeof(string), typeof(ComboBoxSearch), new PropertyMetadata("", OnQueryChanged));

    public static string GetQuery(DependencyObject obj) => (string)obj.GetValue(QueryProperty);
    public static void SetQuery(DependencyObject obj, string value) => obj.SetValue(QueryProperty, value);

    private static readonly DependencyProperty StateProperty = DependencyProperty.RegisterAttached(
        "State", typeof(SearchState), typeof(ComboBoxSearch));

    #endregion

    #region Private Methods

    private static void OnIsEnabledChanged(DependencyObject obj, DependencyPropertyChangedEventArgs args)
    {
        if (!(obj is ComboBox comboBox)) return;
        if ((bool)args.NewValue)
        {
            var state = new SearchState(comboBox);
            comboBox.SetValue(StateProperty, state);
            state.Attach();
        }
        else
        {
            ((SearchState)comboBox.GetValue(StateProperty))?.Detach();
            comboBox.ClearValue(StateProperty);
        }
    }

    private static void OnQueryChanged(DependencyObject obj, DependencyPropertyChangedEventArgs args) =>
        ((SearchState)obj.GetValue(StateProperty))?.Refresh();

    #endregion

    #region Per Dropdown State

    private sealed class SearchState
    {
        private readonly ComboBox _comboBox;
        private readonly DependencyPropertyDescriptor _sourceDescriptor =
            DependencyPropertyDescriptor.FromProperty(ItemsControl.ItemsSourceProperty, typeof(ComboBox));
        private IEnumerable _source;
        private INotifyCollectionChanged _observableSource;
        private ListCollectionView _view;
        private readonly Dictionary<object, (object Value, string Name, string Id)> _searchEntries = new();
        private string _query = "";
        private object _selectedItem;
        private object _selectedValue;
        private TextBox _searchBox;
        private bool _watching;
        private bool _updating;

        public SearchState(ComboBox comboBox) => _comboBox = comboBox;

        public void Attach()
        {
            _comboBox.Loaded += OnLoaded;
            _comboBox.Unloaded += OnUnloaded;
            StartWatching();
        }

        public void Detach()
        {
            _comboBox.Loaded -= OnLoaded;
            _comboBox.Unloaded -= OnUnloaded;
            StopWatching();
        }

        private void OnLoaded(object sender, RoutedEventArgs args) => StartWatching();
        private void OnUnloaded(object sender, RoutedEventArgs args) => StopWatching();

        private void StartWatching()
        {
            if (_watching) return;
            _watching = true;
            _comboBox.SelectionChanged += OnSelectionChanged;
            _comboBox.DropDownOpened += OnOpened;
            _comboBox.DropDownClosed += OnClosed;
            _sourceDescriptor.AddValueChanged(_comboBox, OnSourceChanged);
            _selectedItem = _comboBox.SelectedItem;
            _selectedValue = _comboBox.SelectedValue;
            RebuildView(_comboBox.ItemsSource);
        }

        private void StopWatching()
        {
            if (!_watching) return;
            _watching = false;
            _sourceDescriptor.RemoveValueChanged(_comboBox, OnSourceChanged);
            _comboBox.SelectionChanged -= OnSelectionChanged;
            _comboBox.DropDownOpened -= OnOpened;
            _comboBox.DropDownClosed -= OnClosed;
            if (_observableSource != null) _observableSource.CollectionChanged -= OnCollectionChanged;
            if (_searchBox != null) _searchBox.PreviewKeyDown -= OnSearchKeyDown;
            _searchBox = null;
            _comboBox.SetCurrentValue(ItemsControl.ItemsSourceProperty, _source);
            _view = null;
            _searchEntries.Clear();
            _observableSource = null;
            _comboBox.SetCurrentValue(QueryProperty, "");
        }

        private void OnSourceChanged(object sender, EventArgs args)
        {
            if (_updating || ReferenceEquals(_comboBox.ItemsSource, _view)) return;
            RebuildView(_comboBox.ItemsSource);
        }

        private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs args) => RebuildView(_source);

        private void RebuildView(IEnumerable source)
        {
            if (_observableSource != null) _observableSource.CollectionChanged -= OnCollectionChanged;
            _source = source;
            _observableSource = source as INotifyCollectionChanged;
            if (_observableSource != null) _observableSource.CollectionChanged += OnCollectionChanged;

            var items = source?.Cast<object>().ToList() ?? new List<object>();
            var textPath = TextSearch.GetTextPath(_comboBox);
            if (string.IsNullOrEmpty(textPath)) textPath = _comboBox.DisplayMemberPath;
            var valuePath = _comboBox.SelectedValuePath;

            _searchEntries.Clear();
            foreach (var item in items)
            {
                if (item == null) continue;
                var value = ReadValue(item, valuePath);
                _searchEntries[item] = (
                    value,
                    Convert.ToString(ReadValue(item, textPath), CultureInfo.InvariantCulture) ?? "",
                    Convert.ToString(value, CultureInfo.InvariantCulture) ?? "");
            }

            _query = (GetQuery(_comboBox) ?? "").Trim();
            var selected = items.FirstOrDefault(item => Equals(item, _selectedItem)) ??
                items.FirstOrDefault(item => item != null && _selectedValue != null &&
                    Equals(_searchEntries[item].Value, _selectedValue)) ??
                items.FirstOrDefault(item => item != null && Equals(_searchEntries[item].Value, -2));
            _selectedItem = selected;
            _view = new ListCollectionView(items) { Filter = Matches };
            _updating = true;
            try
            {
                _comboBox.SetCurrentValue(ItemsControl.ItemsSourceProperty, _view);
                if (selected != null) _comboBox.SetCurrentValue(Selector.SelectedItemProperty, selected);
            }
            finally
            {
                _updating = false;
            }
        }

        public void Refresh()
        {
            _query = (GetQuery(_comboBox) ?? "").Trim();
            if (_watching && !_updating) _view?.Refresh();
        }

        private bool Matches(object item)
        {
            if (_query.Length == 0 || Equals(item, _selectedItem)) return true;
            return item != null && _searchEntries.TryGetValue(item, out var entry) &&
                (entry.Value is -2 or -1 || MatchesQuery(entry.Name, entry.Id));
        }

        private bool MatchesQuery(object item) =>
            _query.Length == 0 ||
            (item != null && _searchEntries.TryGetValue(item, out var entry) &&
                MatchesQuery(entry.Name, entry.Id));

        private bool MatchesQuery(string name, string id) =>
            name.IndexOf(_query, StringComparison.OrdinalIgnoreCase) >= 0 ||
            id.IndexOf(_query, StringComparison.OrdinalIgnoreCase) >= 0;

        private static object ReadValue(object item, string path)
        {
            if (string.IsNullOrEmpty(path)) return item;
            foreach (string part in path.Split('.'))
            {
                if (item == null) return null;
                item = TypeDescriptor.GetProperties(item)[part]?.GetValue(item);
            }
            return item;
        }

        private void OnSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (_updating || args.AddedItems.Count == 0) return;
            _selectedItem = _comboBox.SelectedItem;
            _selectedValue = ReadValue(_selectedItem, _comboBox.SelectedValuePath);
            if (!string.IsNullOrWhiteSpace(GetQuery(_comboBox)))
                _comboBox.Dispatcher.BeginInvoke(DispatcherPriority.DataBind, new Action(Refresh));
        }

        private void OnOpened(object sender, EventArgs args)
        {
            _comboBox.ApplyTemplate();
            var searchBox = _comboBox.Template.FindName("PART_SearchBox", _comboBox) as TextBox;
            if (_searchBox != null) _searchBox.PreviewKeyDown -= OnSearchKeyDown;
            _searchBox = searchBox;
            if (_searchBox == null) return;
            _searchBox.PreviewKeyDown += OnSearchKeyDown;
            _comboBox.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (!_comboBox.IsDropDownOpen || _searchBox == null) return;
                _searchBox.Focus();
                _searchBox.SelectAll();
            }));
        }

        private void OnClosed(object sender, EventArgs args) => _comboBox.SetCurrentValue(QueryProperty, "");

        private void OnSearchKeyDown(object sender, KeyEventArgs args)
        {
            if (args.Key == Key.Escape)
            {
                _comboBox.IsDropDownOpen = false;
                _comboBox.Focus();
                args.Handled = true;
            }
            else if (args.Key == Key.Enter)
            {
                var match = _view?.Cast<object>().FirstOrDefault(MatchesQuery);
                if (match != null) _comboBox.SetCurrentValue(Selector.SelectedItemProperty, match);
                _comboBox.IsDropDownOpen = false;
                _comboBox.Focus();
                args.Handled = true;
            }
            else if (args.Key == Key.Down)
            {
                _comboBox.Focus();
                args.Handled = true;
            }
        }
    }

    #endregion
}
