using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using NightfarerTool.Core;
using NightfarerTool.GameIds;
using NightfarerTool.Interfaces;
using NightfarerTool.Models;

namespace NightfarerTool.ViewModels
{
    public class GestureSelectionViewModel : BaseViewModel
    {
        private readonly IEzStateService _ezStateService;

        public ObservableCollection<GestureSelectionItem> Gestures { get; }
        public bool IsDlcAvailable { get; }

        public ICommand SelectAllCommand { get; }
        public ICommand SelectNoneCommand { get; }
        public ICommand UnlockSelectedCommand { get; }
        public ICommand UnlockAllCommand { get; }

        public GestureSelectionViewModel(
            IEzStateService ezStateService,
            IEnumerable<int> baseGestureIds,
            bool isDlcAvailable,
            bool preOrderGesture)
        {
            _ezStateService = ezStateService;
            IsDlcAvailable = isDlcAvailable;

            Gestures = new ObservableCollection<GestureSelectionItem>(
                baseGestureIds.Where(id => !GestureNameLookup.IsPreOrderVariant(id))
                    .Select(id => new GestureSelectionItem(id, GestureNameLookup.GetName(id))));

            int rainingId = preOrderGesture ? 140 : 141;
            Gestures.Add(new GestureSelectionItem(rainingId, GestureNameLookup.GetName(rainingId)));
            


            SelectAllCommand = new DelegateCommand(() => SetAll(true));
            SelectNoneCommand = new DelegateCommand(() => SetAll(false));
            UnlockSelectedCommand = new DelegateCommand(UnlockSelected);
            UnlockAllCommand = new DelegateCommand(UnlockAll);
        }

        private void SetAll(bool value)
        {
            foreach (var g in Gestures) g.IsSelected = value;
        }

        private void UnlockSelected()
        {
            foreach (var g in Gestures.Where(g => g.IsSelected))
                _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.AcquireGesture(g.Id));
        }

        private void UnlockAll()
        {
            foreach (var g in Gestures)
                _ezStateService.ExecuteTalkCommand(EzState.TalkCommands.AcquireGesture(g.Id));
        }
    }
}