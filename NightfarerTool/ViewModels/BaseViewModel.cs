using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using NightfarerTool.Interfaces;
using NightfarerTool.Utilities;

namespace NightfarerTool.ViewModels
{
    public abstract class BaseViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        protected virtual bool AreToggleWritesReady => true;

        protected bool TrySetGuardedProperty(
            ref bool field,
            bool value,
            IMultiplayerGuardService guard,
            bool manual = true,
            [CallerMemberName] string propertyName = null)
        {
            if (value && AreToggleWritesReady && !(manual ? guard.TryToEnableCheats() : guard.CanEnableCheats))
            {
                if (manual)
                {
                    System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        OnPropertyChanged(propertyName);
                    }));
                }

                return false;
            }

            return SetProperty(ref field, value, propertyName);
        }
    }
}