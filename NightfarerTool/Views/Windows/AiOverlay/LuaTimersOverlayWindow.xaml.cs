// 

using System;
using System.Windows;
using NightfarerTool.ViewModels;

namespace NightfarerTool.Views.Windows.AiOverlay;

public partial class LuaTimersOverlayWindow : AiOverlayWindowBase
{
    protected override string SettingsPrefix => "AiOverlayLuaTimers";
    
    public LuaTimersOverlayWindow(AiWindowViewModel viewModel, Action onClosed = null)
        : base(onClosed)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
    
    private void CycleOpacity_Click(object sender, RoutedEventArgs e) => CycleOpacity();
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}