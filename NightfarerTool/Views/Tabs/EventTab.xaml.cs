using NightfarerTool.ViewModels;

namespace NightfarerTool.Views.Tabs
{
    public partial class EventTab
    {
        
        public EventTab(EventViewModel eventViewModel)
        {
            InitializeComponent();
            DataContext = eventViewModel;
        }
    }
}