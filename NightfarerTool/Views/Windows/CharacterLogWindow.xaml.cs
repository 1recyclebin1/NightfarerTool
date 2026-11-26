using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using NightfarerTool.Models;
using NightfarerTool.Utilities;

namespace NightfarerTool.Views.Windows;

public partial class CharacterLogWindow : TopmostWindow
{
    #region Fields

    private bool _autoScroll = true;
    private readonly Window _mainWindow;

    #endregion

    #region Constructor

    public CharacterLogWindow()
    {
        InitializeComponent();
        LogListBox.CommandBindings.Add(new CommandBinding(ApplicationCommands.SelectAll,
            (_, _) => LogListBox.SelectAll()));
        LogListBox.CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy, CopySelectedRows));
        _mainWindow = Application.Current.MainWindow;
        if (_mainWindow != null)
            _mainWindow.Closed += MainWindowClosed;
        Loaded += (_, _) =>
        {
            if (SettingsManager.Default.CharacterLogWindowLeft > 0)
                Left = SettingsManager.Default.CharacterLogWindowLeft;
            if (SettingsManager.Default.CharacterLogWindowTop > 0)
                Top = SettingsManager.Default.CharacterLogWindowTop;
            if (SettingsManager.Default.CharacterLogWindowWidth > 0)
                Width = SettingsManager.Default.CharacterLogWindowWidth;
            if (SettingsManager.Default.CharacterLogWindowHeight > 0)
                Height = SettingsManager.Default.CharacterLogWindowHeight;
            Topmost = SettingsManager.Default.CharacterLogWindowAlwaysOnTop;
        };
    }

    #endregion

    #region Private Methods

    private void CopySelectedRows(object sender, ExecutedRoutedEventArgs e)
    {
        var rows = LogListBox.SelectedItems.Cast<CharacterLogEntry>().Select(entry => string.Join(",", entry.MapId,
            entry.EntityId.ToString(CultureInfo.InvariantCulture),
            entry.NpcParamId.ToString(CultureInfo.InvariantCulture),
            "\"" + entry.NpcParamName.Replace("\"", "\"\"") + "\"")).ToArray();
        if (rows.Length > 0)
            Clipboard.SetText(string.Join(Environment.NewLine, rows));
        e.Handled = true;
    }

    private void CharacterLog_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.OriginalSource is not ScrollViewer scrollViewer)
            return;
        if (e.ExtentHeightChange == 0)
            _autoScroll = e.VerticalOffset >= e.ExtentHeight - e.ViewportHeight - 1;
        if (_autoScroll && e.ExtentHeightChange != 0)
            scrollViewer.ScrollToEnd();
    }

    private void MainWindowClosed(object sender, EventArgs e) => Close();

    #endregion

    #region Window Overrides

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        Rect bounds = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        SettingsManager.Default.CharacterLogWindowLeft = bounds.Left;
        SettingsManager.Default.CharacterLogWindowTop = bounds.Top;
        SettingsManager.Default.CharacterLogWindowWidth = bounds.Width;
        SettingsManager.Default.CharacterLogWindowHeight = bounds.Height;
        SettingsManager.Default.CharacterLogWindowAlwaysOnTop = Topmost;
        SettingsManager.Default.Save();
    }

    protected override void OnClosed(EventArgs e)
    {
        if (_mainWindow != null)
            _mainWindow.Closed -= MainWindowClosed;
        base.OnClosed(e);
    }

    #endregion
}