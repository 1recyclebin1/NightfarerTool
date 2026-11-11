// 

using System.Numerics;
using NightfarerTool.Enums;
using NightfarerTool.Models;

namespace NightfarerTool.Interfaces;

public interface IPlayerService
{
    MapLocation GetMapLocation();
    Vector3 GetPlayerPos();
    void SetPlayerPos(Vector3 pos);
    void SavePos(int index);
    bool RestorePos(int index, out bool requiresLoading);
    bool MoveToPositionNearby(Position position, bool snapToGround = false);
    void MoveToPosition(Position targetPosition);
    bool? TryGetSteamFriend(ulong steamId);
    nint GetPlayerIns();
    uint GetBlockId();
    void SetHp(int hp);
    int GetCurrentHp();
    int GetMaxHp();
    void SetFullHp();
    void SetFullFp();
    void SetRfbs();
    void SetFp(int fp);
    int GetCurrentFp();
    int GetMaxFp();
    void SetSp(int sp);
    int GetCurrentSp();
    float GetSpeed();
    void SetSpeed(float speed);
    void ToggleInfinitePoise(bool isInfinitePoiseEnabled);
    void ToggleDebugFlag(int offset, bool isEnabled, bool needsReminder = false);
    void ToggleNoDeath(bool isNoDeathEnabled);
    void ToggleNoDamage(bool isNoDamageEnabled);
    void ToggleNoHit(bool isNoHitEnabled);
    void ToggleLockHp(bool isEnabled);
    void ToggleNoRuneLoss(bool isNoRuneLossEnabled);
    void GiveRunes(nint runes);
    void GiveMurks(nint murks);
    void GiveSovereignSigils(nint sigils);
    int GetRuneLevel();
    Stats GetStats();
    void SetStat(int offset, int newValue);
    long GetHandle();
    void ToggleNoGravity(bool isEnabled);
    int GetCurrentAnimation();
    void ToggleNoRoll(bool isEnabled);
    void SetRuneLevel(int level);
    float GetCurrentSkillTimer();
    void SetCurrentSkillTimer(float skillTimer);
    float GetMaxSkillTimer();
    float GetCurrentUltimateTimer();
    void SetCurrentUltimateTimer(float ultTimer);
    float GetMaxUltimateTimer();
    void NoSkillCooldown(bool isNoSkillCooldownEnabled);
    void NoUltimateCooldown(bool isNoUltimateCooldownEnabled);
    Heroes.HeroId GetHeroId();
    void ChangeHero(Heroes.HeroId hero, Heroes.Outfit outfit);
    void ChangeCharaInit(uint charaInitParamId);
    Ingredient[] GetMixcraftIngredients();
    void SetMixcraftIngredient(int slot, Ingredient ingredient);
    void SetMixcraftCocktail(Cocktail cocktail);
    void UninstallPlayerUpdateHooks();
}