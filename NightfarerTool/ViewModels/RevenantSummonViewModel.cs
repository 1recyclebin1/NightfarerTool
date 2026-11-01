using System;
using System.Windows.Input;
using NightfarerTool.Core;

namespace NightfarerTool.ViewModels;

public class RevenantSummonViewModel(string name, uint npcParamId) : BaseViewModel
{
    public string Name { get; } = name;
    public uint NpcParamId { get; } = npcParamId;
    public bool _isPresent;

    public bool IsPresent
    {
        get => _isPresent;
        private set
        {
            if (SetProperty(ref _isPresent, value))
                OnPropertyChanged(nameof(HealthText));
        }
    }

    private int _currentHp;

    public int CurrentHp
    {
        get => _currentHp;
        private set
        {
            if (SetProperty(ref _currentHp, value))
                OnPropertyChanged(nameof(HealthText));
        }
    }

    private int _MaxHp;

    public int MaxHp
    {
        get => _MaxHp;
        private set
        {
            if (SetProperty(ref _MaxHp, value))
                OnPropertyChanged(nameof(HealthText));
        }
    }

    public string HealthText => IsPresent && MaxHp > 0
        ? $"HP: {CurrentHp} / {MaxHp} ({CurrentHp * 100.0 / MaxHp:0}%)"
        : "Never was Summoned";

    public void Update(int currentHp, int maxHp)
    {
        CurrentHp = currentHp;
        MaxHp = maxHp;
        IsPresent = true;
    }

    public void Clear()
    {
        IsPresent = false;
        CurrentHp = 0;
        MaxHp = 0;
    }

    public Action<RevenantSummonViewModel> OnHeal { get; set; }

    private ICommand _healCommand;

    public ICommand HealCommand => _healCommand ??= new DelegateCommand(() =>
        OnHeal?.Invoke(this));
}