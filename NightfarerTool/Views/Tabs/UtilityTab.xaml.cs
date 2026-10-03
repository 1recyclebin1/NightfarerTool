using NightfarerTool.ViewModels;

namespace NightfarerTool.Views.Tabs
{
    public partial class UtilityTab
    {
        public UtilityTab(UtilityViewModel utilityViewModel)
        {
            InitializeComponent();
            DataContext = utilityViewModel;
        }
    }
}