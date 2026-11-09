// 

namespace NightfarerTool.Interfaces;

public interface IEnemyService
{
    void ToggleNoDeath(bool isEnabled);
    void ToggleNoDamage(bool isEnabled);
    void ToggleNoHit(bool isEnabled);
    void ToggleNoAttack(bool isEnabled);
    void ToggleNoMove(bool isEnabled);
    void ToggleDisableAi(bool isEnabled);
    void ToggleTargetingView(bool isEnabled);
    void ToggleReducedTargetingView(bool isTargetingViewEnabled);
    void SetTargetViewMaxDist(float reducedTargetViewDistance);
    void ForceActSequence(int[] actSequence, int npcThinkParamId);
    void UnhookForceAct();
    void ToggleDrawNavigationRoute(bool isDrawNavigationRouteEnabled);
    void ToggleDeloadAll(bool isEnabled);
}