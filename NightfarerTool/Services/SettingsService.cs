// 

using System;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Utilities;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services;

public class SettingsService(IMemoryService memoryService) : ISettingsService
{
    public void ToggleStutterFix(bool isEnabled) =>
        memoryService.Write(memoryService.Read<nint>(Offsets.UserInputManager.Base) + Offsets.UserInputManager.SteamInputEnum,
            isEnabled);

    public void ToggleDisableAchievements(bool isEnabled)
    {
        var isAwardAchievementsEnabledFlag = memoryService.FollowPointers(Offsets.CSTrophy.Base, [
            Offsets.CSTrophy.CSTrophyPlatformImp_forSteam,
            Offsets.CSTrophy.IsAwardAchievementEnabled
        ], false);
        memoryService.Write(isAwardAchievementsEnabledFlag, isEnabled);
    }

    public void ToggleNoLogo(bool isEnabled) =>
        memoryService.WriteBytes(Offsets.Patches.NoLogo, isEnabled ? [0x90, 0x90] : [0x74, 0x57]);

    private byte? _originalMusicVolume = SettingsManager.Default.HasOriginalMusicVolume
        ? SettingsManager.Default.OriginalMusicVolume
        : null;

    public void ToggleMuteMusic(bool isMuteMusicEnabled)
    {
        var optionsPtr =
            memoryService.Read<nint>(memoryService.Read<nint>(Offsets.GameDataMan.Base) + Offsets.GameDataMan.Options);
        var musicPtr = optionsPtr + (int)Offsets.GameDataMan.OptionsOffsets.Music;

        if (isMuteMusicEnabled)
        {
            if (!SettingsManager.Default.HasOriginalMusicVolume)
            {
                _originalMusicVolume = memoryService.Read<byte>(musicPtr);
                SettingsManager.Default.OriginalMusicVolume = _originalMusicVolume.Value;
                SettingsManager.Default.HasOriginalMusicVolume = true;
                SettingsManager.Default.Save();
            }

            memoryService.Write(musicPtr, (byte)0);
        }
        else
        {
            memoryService.Write(musicPtr, SettingsManager.Default.OriginalMusicVolume);
            SettingsManager.Default.HasOriginalMusicVolume = false;
            SettingsManager.Default.Save();
        }
    }
    
    public void ToggleQuitMessage(bool isEnabled) =>
        memoryService.WriteBytes(Patches.NoQuitMessage, isEnabled ? [0xE9, 0x1E, 0x01, 0x00, 0x00, 0x90] : [0x0F, 0x85, 0x1D, 0x01, 0x00, 0x00]);
    
}