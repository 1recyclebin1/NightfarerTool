using NightfarerTool.Enums;
using NightfarerTool.Services;

namespace NightfarerTool.Interfaces;

public interface IMultiplayerGuardService
{
    void ResetSession();
    bool TryToEnableCheats();
    bool CanEnableCheats { get; }
    bool InstallMatchmakingHooks();
    void RefreshSession();
    void UninstallMatchmakingHooks();
    bool IsCheckingFriendship { get; }
}
