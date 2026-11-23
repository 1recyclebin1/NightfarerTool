// 

namespace NightfarerTool.Interfaces;

public interface IUtilityService
{
    void Quitout();
    void EndExpedition();
    void ToggleNoClip(bool isEnabled, bool isKeyboardHookDisabled);
    void WriteNoClipSpeed(float speedMultiplier);
    float GetSpeed();
    void SetSpeed(float speed);
    void ToggleFreeCam(bool isEnabled);
    void TogglePlayerMovementForFreeCam(bool isEnabled);
    void MoveCamToPlayer();
    void MovePlayerToCam();
    void ToggleFreezeWorld(bool isEnabled);
    void ToggleDrawHitbox(bool isEnabled);
    void ToggleDrawRagdolls(bool isEnabled);
    void ToggleDrawLowHit(bool isEnabled);
    void ToggleDrawHighHit(bool isEnabled);
    void SetColDrawMode(int val);
    void SetMapGeometryVisible(bool isVisible);
    void PatchDebugFont();
    void TogglePlayerSound(bool isEnabled);
    void ToggleHideChr(bool isEnabled);
    void ToggleHideMap(bool isEnabled);
    void ToggleNoclipKeyboardHook(bool isEnabled);
    void ToggleDrawPoiseBars(bool isDrawPoiseBarsEnabled);
    void SetFps(int fps);
    int GetFps();
    void ToggleRain(bool isEnabled);
    bool IsToggleRainEnabled();
}