// 

namespace NightfarerTool.Interfaces;

public interface IDlcService
{
    void CheckDlc();
    public bool IsPreOrderGestureAvailable { get; }
    public bool IsDlcAvailable { get; }
}