using System.Windows.Input;
using NightfarerTool.ViewModels;

namespace NightfarerTool.Views.Tabs;

public partial class AdvancedTab
{
    public AdvancedTab(AdvancedViewModel advancedViewModel)
    {
        InitializeComponent();
        DataContext = advancedViewModel;
    }
}