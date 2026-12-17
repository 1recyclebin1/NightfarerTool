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
        private readonly FreeCamInputController _freeCamInput = new(memoryService);
        private byte? _savedMotionBlur;

        public void Quitout() =>
            memoryService.Write(memoryService.Read<nint>(GameMan.Base) + GameMan.ShouldQuitout,
                (byte)1);

        public void EndExpedition() =>
            memoryService.Write(memoryService.Read<nint>(GameMan.Base) + GameMan.EndExpedition,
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
                var matrixCode = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.MatrixVectorProduct;
                WriteMatrixVectorProduct(matrixCode);

                hookManager.InstallHook(inAirTimerCode, Hooks.InAirTimer, new byte[]
                    { 0xF3, 0x0F, 0x11, 0x47, 0x18 });
                if (!isKeyboardHookDisabled)
                {
                    hookManager.InstallHook(kbCode, Hooks.NoClipKb, new byte[]
                        { 0xF6, 0x84, 0x0A, 0xE8, 0x07, 0x00, 0x00, 0x80 });
                }

                hookManager.InstallHook(triggersCode, Hooks.NoClipTriggers, new byte[]
                    { 0x0F, 0xB6, 0x44, 0x24, 0x26 });
                hookManager.InstallHook(updateCoordsCode, Hooks.UpdateCoords, new byte[]
                    { 0xF3, 0x0F, 0x11, 0x73, 0x70, 0xF3, 0x0F, 0x11, 0x7B, 0x74 });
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
            var bytes = BitConverter.GetBytes(WorldChrMan.Base);
            Array.Copy(bytes, 0, codeBytes, 0x1 + 2, 8);

            AsmHelper.WriteImmediateDwords(codeBytes, new[] { (WorldChrMan.PlayerIns, 0xB + 3) });

            AsmHelper.WriteJumpOffsets(codeBytes, new[]
            {
                (Hooks.InAirTimer, 5, inAirTimerCode + 0x28, 0x28 + 1),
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
                (kbCode + 0x34, Hooks.NoClipKb + 0x8, 5, 0x34 + 1),
                (kbCode + 0x41, Hooks.NoClipKb + 0x8, 5, 0x41 + 1),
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
                (triggersCode + 0x2D, Hooks.NoClipTriggers + 0x5, 5, 0x2D + 1),
            });
            memoryService.WriteBytes(triggersCode, codeBytes);
        }

        private void WriteUpdateCoords(nint updateCoordsCode)
        {
            var codeBytes = AsmLoader.GetAsmBytes(AsmScript.NoClip_UpdateCoords);
            var zDirection = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.ZDirection;
            var speedScale = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.SpeedScale;
            var matrixCode = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.MatrixVectorProduct;

            AsmHelper.WriteImmediateDwords(codeBytes, new[] { (WorldChrMan.PlayerIns, 0x10 + 3) });

            AsmHelper.WriteRelativeOffsets(codeBytes, new[]
            {
                (updateCoordsCode + 0x9, WorldChrMan.Base, 7, 0x9 + 3),
                (updateCoordsCode + 0x5A, FD4PadManager.Base, 7, 0x5A + 3),
                (updateCoordsCode + 0x78, Functions.GetMovement, 5, 0x78 + 1),
                (updateCoordsCode + 0x8B, Functions.GetMovement, 5, 0x8B + 1),
                (updateCoordsCode + 0xA4, Functions.GetMovement, 5, 0xA4 + 1),
                (updateCoordsCode + 0xB7, Functions.GetMovement, 5, 0xB7 + 1),
                (updateCoordsCode + 0xD2, FieldArea.Base, 7, 0xD2 + 3),
                (updateCoordsCode + 0xEB, matrixCode, 5, 0xEB + 1),
                (updateCoordsCode + 0xF9, speedScale, 8, 0xF9 + 4),
                (updateCoordsCode + 0x10B, zDirection, 6, 0x10B + 2),
                (updateCoordsCode + 0x132, zDirection, 7, 0x132 + 2),
                (updateCoordsCode + 0x18D, Hooks.UpdateCoords + 0xA, 5, 0x18D + 1)
            });
            memoryService.WriteBytes(updateCoordsCode, codeBytes);
        }

        private void WriteMatrixVectorProduct(nint matrixCode)
        {
            memoryService.WriteBytes(matrixCode, AsmLoader.GetAsmBytes(AsmScript.MatrixVectorProduct));
        }

        public void ToggleNoclipKeyboardHook(bool isEnabled)
        {
            var kbCode = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.Kb;
            if (!isEnabled)
            {
                WriteKbCode(kbCode);
                hookManager.InstallHook(kbCode, Hooks.NoClipKb, new byte[]
                    { 0xF6, 0x84, 0x0A, 0xE8, 0x07, 0x00, 0x00, 0x80 });
            }
            else
            {
                hookManager.UninstallHook(kbCode);
            }
        }

        public void ToggleDrawPoiseBars(bool isEnabled)
        {
            var worldChrManDbg = memoryService.Read<nint>(WorldChrManDbg.Base);
            memoryService.Write(worldChrManDbg + WorldChrManDbg.PoiseBarsFlag, isEnabled);
        }

        public void SetFps(int fps) => memoryService.Write(Patches.FpsCap + 0x3, 1f / fps);

        public int GetFps() =>
            (int)Math.Round(1f / memoryService.Read<float>(Patches.FpsCap + 0x3));

        

        public void WriteNoClipSpeed(float speedMultiplier)
        {
            var speedScale = CodeCaveOffsets.Base + (int)CodeCaveOffsets.NoClip.SpeedScale;
            memoryService.Write(speedScale, DefaultNoClipSpeedScale * speedMultiplier);
        }

        public float GetSpeed() =>
            memoryService.Read<float>(memoryService.Read<nint>(CSFlipperImp.Base) +
                                      CSFlipperImp.GameSpeed);

        public void SetSpeed(float speed) =>
            memoryService.Write(memoryService.Read<nint>(CSFlipperImp.Base) + CSFlipperImp.GameSpeed,
                speed);

        public void ToggleFreeCam(bool isEnabled)
        {
            var patchLoc = Patches.EnableFreeCam;
            var camMode = memoryService.FollowPointers(FieldArea.Base,
                [FieldArea.GameRend, FieldArea.CamMode], false);
            if (isEnabled)
            {
                memoryService.WriteBytes(patchLoc, [0xB0, 0x01, 0xC3]);
                memoryService.Write(camMode, (byte)1);
                SetFreeCamInputBlock(true);
                _freeCamInput.Start();
            }
            else
            {
                _freeCamInput.Stop();
                SetFreeCamInputBlock(false);
                if (patchLoc > memoryService.BaseAddress)
                    memoryService.WriteBytes(patchLoc, [0xEB, 0x88, 0xCC]);
                if (camMode != 0)
                    memoryService.Write(camMode, (byte)0);
            }
        }

        public void TogglePlayerMovementForFreeCam(bool isEnabled)
        {
            var camMode = memoryService.FollowPointers(FieldArea.Base,
                [FieldArea.GameRend, FieldArea.CamMode], false);
            memoryService.Write(camMode, isEnabled ? (byte)3 : (byte)1);
            SetFreeCamInputBlock(!isEnabled);
        }

        private void SetFreeCamInputBlock(bool block)
        {
            if (Hooks.SetActionRequested > memoryService.BaseAddress &&
                !hookManager.IsHookInstalled(CodeCaveOffsets.Base + CodeCaveOffsets.ActionRequestIntercept))
            {
                memoryService.WriteBytes(Hooks.SetActionRequested,
                    block ? [0x90, 0x90, 0x90, 0x90] : [0x49, 0x89, 0x51, 0x10]);
            }

            if (WorldChrMan.Base > memoryService.BaseAddress)
            {
                var flagsPtr = memoryService.FollowPointers(WorldChrMan.Base,
                    [WorldChrMan.PlayerIns, ChrIns.Flags], false);
                if (flagsPtr != 0)
                    memoryService.SetBitValue(flagsPtr, (int)ChrIns.ChrInsFlags.NoMove, block);
            }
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
            playerService.SetPlayerPos(cameraLoc);
        }

        public void ToggleFreezeWorld(bool isEnabled)
        {
            if (Patches.IsWorldPaused <= memoryService.BaseAddress) return;
            memoryService.WriteBytes(Patches.IsWorldPaused, isEnabled ? [0x0F, 0x85] : [0x0F, 0x84]);

            if (GxRenderer.Base <= memoryService.BaseAddress) return;
            var aaConfig = memoryService.FollowPointers(GxRenderer.Base, [GxRenderer.AaConfig], true);
            if (aaConfig == 0) return;

            memoryService.Write(aaConfig + GxRenderer.DisableTaa, isEnabled);
            if (isEnabled)
            {
                _savedMotionBlur ??= memoryService.Read<byte>(aaConfig + GxRenderer.EnableMotionBlur);
                memoryService.Write(aaConfig + GxRenderer.EnableMotionBlur, (byte)0);
            }
            else if (_savedMotionBlur.HasValue)
            {
                memoryService.Write(aaConfig + GxRenderer.EnableMotionBlur, _savedMotionBlur.Value);
                _savedMotionBlur = null;
            }
        }

        public void ToggleDrawHitbox(bool isDrawHitboxEnabled) =>
            memoryService.Write(memoryService.Read<nint>(DamageManager.Base) + DamageManager.HitboxView,
                isDrawHitboxEnabled);

        public void ToggleDrawRagdolls(bool isEnabled) =>
            memoryService.Write(WorldHitMan.Base + WorldHitMan.Ragdoll, isEnabled);

        public void ToggleDrawLowHit(bool isEnabled) =>
            memoryService.Write(WorldHitMan.Base + WorldHitMan.LowHit, isEnabled);

        public void ToggleDrawHighHit(bool isEnabled) =>
            memoryService.Write(WorldHitMan.Base + WorldHitMan.HighHit, isEnabled);
        
        public void SetMapGeometryVisible(bool isVisible)
        {
            memoryService.Write(GroupMask.Base + (int)GroupMask.GroupMasks.ShouldShowGeom,
                isVisible ? (byte)1 : (byte)0);
            memoryService.Write(GroupMask.Base + (int)GroupMask.GroupMasks.ShouldShowMap,
                isVisible ? (byte)1 : (byte)0);
        }

        public void SetColDrawMode(int val) =>
            memoryService.Write(WorldHitMan.Base + WorldHitMan.Mode, (byte)val);

        public void PatchDebugFont() => memoryService.Write(Patches.DebugFont, (byte)0xC3);

        public void TogglePlayerSound(bool isEnabled) =>
            memoryService.Write(Patches.PlayerSound, isEnabled ? (byte)0x85 : (byte)0x84);


        public void ToggleHideChr(bool isEnabled) =>
            memoryService.Write(GroupMask.Base + (int)GroupMask.GroupMasks.ShouldShowChrs,
                isEnabled ? (byte)0 : (byte)1);

        public void ToggleHideMap(bool isEnabled) =>
            memoryService.Write(GroupMask.Base + (int)GroupMask.GroupMasks.ShouldShowMap2,
                isEnabled ? (byte)0 : (byte)1);

        public void ToggleRain(bool isEnabled) => memoryService.Write(Patches.ToggleRain, isEnabled);

        public bool IsToggleRainEnabled() => memoryService.Read<byte>(Patches.ToggleRain) == 1;


        private nint GetDbgCamCoordsPtr() =>
            memoryService.FollowPointers(FieldArea.Base,
                [FieldArea.GameRend, FieldArea.CSDebugCam, FieldArea.CamCoords], false);
    }
}