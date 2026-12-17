using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.ViewModels;

namespace NightfarerTool.Utilities;

public class OptionPersistenceManager
{
    private readonly List<(string Key, Func<bool> Get, Action<bool> Set)> _options;
    private readonly HashSet<string> _trackedKeys;
    private bool _isRestoring;

    public OptionPersistenceManager(
        PlayerViewModel player,
        EnemyViewModel enemy,
        UtilityViewModel utility,
        EventViewModel ev,
        ItemViewModel item,
        IStateService stateService)
    {
        _options =
        [
            ("Player.NoDeath", () => player.IsNoDeathEnabled, v => player.IsNoDeathEnabled = v),
            ("Player.NoDamage", () => player.IsNoDamageEnabled, v => player.IsNoDamageEnabled = v),
            ("Player.NoHit", () => player.IsNoHitEnabled, v => player.IsNoHitEnabled = v),
            ("Player.InfStamina", () => player.IsInfiniteStaminaEnabled, v => player.IsInfiniteStaminaEnabled = v),
            ("Player.InfConsumables", () => player.IsInfiniteConsumablesEnabled, v => player.IsInfiniteConsumablesEnabled = v),
            ("Player.InfFp", () => player.IsInfiniteFpEnabled, v => player.IsInfiniteFpEnabled = v),
            ("Player.OneShot", () => player.IsOneShotEnabled, v => player.IsOneShotEnabled = v),
            ("Player.InfPoise", () => player.IsInfinitePoiseEnabled, v => player.IsInfinitePoiseEnabled = v),
            ("Player.Silent", () => player.IsSilentEnabled, v => player.IsSilentEnabled = v),
            ("Player.Hidden", () => player.IsHiddenEnabled, v => player.IsHiddenEnabled = v),
            ("Player.RfbsOnLoad", () => player.IsSetRfbsOnLoadEnabled, v => player.IsSetRfbsOnLoadEnabled = v),
            ("Player.NoRuneLoss", () => player.IsNoRuneLossEnabled, v => player.IsNoRuneLossEnabled = v),
            ("Player.Hot", () => player.IsHotEnabled, v => player.IsHotEnabled = v),
            ("Player.FpRegen", () => player.IsFpRegenEnabled, v => player.IsFpRegenEnabled = v),
            ("Player.NoSkillCd", () => player.IsNoSkillCooldownEnabled, v => player.IsNoSkillCooldownEnabled = v),
            ("Player.NoUltCd", () => player.IsNoUltimateCooldownEnabled, v => player.IsNoUltimateCooldownEnabled = v),

            ("Enemy.NoDeath", () => enemy.IsNoDeathEnabled, v => enemy.IsNoDeathEnabled = v),
            ("Enemy.NoDamage", () => enemy.IsNoDamageEnabled, v => enemy.IsNoDamageEnabled = v),
            ("Enemy.NoHit", () => enemy.IsNoHitEnabled, v => enemy.IsNoHitEnabled = v),
            ("Enemy.NoAttack", () => enemy.IsNoAttackEnabled, v => enemy.IsNoAttackEnabled = v),
            ("Enemy.NoMove", () => enemy.IsNoMoveEnabled, v => enemy.IsNoMoveEnabled = v),
            ("Enemy.DisableAi", () => enemy.IsDisableAiEnabled, v => enemy.IsDisableAiEnabled = v),

            ("Utility.DrawHitbox", () => utility.IsDrawHitboxEnabled, v => utility.IsDrawHitboxEnabled = v),
            ("Utility.DrawPoiseBars", () => utility.IsDrawPoiseBarsEnabled, v => utility.IsDrawPoiseBarsEnabled = v),
            ("Utility.DrawPlayerSound", () => utility.IsDrawPlayerSoundEnabled, v => utility.IsDrawPlayerSoundEnabled = v),
            ("Utility.DrawRagdolls", () => utility.IsDrawRagdollsEnabled, v => utility.IsDrawRagdollsEnabled = v),
            ("Utility.DrawLowHit", () => utility.IsDrawLowHitEnabled, v => utility.IsDrawLowHitEnabled = v),
            ("Utility.DrawHighHit", () => utility.IsDrawHighHitEnabled, v => utility.IsDrawHighHitEnabled = v),
            ("Utility.HideCharacters", () => utility.IsHideCharactersEnabled, v => utility.IsHideCharactersEnabled = v),
            ("Utility.HideMap", () => utility.IsHideMapEnabled, v => utility.IsHideMapEnabled = v),

            ("Event.DrawEvents", () => ev.IsDrawEventsEnabled, v => ev.IsDrawEventsEnabled = v),
            ("Event.DisableEvents", () => ev.IsDisableEventsEnabled, v => ev.IsDisableEventsEnabled = v),
            ("Event.UnlockEverdarks", () => ev.IsUnlockEverdarksEnabled, v => ev.IsUnlockEverdarksEnabled = v),
            ("Event.InstantBossFight", () => ev.IsInstantBossFightEnabled, v => ev.IsInstantBossFightEnabled = v),
            ("Event.BossRespawnMenu", () => ev.IsBossRespawnMenuEnabled, v => ev.IsBossRespawnMenuEnabled = v),
            ("Event.IgnoreSelfRevives", () => ev.IsIgnoreSelfRevivesEnabled, v => ev.IsIgnoreSelfRevivesEnabled = v),
            ("Event.DisableRunRewards", () => ev.IsDisableRunRewardsEnabled, v => ev.IsDisableRunRewardsEnabled = v),

            ("Item.AutoSpawn", () => item.AutoSpawnEnabled, v => item.AutoSpawnEnabled = v),
        ];

        _trackedKeys = new HashSet<string>(_options.Select(o => o.Key));

        INotifyPropertyChanged[] viewModels = [player, enemy, utility, ev, item];
        foreach (var vm in viewModels)
            vm.PropertyChanged += OnViewModelPropertyChanged;

        stateService.Subscribe(State.AppStart, RestoreSavedOptions);
    }

    public void SaveCurrentOptions()
    {
        if (!SettingsManager.Default.RememberSelectedOptions) return;

        var enabledKeys = _options.Where(o => o.Get()).Select(o => o.Key);
        SettingsManager.Default.SavedSelectedOptions = string.Join(",", enabledKeys);
        SettingsManager.Default.Save();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_isRestoring || !SettingsManager.Default.RememberSelectedOptions) return;
        SaveCurrentOptions();
    }

    private void RestoreSavedOptions()
    {
        if (!SettingsManager.Default.RememberSelectedOptions) return;

        var raw = SettingsManager.Default.SavedSelectedOptions;
        if (string.IsNullOrEmpty(raw)) return;

        var saved = new HashSet<string>(raw.Split([','], StringSplitOptions.RemoveEmptyEntries));
        _isRestoring = true;
        try
        {
            foreach (var (key, _, set) in _options)
            {
                if (saved.Contains(key) && _trackedKeys.Contains(key))
                    set(true);
            }
        }
        finally
        {
            _isRestoring = false;
        }
    }
}
