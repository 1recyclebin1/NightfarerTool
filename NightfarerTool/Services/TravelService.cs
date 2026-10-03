using System;
using System.Threading;
using NightfarerTool.Enums;
using NightfarerTool.Interfaces;
using NightfarerTool.Memory;
using NightfarerTool.Models;
using NightfarerTool.Utilities;
using static NightfarerTool.Memory.Offsets;

namespace NightfarerTool.Services
{
    public class TravelService(IMemoryService memoryService, HookManager hookManager) : ITravelService
    {
        public void Warp(Grace grace)
        {
            var bytes = AsmLoader.GetAsmBytes(AsmScript.GraceWarp);
            AsmHelper.WriteAbsoluteAddresses(bytes, new[]
            {
                (Offsets.WorldChrMan.Base, 0x0 + 2),
                ((nint)grace.GraceEntityId, 0x12 + 2),
                (Offsets.Functions.GraceWarp, 0x20 + 2)
            });

            memoryService.AllocateAndExecute(bytes);
        }

        public void WarpToBlockId(Position position)
        {
            int area = (int)(position.BlockId >> 24) & 0xFF;
            int block = (int)(position.BlockId >> 16) & 0xFF;
            int map = (int)(position.BlockId >> 8) & 0xFF;
            int altNo = (int)position.BlockId & 0xFF;

            var bytes = AsmLoader.GetAsmBytes(AsmScript.WarpToBlock);
            AsmHelper.WriteAbsoluteAddress(bytes, Offsets.Functions.WarpToBlock, 0x16 + 2);
            AsmHelper.WriteImmediateDwords(bytes, new[]
            {
                (area, 0x0 + 1),
                (block, 0x5 + 1),
                (map, 0xA + 2),
                (altNo, 0x10 + 2),
            });

            memoryService.AllocateAndExecute(bytes);

            HookWarpCoordWrites(position);
        }
        
        private void HookWarpCoordWrites(Position position)
        {
            int angleOffsetInStruct = 0xAB0;

            var coordHook = Offsets.Hooks.WarpCoordWrite;
            var angleHook = Offsets.Hooks.WarpAngleWrite;

            var targetCoords = CodeCaveOffsets.Base + CodeCaveOffsets.WarpCoords;
            var targetAngle = CodeCaveOffsets.Base + CodeCaveOffsets.Angle;
            var warpCode = CodeCaveOffsets.Base + CodeCaveOffsets.WarpCode;
            var angleCode = CodeCaveOffsets.Base + CodeCaveOffsets.AngleCode;
            memoryService.Write(targetCoords, position.Coords);
            memoryService.Write(targetCoords + 0xC, 1f);
            memoryService.Write(targetAngle + 0x4, position.Angle);

            var bytes = AsmLoader.GetAsmBytes(AsmScript.WarpCoordWrite);
            AsmHelper.WriteRelativeOffsets(bytes, new[]
            {
                (warpCode, targetCoords, 7, 0x0 + 3),
                (warpCode + 0xE, coordHook + 7, 5, 0xE + 1)
            });
            memoryService.WriteBytes(warpCode, bytes);

            AsmHelper.WriteRelativeOffsets(bytes, new[]
            {
                (angleCode, targetAngle, 7, 0x0 + 3),
                (angleCode + 0xE, angleHook + 7, 5, 0xE + 1)
            });
            memoryService.WriteBytes(angleCode, bytes);
            memoryService.Write(angleCode + 0x7 + 3, angleOffsetInStruct);

            hookManager.InstallHook(warpCode, coordHook, [0x0F, 0x11, 0x80, 0xA0, 0x0A, 0x00, 0x00]);
            hookManager.InstallHook(angleCode, angleHook, [0x0F, 0x11, 0x80, 0xB0, 0x0A, 0x00, 0x00]);

            var isFadedPtr = memoryService.Read<nint>(Offsets.MenuMan.Base) + Offsets.MenuMan.IsFading;
            var fadeBit = (byte)Offsets.MenuMan.FadeBitFlags.IsFadeScreen;

            WaitForCondition(() => memoryService.IsBitSet(isFadedPtr, fadeBit));
            WaitForCondition(() => !memoryService.IsBitSet(isFadedPtr, fadeBit));

            hookManager.UninstallHook(warpCode);
            hookManager.UninstallHook(angleCode);
        }

        private void WaitForCondition(Func<bool> condition, int timeoutMs = 10000, int pollMs = 50)
        {
            int start = Environment.TickCount;
            while (!condition() && Environment.TickCount < start + timeoutMs)
            {
                Thread.Sleep(pollMs);
            }
        }
    }
}