using NightfarerTool.ViewModels;

namespace NightfarerTool.Views.Tabs;

public partial class EnemyTab
{
    public EnemyTab(EnemyViewModel enemyViewModel)
    {
        InitializeComponent();
        DataContext = enemyViewModel;
    }
}