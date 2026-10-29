namespace NightfarerTool.Interfaces;

public interface IDamageService
{
    void ToggleDamageMultiplier(bool isEnabled, float outgoing, float incoming);
    void SetOutgoingMultiplier(float value);
    void SetIncomingMultiplier(float value);
    void SetPoiseOutgoingMultiplier(float value);
    void SetPoiseIncomingMultiplier(float value);
    void TogglePoiseDamageMultiplier(bool isEnabled, float outgoing, float incoming);
}
