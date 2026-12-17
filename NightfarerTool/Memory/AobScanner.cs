using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using NightfarerTool.Interfaces;
using static NightfarerTool.Memory.Offsets;
#if DEBUG
using System.Diagnostics;
#endif

namespace NightfarerTool.Memory
{
    public class AobScanner(IMemoryService memoryService)
    {
        private const int HistogramSampleStep = 16;

        private byte[]? _module;
        private nint _moduleBase;

        private readonly List<Request> _requests = new();

        private readonly byte[] _bitmap = new byte[65536 / 8];
        private readonly List<Request>?[] _pairBuckets = new List<Request>[65536];

        private readonly List<Request>?[] _singleBuckets = new List<Request>[256];
        private bool _hasSingleFallback;

        private readonly Dictionary<string, nint> _savedAddresses = new();
        private readonly long[] _pairHistogram = new long[65536];
        private long _histogramSamples;
        private bool _histogramBuilt;

        private static readonly string BackupPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "NightfarerTool",
            "backup_addresses.txt");

        private sealed class Request(int id, string? name, Pattern pattern, Action<nint> setter)
        {
            public int Id { get; } = id;
            public string? Name { get; } = name;
            public Pattern Pattern { get; } = pattern;
            public Action<nint> Setter { get; } = setter;
            public int[] NonWildcardIndices { get; } = BuildNonWildcardIndices(pattern);
            public int AnchorOffset;
            public long AnchorFrequency = -1;
            public bool IsSingle;

            private static int[] BuildNonWildcardIndices(Pattern p)
            {
                var len = p.Bytes.Length;
                var list = new List<int>(len);
                for (var j = 0; j < len; j++)
                    if (IsConcrete(p.Mask, j, len))
                        list.Add(j);
                return list.ToArray();
            }
        }

        private static bool IsConcrete(string mask, int j, int len)
            => j < len && (j >= mask.Length || mask[j] != '?');

        public void LoadModule()
        {
            _moduleBase = memoryService.BaseAddress;
            _module = memoryService.ReadBytes(_moduleBase, memoryService.ModuleMemorySize);
        }
      
        
        public void QueueFallbackPatterns()
        {
            Queue(nameof(Pattern.WorldChrMan), Pattern.WorldChrMan, addr => Offsets.WorldChrMan.Base = addr);
            Queue(nameof(Pattern.FieldArea), Pattern.FieldArea, addr => Offsets.FieldArea.Base = addr);
            Queue(nameof(Pattern.LuaEventMan), Pattern.LuaEventMan, addr => Offsets.LuaEventMan.Base = addr);
            Queue(nameof(Pattern.VirtualMemFlag), Pattern.VirtualMemFlag, addr => Offsets.VirtualMemFlag.Base = addr);
            Queue(nameof(Pattern.DamageManager), Pattern.DamageManager, addr => Offsets.DamageManager.Base = addr);
            Queue(nameof(Pattern.MenuMan), Pattern.MenuMan, addr => Offsets.MenuMan.Base = addr);
            Queue(nameof(Pattern.TargetView), Pattern.TargetView, addr => Offsets.TargetView.Base = addr);
            Queue(nameof(Pattern.GameMan), Pattern.GameMan, addr => Offsets.GameMan.Base = addr);
            Queue(nameof(Pattern.WorldHitMan), Pattern.WorldHitMan, addr => Offsets.WorldHitMan.Base = addr);
            Queue(nameof(Pattern.WorldChrManDbg), Pattern.WorldChrManDbg, addr => Offsets.WorldChrManDbg.Base = addr);
            Queue(nameof(Pattern.ChrDbgFlags), Pattern.ChrDbgFlags, addr => Offsets.ChrDbgFlags.Base = addr);
            Queue(nameof(Pattern.GameDataMan), Pattern.GameDataMan, addr => Offsets.GameDataMan.Base = addr);
            Queue(nameof(Pattern.CsDlcImp), Pattern.CsDlcImp, addr => Offsets.CsDlcImp.Base = addr);
            Queue(nameof(Pattern.MapItemManImpl), Pattern.MapItemManImpl, addr => Offsets.MapItemManImpl.Base = addr);
            Queue(nameof(Pattern.FD4PadManager), Pattern.FD4PadManager, addr => Offsets.FD4PadManager.Base = addr);
            Queue(nameof(Pattern.CSEmkSystem), Pattern.CSEmkSystem, addr => Offsets.CSEmkSystem.Base = addr);
            Queue(nameof(Pattern.WorldAreaTimeImpl), Pattern.WorldAreaTimeImpl,
                addr => Offsets.WorldAreaTimeImpl.Base = addr);
            Queue(nameof(Pattern.GroupMask), Pattern.GroupMask, addr => Offsets.GroupMask.Base = addr);
            Queue(nameof(Pattern.CSFlipperImp), Pattern.CSFlipperImp, addr => Offsets.CSFlipperImp.Base = addr);
            Queue(nameof(Pattern.CSDbgEvent), Pattern.CSDbgEvent, addr => Offsets.CSDbgEvent.Base = addr);
            Queue(nameof(Pattern.UserInputManager), Pattern.UserInputManager,
                addr => Offsets.UserInputManager.Base = addr);
            Queue(nameof(Pattern.CSTrophy), Pattern.CSTrophy, addr => Offsets.CSTrophy.Base = addr);
            Queue(nameof(Pattern.SoloParamRepositoryImp), Pattern.SoloParamRepositoryImp,
                addr => Offsets.SoloParamRepositoryImp.Base = addr);
            Queue(nameof(Pattern.MsgRepository), Pattern.MsgRepository, addr => Offsets.MsgRepository.Base = addr);
            Queue(nameof(Pattern.DrawPathing), Pattern.DrawPathing, addr => Offsets.DrawPathing.Base = addr);
            Queue(nameof(Pattern.WorldAiManagerImp), Pattern.WorldAiManagerImp,
                addr => Offsets.WorldAiManagerImp.Base = addr);
            Queue(nameof(Pattern.CSSound), Pattern.CSSound, addr => Offsets.CSSound.Base = addr);
            Queue(nameof(Pattern.CSHavokMan), Pattern.CSHavokMan, addr => Offsets.CSHavokMan.Base = addr);
            Queue(nameof(Pattern.GxRenderer), Pattern.GxRenderer, addr => Offsets.GxRenderer.Base = addr);

            Queue(nameof(Pattern.SetEvent), Pattern.SetEvent, addr => Offsets.Functions.SetEvent = addr);
            Queue(nameof(Pattern.SetSpEffect), Pattern.SetSpEffect, addr => Offsets.Functions.SetSpEffect = addr);
            Queue(nameof(Pattern.GiveRunes), Pattern.GiveRunes, addr => Offsets.Functions.GiveRunes = addr);
            Queue(nameof(Pattern.GiveMurks), Pattern.GiveMurks, addr => Offsets.Functions.GiveMurks = addr);
            Queue(nameof(Pattern.GiveSovereignSigils), Pattern.GiveSovereignSigils,
                addr => Offsets.Functions.GiveSovereignSigils = addr);
            Queue(nameof(Pattern.GetEvent), Pattern.GetEvent, addr => Offsets.Functions.GetEvent = addr);
            Queue(nameof(Pattern.ChrInsByHandle), Pattern.ChrInsByHandle,
                addr => Offsets.Functions.ChrInsByHandle = addr);
            Queue(nameof(Pattern.FindAndRemoveSpEffect), Pattern.FindAndRemoveSpEffect,
                addr => Offsets.Functions.FindAndRemoveSpEffect = addr);
            Queue(nameof(Pattern.EmevdSwitch), Pattern.EmevdSwitch, addr => Offsets.Functions.EmevdSwitch = addr);
            Queue(nameof(Pattern.EmkEventInsCtor), Pattern.EmkEventInsCtor,
                addr => Offsets.Functions.EmkEventInsCtor = addr);
            Queue(nameof(Pattern.GetMovement), Pattern.GetMovement, addr => Offsets.Functions.GetMovement = addr);
            Queue(nameof(Pattern.GetChrInsByEntityId), Pattern.GetChrInsByEntityId,
                addr => Offsets.Functions.GetChrInsByEntityId = addr);
            Queue(nameof(Pattern.NpcEzStateTalkCtor), Pattern.NpcEzStateTalkCtor,
                addr => Offsets.Functions.NpcEzStateTalkCtor = addr);
            Queue(nameof(Pattern.EzStateEnvQueryImplCtor), Pattern.EzStateEnvQueryImplCtor,
                addr => Offsets.Functions.EzStateEnvQueryImplCtor = addr);
            Queue(nameof(Pattern.ExternalEventTempCtor), Pattern.ExternalEventTempCtor,
                addr => Offsets.Functions.ExternalEventTempCtor = addr);
            Queue(nameof(Pattern.ExecuteTalkCommand), Pattern.ExecuteTalkCommand,
                addr => Offsets.Functions.ExecuteTalkCommand = addr);
            Queue(nameof(Pattern.LocalToMapCoords), Pattern.LocalToMapCoords,
                addr => Offsets.Functions.LocalToMapCoords = addr);
            Queue(nameof(Pattern.MapToSceneCoords), Pattern.MapToSceneCoords,
                addr => Offsets.Functions.MapToSceneCoords = addr);
            Queue(nameof(Pattern.WarpPlayer), Pattern.WarpPlayer, addr => Offsets.Functions.WarpPlayer = addr);
            Queue(nameof(Pattern.LuaDoString), Pattern.LuaDoString, addr => Offsets.Functions.LuaDoString = addr);
            Queue(nameof(Pattern.LevelUp), Pattern.LevelUp, addr => Offsets.Functions.LevelUp = addr);
            Queue(nameof(Pattern.ChangeHero), Pattern.ChangeHero, addr => Offsets.Functions.ChangeHero = addr);
            Queue(nameof(Pattern.ChangePlayerStats), Pattern.ChangePlayerStats,
                addr => Offsets.Functions.ChangePlayerStats = addr);
            Queue(nameof(Pattern.ReflectChangedPlayerstats), Pattern.ReflectChangedPlayerstats,
                addr => Offsets.Functions.ReflectChangedPlayerstats = addr);
            Queue(nameof(Pattern.AiRequestAttackCooldown), Pattern.AiRequestAttackCooldown,
                addr => Offsets.Functions.AiRequestAttackCooldown = addr);
            Queue(nameof(Pattern.TestFloor), Pattern.TestFloor, addr => Offsets.Functions.TestFloor = addr);
            Queue(nameof(Pattern.GetWeaponSlotItemId), Pattern.GetWeaponSlotItemId,
                addr => Offsets.Functions.GetWeaponSlotItemId = addr);
            Queue(nameof(Pattern.GetInventoryIndexForSlot), Pattern.GetInventoryIndexForSlot,
                addr => Offsets.Functions.GetInventoryIndexForSlot = addr);
            Queue(nameof(Pattern.FindEmptyGoodsSlot), Pattern.FindEmptyGoodsSlot,
                addr => Offsets.Functions.FindEmptyGoodsSlot = addr);
            Queue(nameof(Pattern.DiscardInventoryItem), Pattern.DiscardInventoryItem,
                addr => Offsets.Functions.DiscardInventoryItem = addr);
            Queue(nameof(Pattern.FindGoodsStack), Pattern.FindGoodsStack,
                addr => Offsets.Functions.FindGoodsStack = addr);
            Queue(nameof(Pattern.DropItemOnFloor), Pattern.DropItemOnFloor,
                addr => Offsets.Functions.DropItemOnFloor = addr);
            Queue(nameof(Pattern.AcquireItem), Pattern.AcquireItem, addr => Offsets.Functions.AcquireItem = addr);
            Queue(nameof(Pattern.PopulateItemSlot), Pattern.PopulateItemSlot,
                addr => Offsets.Functions.PopulateItemSlot = addr);
            Queue(nameof(Pattern.InitItemStruct), Pattern.InitItemStruct,
                addr => Offsets.Functions.InitItemStruct = addr);
            Queue(nameof(Pattern.GetCustomWeaponParam), Pattern.GetCustomWeaponParam,
                addr => Offsets.Functions.GetCustomWeaponParam = addr);
            Queue(nameof(Pattern.BuildWeapon), Pattern.BuildWeapon, addr => Offsets.Functions.BuildWeapon = addr);

            Queue(nameof(Pattern.UpdateCoords), Pattern.UpdateCoords, addr => Offsets.Hooks.UpdateCoords = addr);
            Queue(nameof(Pattern.InAirTimer), Pattern.InAirTimer, addr => Offsets.Hooks.InAirTimer = addr);
            Queue(nameof(Pattern.NoClipKb), Pattern.NoClipKb, addr => Offsets.Hooks.NoClipKb = addr);
            Queue(nameof(Pattern.NoClipTriggers), Pattern.NoClipTriggers, addr => Offsets.Hooks.NoClipTriggers = addr);
            Queue(nameof(Pattern.HasSpEffect), Pattern.HasSpEffect, addr => Offsets.Hooks.HasSpEffect = addr);
            Queue(nameof(Pattern.BlueTargetViewHook), Pattern.BlueTargetViewHook,
                addr => Offsets.Hooks.BlueTargetView = addr);
            Queue(nameof(Pattern.LockedTargetPtr), Pattern.LockedTargetPtr,
                addr => Offsets.Hooks.LockedTargetPtr = addr);
            Queue(nameof(Pattern.InfinitePoise), Pattern.InfinitePoise, addr => Offsets.Hooks.InfinitePoise = addr);
            Queue(nameof(Pattern.ShouldUpdateAi), Pattern.ShouldUpdateAi, addr => Offsets.Hooks.ShouldUpdateAi = addr);
            Queue(nameof(Pattern.GetForceActIdx), Pattern.GetForceActIdx, addr => Offsets.Hooks.GetForceActIdx = addr);
            Queue(nameof(Pattern.AttackInfo), Pattern.AttackInfo, addr => Offsets.Hooks.AttackInfo = addr);
            Queue(nameof(Pattern.SetActionRequested), Pattern.SetActionRequested,
                addr => Offsets.Hooks.SetActionRequested = addr);
            Queue(nameof(Pattern.NoGrab), Pattern.NoGrab, addr => Offsets.Hooks.NoGrab = addr);
            Queue(nameof(Pattern.TargetNoStagger), Pattern.TargetNoStagger,
                addr => Offsets.Hooks.TargetNoStagger = addr);
            Queue(nameof(Pattern.EntityLockHp), Pattern.EntityLockHp, addr => Offsets.Hooks.EntityLockHp = addr);
            Queue(nameof(Pattern.PlayerLockHp), Pattern.PlayerLockHp, addr => Offsets.Hooks.PlayerLockHp = addr);
            Queue(nameof(Pattern.DamageApply), Pattern.DamageApply, addr => Offsets.Hooks.DamageApply = addr);
            Queue(nameof(Pattern.PoiseDamageApply), Pattern.PoiseDamageApply,
                addr => Offsets.Hooks.PoiseDamageApply = addr);
            Queue(nameof(Pattern.ProcessNearbyRestore), Pattern.ProcessNearbyRestore,
                addr => Offsets.Hooks.ProcessNearbyRestore = addr);
            Queue(nameof(Pattern.ItemSpawn), Pattern.ItemSpawn, addr => Offsets.Hooks.ItemSpawn = addr);

            Queue(nameof(Pattern.NoLogo), Pattern.NoLogo, addr => Offsets.Patches.NoLogo = addr);
            Queue(nameof(Pattern.NoRuneLossOnDeath), Pattern.NoRuneLossOnDeath,
                addr => Offsets.Patches.NoRuneLossOnDeath = addr);
            Queue(nameof(Pattern.EnableFreeCam), Pattern.EnableFreeCam, addr => Offsets.Patches.EnableFreeCam = addr);
            Queue(nameof(Pattern.CanDrawEvents1), Pattern.CanDrawEvents1,
                addr => Offsets.Patches.CanDrawEvents1 = addr);
            Queue(nameof(Pattern.CanDrawEvents2), Pattern.CanDrawEvents2,
                addr => Offsets.Patches.CanDrawEvents2 = addr);
            Queue(nameof(Pattern.DebugFont), Pattern.DebugFont, addr => Offsets.Patches.DebugFont = addr);
            Queue(nameof(Pattern.PlayerSound), Pattern.PlayerSound, addr => Offsets.Patches.PlayerSound = addr);
            Queue(nameof(Pattern.IsWorldPaused), Pattern.IsWorldPaused, addr => Offsets.Patches.IsWorldPaused = addr);
            Queue(nameof(Pattern.FpsCap), Pattern.FpsCap, addr => Offsets.Patches.FpsCap = addr);
            Queue(nameof(Pattern.ToggleRain), Pattern.ToggleRain, addr => Offsets.Patches.ToggleRain = addr);
            Queue(nameof(Pattern.NoQuitMessage), Pattern.NoQuitMessage, addr => Offsets.Patches.NoQuitMessage = addr);
            Queue(nameof(Pattern.NoSkillCooldown), Pattern.NoSkillCooldown,
                addr => Offsets.Patches.NoSkillCooldown = addr);
            Queue(nameof(Pattern.NoUltimateCooldown), Pattern.NoUltimateCooldown,
                addr => Offsets.Patches.NoUltimateCooldown = addr);
            Queue(nameof(Pattern.UnlockEverdarks), Pattern.UnlockEverdarks,
                addr => Offsets.Patches.UnlockEverdarks = addr);
        }
        
        
        
        public void Queue(string? name, Pattern pattern, Action<nint> setter) =>
            _requests.Add(new Request(_requests.Count, name, pattern, setter));

        private void LoadSavedAddresses()
        {
            _savedAddresses.Clear();
            if (!File.Exists(BackupPath)) return;
            foreach (var line in File.ReadAllLines(BackupPath))
            {
                var parts = line.Split('=');
                if (parts.Length != 2) continue;
                if (long.TryParse(parts[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var val))
                    _savedAddresses[parts[0]] = (nint)val;
            }
        }

        private void WriteSavedAddresses()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(BackupPath)!);
            using var writer = new StreamWriter(BackupPath);
            foreach (var kvp in _savedAddresses)
                writer.WriteLine($"{kvp.Key}={(long)kvp.Value:X}");
        }

        private void BuildHistogram()
        {
            Array.Clear(_pairHistogram, 0, _pairHistogram.Length);
            var buf = _module!;
            var end = buf.Length - 1;
            long samples = 0;
            for (var i = 0; i < end; i += HistogramSampleStep)
            {
                var key = buf[i] | (buf[i + 1] << 8);
                _pairHistogram[key]++;
                samples++;
            }

            _histogramSamples = samples;
            _histogramBuilt = true;
        }
        
        private void AssignAnchors()
        {
            var needHistogram = _requests.Any(r => r.Pattern.AnchorOffset < 0);
#if DEBUG
            needHistogram = true;
#endif
            if (needHistogram) BuildHistogram();

            long[]? singleMarginal = null; 

            foreach (var req in _requests)
            {
                var bytes = req.Pattern.Bytes;
                var hardOffset = req.Pattern.AnchorOffset;

                if (hardOffset >= 0 && hardOffset + 1 < bytes.Length)
                {
                    AssignPair(req, hardOffset);
                    continue;
                }
                
                var mask = req.Pattern.Mask;
                var len = bytes.Length;
                var bestOffset = -1;
                var bestFreq = long.MaxValue;
                for (var j = 0; j + 1 < len; j++)
                {
                    if (!IsConcrete(mask, j, len) || !IsConcrete(mask, j + 1, len)) continue;
                    var freq = _pairHistogram[bytes[j] | (bytes[j + 1] << 8)];
                    if (freq < bestFreq)
                    {
                        bestFreq = freq;
                        bestOffset = j;
                    }
                }

                if (bestOffset >= 0)
                {
                    AssignPair(req, bestOffset);
                }
                else
                {
                    singleMarginal ??= BuildSingleByteMarginal();
                    var bestByteOffset = req.NonWildcardIndices.Length > 0 ? req.NonWildcardIndices[0] : 0;
                    var bestByteFreq = long.MaxValue;
                    foreach (var j in req.NonWildcardIndices)
                    {
                        var freq = singleMarginal[bytes[j]];
                        if (freq < bestByteFreq)
                        {
                            bestByteFreq = freq;
                            bestByteOffset = j;
                        }
                    }

                    req.IsSingle = true;
                    req.AnchorOffset = bestByteOffset;
                    req.AnchorFrequency = bestByteFreq;
                    _hasSingleFallback = true;
                    (_singleBuckets[bytes[bestByteOffset]] ??= new List<Request>()).Add(req);
                }
            }
        }

        private void AssignPair(Request req, int offset)
        {
            var bytes = req.Pattern.Bytes;
            var key = bytes[offset] | (bytes[offset + 1] << 8);
            req.AnchorOffset = offset;
            req.IsSingle = false;
            req.AnchorFrequency = _histogramBuilt ? _pairHistogram[key] : -1;
            _bitmap[key >> 3] |= (byte)(1 << (key & 7));
            (_pairBuckets[key] ??= new List<Request>()).Add(req);
        }
        
        private long[] BuildSingleByteMarginal()
        {
            var marginal = new long[256];
            for (var key = 0; key < _pairHistogram.Length; key++)
                marginal[key & 0xFF] += _pairHistogram[key];
            return marginal;
        }

        public void Run()
        {
            if (_module is null) LoadModule();
            LoadSavedAddresses();
            AssignAnchors();

#if DEBUG
            LogAnchors();
            var scan = Stopwatch.StartNew();
#endif
            var buf = _module!;
            var bufLen = buf.Length;
            var end = bufLen - 1; 
            ref var bufRef = ref buf[0];

            var found = new bool[_requests.Count];
            var remaining = _requests.Count;

            for (var i = 0; i < end && remaining > 0; i++)
            {
                var b0 = Unsafe.Add(ref bufRef, i);
                var key = b0 | (Unsafe.Add(ref bufRef, i + 1) << 8);

                if ((_bitmap[key >> 3] & (1 << (key & 7))) != 0)
                {
                    var bucket = _pairBuckets[key];
                    if (bucket != null)
                    {
                        foreach (var req in bucket)
                        {
                            if (found[req.Id]) continue;
                            var start = i - req.AnchorOffset;
                            if (start < 0) continue;
                            if (!Matches(ref bufRef, bufLen, start, req)) continue;
                            ResolveAndInvoke(req, start);
                            found[req.Id] = true;
                            remaining--;
                        }
                    }
                }

                if (!_hasSingleFallback) continue;
                {
                    var sb = _singleBuckets[b0];
                    if (sb == null) continue;
                    foreach (var req in sb)
                    {
                        if (found[req.Id]) continue;
                        var start = i - req.AnchorOffset;
                        if (start < 0) continue;
                        if (!Matches(ref bufRef, bufLen, start, req)) continue;
                        ResolveAndInvoke(req, start);
                        found[req.Id] = true;
                        remaining--;
                    }
                }
            }

            for (var i = 0; i < _requests.Count; i++)
            {
                if (found[i]) continue;
                var req = _requests[i];
                if (req.Name != null && _savedAddresses.TryGetValue(req.Name, out var saved))
                {
                    req.Setter(saved);
#if DEBUG
                    Console.WriteLine($"[AobScanner] MISS (using saved): {req.Name}");
#endif
                }
                else
                {
                    req.Setter(0);
#if DEBUG
                    Console.WriteLine($"[AobScanner] MISS (no saved): {req.Name}");
#endif
                }
            }

            WriteSavedAddresses();

#if DEBUG
            scan.Stop();
            var foundCount = _requests.Count - remaining;
            Console.WriteLine(
                $"[AobScanner] scan done in {scan.ElapsedMilliseconds} ms ({foundCount}/{_requests.Count} found)");
#endif
        }

        private static bool Matches(ref byte bufRef, int bufLen, int start, Request req)
        {
            var bytes = req.Pattern.Bytes;
            var indices = req.NonWildcardIndices;
            if (start + bytes.Length > bufLen) return false;

            foreach (var j in indices)
            {
                if (Unsafe.Add(ref bufRef, start + j) != bytes[j]) return false;
            }

            return true;
        }

        private void ResolveAndInvoke(Request req, int startIndex)
        {
            var p = req.Pattern;
            var instructionAddress = _moduleBase + startIndex + p.InstructionOffset;

            var final = p.AddressingMode == AddressingMode.Absolute
                ? instructionAddress
                : instructionAddress + ReadInt32(instructionAddress + p.OffsetLocation) + p.InstructionLength;

            if (req.Name != null) _savedAddresses[req.Name] = final;
            req.Setter(final);
        }

        private int ReadInt32(nint address)
        {
            var idx = (int)(address - _moduleBase);
            return Unsafe.ReadUnaligned<int>(ref _module![idx]);
        }

#if DEBUG
        private void LogAnchors()
        {
            double scale = HistogramSampleStep;
            long totalCandidateEst = 0;

            Console.WriteLine($"[AobScanner] --- anchor report ({_requests.Count} patterns, " +
                              $"{_requests.Count(r => r.IsSingle)} single-fallback) ---");
            Console.WriteLine("[AobScanner]   freq(ppm)  count~   combo      off  name");

            foreach (var req in _requests.OrderByDescending(r => r.AnchorFrequency))
            {
                var estCount = (long)(req.AnchorFrequency * scale);
                var ppm = _histogramSamples > 0 ? req.AnchorFrequency / (double)_histogramSamples * 1_000_000 : 0;
                if (req.AnchorFrequency >= 0) totalCandidateEst += estCount;

                if (req.IsSingle)
                {
                    var b = req.Pattern.Bytes[req.AnchorOffset];
                    Console.WriteLine(
                        $"[AobScanner]   {ppm,8:F1}  {estCount,8}  0x{b:X2}(1byte) {req.AnchorOffset,3}   {req.Name}  <-- SINGLE-BYTE FALLBACK");
                    continue;
                }

                var b0 = req.Pattern.Bytes[req.AnchorOffset];
                var b1 = req.Pattern.Bytes[req.AnchorOffset + 1];
                Console.WriteLine(
                    $"[AobScanner]   {ppm,8:F1}  {estCount,8}  0x{b0:X2} 0x{b1:X2}  {req.AnchorOffset,3}   {req.Name}");
            }
        }
#endif
    }
}