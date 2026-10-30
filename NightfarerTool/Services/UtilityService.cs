using System;
using System.Numerics;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Utilities;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services
{
    public class UtilityService(
        IMemoryService memoryService,
        HookManager hookManager,
        IPlayerService playerService,
        IActionRequestService actionRequestService)
        : IUtilityService
    {
        public const float DefaultNoClipSpeedScale = 0.2f;

        public void Quitout() =>
            memoryService.Write(memoryService.Read<nint>(Offsets.GameMan.Base) + Offsets.GameMan.ShouldQuitout,
                (byte)1);
        
        public void EndExpedition() =>
            memoryService.Write(memoryService.Read<nint>(Offsets.GameMan.Base) + Offsets.GameMan.EndExpedition,
                (byte)1);


        public void ToggleNoClip(bool isNoClipEnabled, bool isKeyboardHookDisabled)
        {
            var inAirTimerCode = CodeCaveOffsets.Base + CodeCaveOffsets.InAirTimer;
            var kbCode = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.Kb;
            var triggersCode = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.Triggers;
            var updateCoordsCode = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.UpdateCoords;


            if (isNoClipEnabled)
            {
                WriteInAirTimer(inAirTimerCode);
                if (!isKeyboardHookDisabled) WriteKbCode(kbCode);
                WriteTriggerCode(triggersCode);
                WriteUpdateCoords(updateCoordsCode);
                actionRequestService.ToggleNoJump(true);

                hookManager.InstallHook(inAirTimerCode, Offsets.Hooks.InAirTimer, new byte[]
                    { 0xF3, 0x0F, 0x11, 0x43, 0x18 });
                if (!isKeyboardHookDisabled)
                {
                    hookManager.InstallHook(kbCode, Offsets.Hooks.NoClipKb, new byte[]
                        { 0xF6, 0x84, 0x08, 0xE8, 0x07, 0x00, 0x00, 0x80 });
                }

                hookManager.InstallHook(triggersCode, Offsets.Hooks.NoClipTriggers, new byte[]
                    { 0x0F, 0xB6, 0x44, 0x24, 0x36 });
                hookManager.InstallHook(updateCoordsCode, Offsets.Hooks.UpdateCoords, new byte[]
                    { 0x0F, 0x11, 0x43, 0x70, 0xC7, 0x43, 0x7C, 0x00, 0x00, 0x80, 0x3F });
            }
            else
            {
                hookManager.UninstallHook(inAirTimerCode);
                hookManager.UninstallHook(kbCode);
                hookManager.UninstallHook(triggersCode);
                hookManager.UninstallHook(updateCoordsCode);
                actionRequestService.ToggleNoJump(false);

                playerService.ToggleNoGravity(false);
            }
        }

        private void WriteInAirTimer(nint inAirTimerCode)
        {
            var codeBytes = AsmLoader.GetAsmBytes(AsmScript.NoClip_InAirTimer);
            var bytes = BitConverter.GetBytes(Offsets.WorldChrMan.Base);
            Array.Copy(bytes, 0, codeBytes, 0x1 + 2, 8);

            AsmHelper.WriteImmediateDwords(codeBytes, new[] { (Offsets.WorldChrMan.PlayerIns, 0xB + 3) });

            AsmHelper.WriteJumpOffsets(codeBytes, new[]
            {
                (Offsets.Hooks.InAirTimer, 5, inAirTimerCode + 0x28, 0x28 + 1),
            });
            memoryService.WriteBytes(inAirTimerCode, codeBytes);
        }

        private void WriteKbCode(nint kbCode)
        {
            var codeBytes = AsmLoader.GetAsmBytes(AsmScript.NoClip_Keyboard);
            var zDirection = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.ZDirection;

            AsmHelper.WriteRelativeOffsets(codeBytes, new[]
            {
                (kbCode + 0x10, zDirection, 7, 0x10 + 2),
                (kbCode + 0x29, zDirection, 7, 0x29 + 2),
                (kbCode + 0x34, Offsets.Hooks.NoClipKb + 0x8, 5, 0x34 + 1),
                (kbCode + 0x41, Offsets.Hooks.NoClipKb + 0x8, 5, 0x41 + 1),
            });

            memoryService.WriteBytes(kbCode, codeBytes);
        }

        private void WriteTriggerCode(nint triggersCode)
        {
            var codeBytes = AsmLoader.GetAsmBytes(AsmScript.NoClip_Triggers);
            var zDirection = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.ZDirection;
            AsmHelper.WriteRelativeOffsets(codeBytes, new[]
            {
                (triggersCode + 0x7, zDirection, 7, 0x7 + 2),
                (triggersCode + 0x1C, zDirection, 7, 0x1C + 2),
                (triggersCode + 0x2D, Offsets.Hooks.NoClipTriggers + 0x5, 5, 0x2D + 1),
            });
            memoryService.WriteBytes(triggersCode, codeBytes);
        }

        private void WriteUpdateCoords(nint updateCoordsCode)
        {
            var codeBytes = AsmLoader.GetAsmBytes(AsmScript.NoClip_UpdateCoords);
            var zDirection = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.ZDirection;
            var speedScale = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.SpeedScale;

            AsmHelper.WriteImmediateDwords(codeBytes, new[] { (Offsets.WorldChrMan.PlayerIns, 0xF + 3) });

            AsmHelper.WriteRelativeOffsets(codeBytes, new[]
            {
                (updateCoordsCode + 0x8, Offsets.WorldChrMan.Base, 7, 0x8 + 3),
                (updateCoordsCode + 0x43, Offsets.Functions.ChrInsByHandle, 5, 0x43 + 1),
                (updateCoordsCode + 0x7F, Offsets.FD4PadManager.Base, 7, 0x7F + 3),
                (updateCoordsCode + 0x98, Offsets.Functions.GetMovement, 5, 0x98 + 1),
                (updateCoordsCode + 0xAA, Offsets.Functions.GetMovement, 5, 0xAA + 1),
                (updateCoordsCode + 0xBC, Offsets.Functions.GetMovement, 5, 0xBC + 1),
                (updateCoordsCode + 0xCE, Offsets.Functions.GetMovement, 5, 0xCE + 1),
                (updateCoordsCode + 0xF7, Offsets.FieldArea.Base, 7, 0xF7 + 3),
                (updateCoordsCode + 0x113, Offsets.Functions.MatrixVectorProduct, 5, 0x113 + 1),
                (updateCoordsCode + 0x132, speedScale, 9, 0x132 + 5),
                (updateCoordsCode + 0x148, zDirection, 6, 0x148 + 2),
                (updateCoordsCode + 0x172, zDirection, 7, 0x172 + 2),
                (updateCoordsCode + 0x1AA, Offsets.Hooks.UpdateCoords + 0xB, 5, 0x1AA + 1)
            });
            memoryService.WriteBytes(updateCoordsCode, codeBytes);
        }

        public void ToggleNoclipKeyboardHook(bool isEnabled)
        {
            var kbCode = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.Kb;
            if (!isEnabled)
            {
                WriteKbCode(kbCode);
                hookManager.InstallHook(kbCode, Offsets.Hooks.NoClipKb, new byte[]
                    { 0xF6, 0x84, 0x08, 0xE8, 0x07, 0x00, 0x00, 0x80 });
            }
            else
            {
                hookManager.UninstallHook(kbCode);
            }
        }

        public void ToggleDrawPoiseBars(bool isEnabled)
        {
            var worldChrManDbg = memoryService.Read<nint>(Offsets.WorldChrManDbg.Base);
            memoryService.Write(worldChrManDbg + Offsets.WorldChrManDbg.PoiseBarsFlag, isEnabled);
        }

        public void SetFps(int fps) => memoryService.Write(Offsets.Patches.FpsCap + 0x3, 1f / fps);

        public int GetFps() =>
            (int)Math.Round(1f / memoryService.Read<float>(Offsets.Patches.FpsCap + 0x3));

        private void WriteJumpIntercept(nint jumpInterceptCode)
        {
            var bytes = AsmLoader.GetAsmBytes(AsmScript.NoClip_JumpHook);
            memoryService.WriteBytes(jumpInterceptCode, bytes);
        }

        public void WriteNoClipSpeed(float speedMultiplier)
        {
            var speedScale = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.SpeedScale;
            memoryService.Write(speedScale, DefaultNoClipSpeedScale * speedMultiplier);
        }

        public float GetSpeed() =>
            memoryService.Read<float>(memoryService.Read<nint>(Offsets.CSFlipperImp.Base) +
                                      Offsets.CSFlipperImp.GameSpeed);

        public void SetSpeed(float speed) =>
            memoryService.Write(memoryService.Read<nint>(Offsets.CSFlipperImp.Base) + Offsets.CSFlipperImp.GameSpeed,
                speed);

        public void ToggleFreeCam(bool isEnabled)
        {
            var patchLoc = Offsets.Patches.EnableFreeCam;
            var camMode = memoryService.FollowPointers(Offsets.FieldArea.Base,
                [Offsets.FieldArea.GameRend, Offsets.FieldArea.CamMode], false);
            if (isEnabled)
            {
                memoryService.WriteBytes(patchLoc, [0xB0, 0x01, 0xC3]);
                memoryService.Write(camMode, (byte)1);
            }
            else
            {
                memoryService.WriteBytes(patchLoc, [0xEB, 0x88, 0xCC]);
                memoryService.Write(camMode, (byte)0);
            }
        }

        public void TogglePlayerMovementForFreeCam(bool isEnabled)
        {
            var camMode = memoryService.FollowPointers(Offsets.FieldArea.Base,
                [Offsets.FieldArea.GameRend, Offsets.FieldArea.CamMode], false);
            memoryService.Write(camMode, isEnabled ? (byte)3 : (byte)1);
        }

        public void MoveCamToPlayer()
        {
            var playerLoc = playerService.GetPlayerPos();

            playerLoc.Y += 2.5f;
            memoryService.Write(GetDbgCamCoordsPtr(), playerLoc);
        }

        public void MovePlayerToCam()
        {
            var cameraLoc = memoryService.Read<Vector3>(GetDbgCamCoordsPtr());
            {
                playerService.SetPlayerPos(cameraLoc);
            }
        }

        public void ToggleFreezeWorld(bool isEnabled) =>
            memoryService.WriteBytes(Offsets.Patches.IsWorldPaused, isEnabled ? [0x0F, 0x85] : [0x0F, 0x84]);

        public void ToggleDrawHitbox(bool isDrawHitboxEnabled) =>
            memoryService.Write(memoryService.Read<nint>(Offsets.DamageManager.Base) + Offsets.DamageManager.HitboxView,
                isDrawHitboxEnabled);

        public void ToggleDrawRagdolls(bool isEnabled) =>
            memoryService.Write(Offsets.WorldHitMan.Base + Offsets.WorldHitMan.Ragdoll, isEnabled);

        public void ToggleDrawLowHit(bool isEnabled)
        {
            memoryService.Write(Offsets.WorldHitMan.Base + Offsets.WorldHitMan.LowHit, isEnabled);
            memoryService.Write(Offsets.GroupMask.Base + (int)Offsets.GroupMask.GroupMasks.ShouldShowGeom,
                isEnabled ? (byte)0 : (byte)1);
            memoryService.Write(Offsets.GroupMask.Base + (int)Offsets.GroupMask.GroupMasks.ShouldShowMap,
                isEnabled ? (byte)0 : (byte)1);
        }

        public void ToggleDrawHighHit(bool isEnabled)
        {
            memoryService.Write(Offsets.WorldHitMan.Base + Offsets.WorldHitMan.HighHit, isEnabled);
            memoryService.Write(Offsets.GroupMask.Base + (int)Offsets.GroupMask.GroupMasks.ShouldShowGeom,
                isEnabled ? (byte)0 : (byte)1);
            memoryService.Write(Offsets.GroupMask.Base + (int)Offsets.GroupMask.GroupMasks.ShouldShowMap,
                isEnabled ? (byte)0 : (byte)1);
        }

        public void ToggleFullShopLineup(bool isEnabled) =>
            memoryService.WriteBytes(Offsets.Patches.GetShopEvent,
                isEnabled ? [0xB0, 0x01, 0xC3, 0x90, 0x90, 0x90] : [0x40, 0x53, 0x48, 0x83, 0xEC, 0x40]);

        public void SetColDrawMode(int val) =>
            memoryService.Write(Offsets.WorldHitMan.Base + Offsets.WorldHitMan.Mode, (byte)val);

        public void PatchDebugFont() => memoryService.Write(Offsets.Patches.DebugFont, (byte)0xC3);

        public void TogglePlayerSound(bool isEnabled) =>
            memoryService.Write(Offsets.Patches.PlayerSound, isEnabled ? (byte)0x75 : (byte)0x74);


        public void ToggleHideChr(bool isEnabled) =>
            memoryService.Write(Offsets.GroupMask.Base + (int)Offsets.GroupMask.GroupMasks.ShouldShowChrs,
                isEnabled ? (byte)0 : (byte)1);

        public void ToggleHideMap(bool isEnabled)
        {
            memoryService.Write(Offsets.GroupMask.Base + (int)Offsets.GroupMask.GroupMasks.ShouldShowGeom,
                isEnabled ? (byte)0 : (byte)1);
            memoryService.Write(Offsets.GroupMask.Base + (int)Offsets.GroupMask.GroupMasks.ShouldShowMap,
                isEnabled ? (byte)0 : (byte)1);
            memoryService.Write(Offsets.GroupMask.Base + (int)Offsets.GroupMask.GroupMasks.ShouldShowMap2,
                isEnabled ? (byte)0 : (byte)1);
        }
        
        public void ToggleRain(bool isEnabled)
        {
            memoryService.Write(Patches.ToggleRain,
                isEnabled ? (byte)1 : (byte)0);
        }

        public bool IsToggleRainEnabled () => memoryService.Read<byte>(Patches.ToggleRain) == 1;
        



        private nint GetDbgCamCoordsPtr() =>
            memoryService.FollowPointers(Offsets.FieldArea.Base,
                [Offsets.FieldArea.GameRend, Offsets.FieldArea.CSDebugCam, Offsets.FieldArea.CamCoords], false);
    }
    
}