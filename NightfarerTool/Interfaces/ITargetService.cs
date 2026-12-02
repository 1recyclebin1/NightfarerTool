// 

using System;
using System.Numerics;
using NightfarerTool.Models;

namespace NightfarerTool.Interfaces;

public interface ITargetService
{
    void ToggleTargetHook(bool isEnabled);
    nint GetTargetChrIns();
    void SetHp(int hp);
    int GetCurrentHp();
    int GetMaxHp();
    float GetCurrentPoise();
    float GetMaxPoise();
    float GetPoiseTimer();
    Vector3 GetLocalCoords();
    float GetSpeed();
    void SetSpeed(float speed);
    void ToggleTargetAi(bool isDisableTargetAiEnabled);
    bool IsAiDisabled();
    void ToggleNoAttack(bool isNoAttackEnabled);
    bool IsNoAttackEnabled();
    void ToggleNoMove(bool isNoMoveEnabled);
    bool IsNoMoveEnabled();
    void ForceAct(int forceAct);
    int GetLastAct();
    int GetForceAct();
    void ToggleRepeatAct(bool isRepeatActEnabled);
    bool IsTargetRepeating();
    int GetCurrentAnimation();
    void ToggleTargetingView(bool isTargetingViewEnabled);
    bool IsTargetViewEnabled();
    void ToggleTargetNoDamage(bool isNoDamageEnabled);
    bool IsNoDamageEnabled();
    void ToggleNoStagger(bool isEnabled);
    void ToggleDisableAllExceptTarget(bool isEnabled);
    int GetNpcThinkParamId();
    ResistanceData GetAllResistances();
    bool[] GetImmunities();
    float[] GetDefenses();
    float GetDist();
    uint GetEntityId();
    int GetNpcChrId();
    uint GetNpcParamId();
    void ToggleLockHp(bool isLockHpEnabled);
    nint GetAiThinkPtr();
    void SetDrawCritView(bool enabled);
    void SetDrawBackstabView(bool enabled);
    void SetDrawNavigationPath(bool enabled);
    void SetDrawSkeleton(bool enabled);
    bool IsDrawCritViewEnabled();
    bool IsDrawBackstabViewEnabled();
    bool IsDrawNavigationPathEnabled();
    bool IsDrawSkeletonEnabled();

}