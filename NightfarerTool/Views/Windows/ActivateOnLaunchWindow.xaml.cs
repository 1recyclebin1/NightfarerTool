using NightfarerTool.ViewModels;

namespace NightfarerTool.Views.Windows;

public partial class ActivateOnLaunchWindow
{
    public ActivateOnLaunchWindow(ActivateOnLaunchViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}