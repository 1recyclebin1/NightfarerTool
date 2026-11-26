// 

using NightfarerTool.Interfaces;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services;

public class SettingsService(IMemoryService memoryService) : ISettingsService
{
    public void ToggleNoLogo(bool isEnabled) =>
        memoryService.WriteBytes(Patches.NoLogo, isEnabled ? [0x90, 0x90] : [0x74, 0x57]);

    public void ToggleQuitMessage(bool isEnabled) =>
        memoryService.WriteBytes(Patches.NoQuitMessage, isEnabled ? [0xE9, 0x1E, 0x01, 0x00, 0x00, 0x90] : [0x0F, 0x85, 0x1D, 0x01, 0x00, 0x00]);
    
}