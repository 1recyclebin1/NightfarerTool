using System;
using NightfarerTool.Enums;
using static NightfarerTool.Enums.GameVersion;

namespace NightfarerTool.Memory
{
    public static class Offsets
    {
        private static GameVersion? _version;

        public static GameVersion Version => _version
                                             ?? Version1_3_3;

        public static bool Initialize(string fileVersion, nint moduleBase)
        {
            _version = fileVersion switch
            {
                var v when v.StartsWith("1.1.0.") => Version1_1_0,
                var v when v.StartsWith("1.1.1.") => Version1_1_1,
                var v when v.StartsWith("1.1.2.") => Version1_1_2,
                var v when v.StartsWith("1.1.3.") => Version1_1_3,
                var v when v.StartsWith("1.1.4.") => Version1_1_4,
                var v when v.StartsWith("1.1.5.") => Version1_1_5,
                var v when v.StartsWith("1.2.0.") => Version1_2_0,
                var v when v.StartsWith("1.2.1.") => Version1_2_1,
                var v when v.StartsWith("1.2.2.") => Version1_2_2,
                var v when v.StartsWith("1.2.3.") => Version1_2_3,
                var v when v.StartsWith("1.2.4.") => Version1_2_4,
                var v when v.StartsWith("1.3.0.") => Version1_3_0,
                var v when v.StartsWith("1.3.1.") => Version1_3_1,
                var v when v.StartsWith("1.3.2.") => Version1_3_2,
                var v when v.StartsWith("1.3.3.") => Version1_3_3,
                _ => null
            };

            if (!_version.HasValue) return false;

            InitializeBaseAddresses(moduleBase);
            return true;
        }

        public static class WorldChrMan
        {
            public static nint Base;

            public static int ChrSetPool => Version switch
            {
                _ => 0,
            };

            public enum ChrSetOffsets
            {
                ChrSetEntries = 0x18
            }

            public static int PlayerIns => Version switch
            {
                Version1_1_5 or Version1_3_3 => 0x174e8,
                _ => 0,
            };

            public static int ChrInsByUpdatePrioBegin => Version switch
            {
                Version1_3_3 => 0x17b98,
                _ => 0
            };

            public static int ChrInsByUpdatePrioEnd => Version switch
            {
                Version1_3_3 => 0x17BA0,
                _ => 0
            };

            public static class PlayerInsOffsets
            {
                public const int Handle = 0x8;

                public static int CurrentBlockId => Version switch
                {
                    Version1_3_3 => 0x5E0,
                    _ => 0,
                };

                public static int CurrentMapCoords => Version switch // Local
                {
                    Version1_3_3 => 0x6C0,
                    _ => 0,
                };

                public static int CurrentMapAngle => Version switch
                {
                    Version1_3_3 => 0x6CC,
                    _ => 0,
                };

                public static int ChunkCoords => Version switch
                {
                    Version1_3_3 => 0x80,
                    _ => 0,
                };

                public static readonly int[] NpcParam = [0x5F0, 0x0];

                public static int NoGravity => Version switch
                {
                    Version1_3_3 => 0x1F2, // 0x1EA also works without bit, seems worse tho
                    _ => 0
                };

                public const int NoGravityBit = 1 << 5;
            }
        }

        public static class ChrIns
        {
            public const int Handle = 0x8;
            public const int BlockId = 0x38;
            public const int ModelIns = 0x58;
            public const int ChrCtrl = 0x60;
            public const int NpcParamId = 0x68;
            public const int ChrId = 0x6C;
            public const int TeamType = 0x74;
            public const int CharacterType = 0x70;
            public const int SpecialEffect = 0x190;

            public static int EntityId => Version switch
            {
                Version1_3_3 => 0x214,
                _ => 0,
            };

            public enum SpecialEffectOffsets
            {
                Head = 0x8,
            }

            public enum SpEffectEntry
            {
                ParamData = 0x0,
                Id = 0x8,
                Next = 0x38,
                TimeLeft = 0x4C,
                Duration = 0x50,
            }

            public enum SpEffectParamData
            {
                StateInfo = 0x156,
            }

            public const int Modules = 0x1B8;

            public static int Flags => Version switch
            {
                Version1_3_3 => 0x550,
                _ => 0,
            };

            public enum ChrInsFlags
            {
                SelectedEntity = 1 << 2,
                NoHit = 1 << 3,
                NoAttack = 1 << 4,
                NoMove = 1 << 5,
                // 1 << 6 is a red capsule towards the direction the boss is facing
                //1 << 7 same but white capsule
            }

            public static int ChrManipulator => Version switch
            {
                Version1_3_3 => 0x5A0,
                _ => 0,
            };

            public static class ChrManipulatorOffsets
            {
                public const int ChrType = 0x98;
            };

            public static readonly int[] ChrCtrlFlags = [0xC8, 0x24];
            public static readonly BitFlag DisableAi = new(0x0, 1 << 0);
            public static readonly int[] ChrDataModule = [Modules, 0x0];
            public static readonly int[] ChrTimeActModule = [Modules, 0x18];
            public static readonly int[] ChrResistModule = [Modules, 0x20];
            public static readonly int[] ChrBehaviorModule = [Modules, 0x28];
            public static readonly int[] ChrBehaviorSyncModule = [Modules, 0x30];
            public static readonly int[] ChrAiModule = [Modules, 0x38];
            public static readonly int[] ChrSuperArmorModule = [Modules, 0x40];
            public static readonly int[] PlayerToughnessModule = [Modules, 0x48];
            public static readonly int[] ChrTalkModule = [Modules, 0x50];
            public static readonly int[] ChrEventModule = [Modules, 0x58];
            public static readonly int[] PlayerMagicModule = [Modules, 0x60];
            public static readonly int[] ChrPhysicsModule = [Modules, 0x68];
            public static readonly int[] ChrActionRequestModule = [Modules, 0x80];
            public static readonly int[] ChrThrowModule = [Modules, 0x88];
            public static readonly int[] ChrSkillModule = [Modules, 0x148];
            public static readonly int[] ChrMixcraftMagicModule = [Modules, 0x180]; // Recluse stuff

            public enum ChrDataOffsets
            {
                Health = 0x140,
                MaxHealth = 0x144, // Read Only
                WritableMaxHealth = 0x14C, // Doesn't show Executor's ult, writeable
                Fp = 0x150,
                MaxFp = 0x154, // Read Only
                WriteableMaxFp = 0x158,
                Sp = 0x15c,
                MaxSp = 0x160, // Ready Only
                WriteableMaxSp = 0x164,
            }

            public static readonly int[] InstanceId = [0x28, 0x8];

            public static int ChrDataFlags => Version switch
            {
                Version1_3_3 => 0x189,
                _ => 0,
            };

            [Flags]
            public enum ChrDataBitFlags
            {
                NoDeath = 1 << 2,
                NoDamage = 1 << 3,
            }

            public enum ChrTimeActOffsets
            {
                AnimationId = 0x98,
                // 0x20, 0x70, 0x98 are all good but they keep showing additive 9 and that breaks the animation reading
                // 0xF8 is good but it doesn't read swapping hands and updates slower
            }

            public enum ChrActionRequestOffsets
            {
                AnimationId = 0x98, // seems a lot better
            }

            public enum ChrResistOffsets
            {
                PoisonCurrent = 0x10,
                RotCurrent = 0x14,
                BleedCurrent = 0x18,

                DeathBlightCurrent = 0x1C,
                FrostCurrent = 0x20,
                SleepCurrent = 0x24,

                MadnessCurrent = 0x28,
                PoisonMax = 0x2C,
                RotMax = 0x30,
                BleedMax = 0x34,

                DeathBlightMax = 0x38,
                FrostMax = 0x3C,
                SleepMax = 0x40,
                MadnessMax = 0x44,
            }

            public enum ChrBehaviorOffsets
            {
                AnimSpeed = 0x1818,
                Skeleton = 0x1954,
            }

            public enum ChrSuperArmorOffsets
            {
                CurrentPoise = 0x10,
                MaxPoise = 0x14,
                PoiseTimer = 0x1C,
            }

            public enum ChrPhysicsOffsets
            {
                Orientation = 0x50, // Basically where the player is turning ok
                Coords = 0x70,
                NoGravity = 0x1EA,
                HurtCapsuleRadius = 0x344
            }

            public static class ChrThrowOffsets
            {
                public const int CsThrowNode = 0x10;
                public const int Crit = 0x131;
                public const int Backstab = 0x129;
            }

            public static class ChrSkillOffsets
            {
                public const int CurrentUltimateGauge = 0x14; // float
                public const int MaxUltimateGauge = 0x18; // Writeable, float
                public const int CurrentSkillTimer = 0x24; // 0 = ready, counting = on cooldown
                public const int SkillDuration = 0x28; // Read-Only, base * [+0x2c]
                public const int MaxSkillCooldownMultiplier = 0x2C; // Writeable
            }

            public enum ChrMixcraftMagicOffsets
            {
                Ingredient1 = 0x10,
                Ingredient2 = 0x11,
                Ingredient3 = 0x13,
            }

            public static readonly int[] AiThink = [ChrManipulator, 0xC0];

            public static class AiThinkOffsets
            {
                public const int NpcThinkParamId = 0x28;
                public const int TopGoal = 0x60;
                public const int LuaTimersArray = 0x8c;
                public const int LuaNumbersArray = 0x6cc;
                public const int AnimationRequest = 0xc428;
                public const int TargetingSystem = 0xc480;
                public const int StringIndexedNumbersArray = 0x850;
                public const int Navigation = 0xD9B8;

                public static int SpEffectObserveComp => Version switch
                {
                    Version1_3_3 => 0xDB70,
                    _ => 0,
                };

                public static int AiAttackComp => Version switch
                {
                    Version1_3_3 => 0xDE90,
                    _ => 0,
                };

                public static int Interrupts => Version switch
                {
                    Version1_3_3 => 0xE9B0,
                    _ => 0,
                };

                public static int ForceAct => Version switch
                {
                    Version1_3_3 => 0xE951,
                    _ => 0,
                };

                public static int LastAct => Version switch
                {
                    Version1_3_3 => 0xE952,
                    _ => 0,
                };

                public static class Goal
                {
                    public const int ChildGoal = 0x10;
                    public const int GoalLife = 0x28;
                    public const int SubGoalContainer = 0x30;
                    public const int SubGoalCount = 0x58;
                    public const int InlineParams = 0x60;
                    public const int ExtraParamsBegin = 0x88;
                    public const int ExtraParamsEnd = 0x90;
                    public const int GoalId = 0xA0;
                    public const int GoalScript = 0xA8;
                    public const int TurnTime = 0x150;
                }

                public static class SubGoalContainerOffsets
                {
                    // Pointer chain: *(*(*(SubGoalContainer + 0x08))) -> DequeInternal
                    public const int DequeHandle = 0x08;
                    public const int StartIdx = 0x20;
                    public const int Count = 0x28;
                }

                // DequeInternal structure (after triple deref)
                public static class DequeInternalOffsets
                {
                    public const int BlockMap = 0x08;
                    public const int MapCapacity = 0x10;
                    public const int BlockSize = 2;
                }

                public static class GoalScriptOffsets
                {
                    public const int GoalName = 0x10;
                    public const int GoalNameCapacity = 0x28;
                }

                public static class SpEffectObserve
                {
                    public const int Head = 0x10;
                }

                public static class SpEffectObserveEntry
                {
                    public const int Next = 0x0;
                    public const int Prev = 0x8;
                    public const int Target = 0x18;
                    public const int SpEffectId = 0x1C;
                }

                public static class AttackComp
                {
                    public const int CoolTimeCount = 0x18;
                    public const int CoolTimeList = 0x1C;
                }

                public static class CoolTimeItem
                {
                    public const int AnimationId = 0x0;
                    public const int TimeSinceLastAttack = 0x4;
                    public const int Cooldown = 0x8;
                }

                public static class StringIndexedNumberEntry
                {
                    public const int Value = 0x0;
                    public const int StringIndex = 0xC;
                    public const int Stride = 0x88;
                }
            }

            public enum TargetingSystemOffsets
            {
                DebugDrawFlags = 0x104
            }

            // 1 << 0 Draw current target
            public static readonly BitFlag BlueTargetView = new(0x1, 1 << 3);
            public static readonly BitFlag YellowTargetView = new(0x1, 1 << 4);
            public static readonly BitFlag WhiteLineToPlayer = new(0x1, 1 << 5);

            public static class NavigationOffsets
            {
                public const int State = 0x118;
                public const int DrawPath = 0xD9;
            }

            public static readonly int[] NpcParam = [ChrManipulator, 0xC0, 0x18];
            public static readonly int[] NpcThinkParam = [ChrManipulator, 0xC0, 0x30];

            public enum NpcParamOffsets
            {
                PoisonImmune = 0x64, // seems to be 1:1 with er so lucky me
                RotImmune = 0x68,
                DeathBlightImmune = 0x17C,
                BleedImmune = 0x178,
                FrostImmune = 0x180,
                SleepImmune = 0x184,
                MadnessImmune = 0x188,
                StandardAbsorption = 0x1A4,
                SlashAbsorption = 0x1A8,
                StrikeAbsorption = 0x1AC,
                ThrustAbsorption = 0x1B0,
                MagicAbsorption = 0x1B4,
                FireAbsorption = 0x1B8,
                LightningAbsorption = 0x1BC,
                HolyAbsorption = 0x1C0,
            }
        }

        public static class FieldArea
        {
            public static nint Base;

            public const int GameRend = 0x20;
            public const int CamMode = 0xA4; // 1 for free cam
            public const int CSDebugCam = 0xB0;
            public const int CamCoords = 0x40;


            public static int DrawTiles1 => Version switch
            {
                _ => 0,
            };

            public static int DrawTiles2 => Version switch
            {
                _ => 0,
            };

            public const int WorldInfoOwner = 0;

            public static class WorldInfoOwnerOffsets
            {
                public const int AreaCount = 0;
                public const int AreaArrayBase = 0;

                public static int ShouldDrawMiniMap => Version switch
                {
                    _ => 0,
                };
            }
        }

        public static class FD4PadManager
        {
            public static nint Base;
        }

        public static class DrawPathing
        {
            public static nint Base;
        }

        public static class LuaEventMan
        {
            public static nint Base;
        }

        public static class CSDbgEvent
        {
            public static nint Base;

            public const int DrawEvent = 0x4;
            public const int DisableEvent = 0x28;
        }

        public static class VirtualMemFlag
        {
            public static nint Base;
        }

        public static class CSEmkSystem
        {
            public static nint Base;
        }

        public static class GroupMask
        {
            public static nint Base;

            public enum GroupMasks
            {
                // MasterFlag = 0x0,
                ShouldShowGeom = 0x1,
                Unk02 = 0x02,
                Unk03 = 0x03,
                Unk04 = 0x04,
                ShouldShowMap = 0x05,
                HideSomeAssets = 0x06,
                ShouldShowMap2 = 0x07,
                Unk08 = 0x08,
                ShouldShowChrs = 0x09,
                Unk0A = 0x0A,
                Unk0B = 0xB,
                CharacterGroupGate = 0x0C,
                ShouldShowGrass = 0x0D,
            }
        }

        public static class DamageManager
        {
            public static nint Base;

            public const int HitboxView = 0xA0;
            public const int HitboxView2 = 0xA1;
        }

        public static class WorldHitMan
        {
            public static nint Base;

            public static int LowHit => Version switch
            {
                Version1_3_3 => 0xC,
                _ => 0,
            };

            public static int HighHit => Version switch
            {
                Version1_3_3 => 0xD,
                _ => 0,
            };

            public static int Ragdoll => Version switch
            {
                _ => 0xF,
            };

            public static int Mode => Version switch
            {
                Version1_3_3 => 0x14,
                _ => 0,
            };
        }

        public static class MenuMan
        {
            public static nint Base;

            public const int FlagArray = 0x90;
            public const int IsLoaded = 0x94;

            public static int PopupMenu => Version switch
            {
                Version1_2_0 => 0x78,
                _ => 0x80
            };

            public static int IsFading => Version switch
            {
                _ => 0,
            };

            public const int IsPaused = 0xD1;

            public enum PopupMenuOffsets
            {
                DialogResult = 0x1A0,
            }

            public enum FadeBitFlags
            {
                IsFadeScreen = 1 << 1,
            }
        }

        public static class GameDataMan
        {
            public static nint Base;

            public const int PlayerGameData = 0x8;


            public enum PlayerGameDataOffsets
            {
                Vigor = 0x34,
                Mind = 0x38,
                Endurance = 0x3c,
                Strength = 0x40,
                Dexterity = 0x44,
                Intelligence = 0x48,
                Faith = 0x4c,
                Arcane = 0x50,
                RuneLevel = 0x68,
                Runes = 0x6C,
                Murk = 0xD0,
                RuneMemory = 0x70,
                HeroId = 0xC7,
            }

            public const int Options = 0;

            public enum OptionsOffsets
            {
                Music = 0
            }

            public const int Igt = 0x8; //Uint
        }

        public static class TargetView
        {
            public static nint Base;

            public const int Blue = 0x0;
            public const int Yellow = 0x1;
        }

        public static class GameMan
        {
            public static nint Base;

            public const int ShouldQuitout = 0x10;
            public const int EndExpedition = 0xAF1;

            public const int RequestWarp = 0x10;
            public const int WarpBlockId = 0x14;

            public const int WarpPositionBlockId = 0xAB0;
            public const int WarpPosition = 0xAB4;
            public const int WarpRotation = 0xAC0;
            public const int WarpSpawnId = 0xAD4;
            public const int UseWarpPosition = 0xAD8;
        }

        public static class MapItemManImpl
        {
            public static nint Base;
        }

        public static class WorldAreaTimeImpl
        {
            public static nint Base;
        }

        public static class SoloParamRepositoryImp
        {
            public static nint Base;
        }

        public static class MsgRepository
        {
            public static nint Base;
        }

        public static class UserInputManager
        {
            public static nint Base;

            public const int SteamInputEnum = 0x88B;
        }

        public static class CSTrophy
        {
            public static nint Base;

            public const int CSTrophyPlatformImp_forSteam = 0;
            public const int IsAwardAchievementEnabled = 0;
        }

        public static class CSFlipperImp
        {
            public static nint Base;

            public static int GameSpeed => Version switch
            {
                Version1_3_3 => 0x2D4,
                _ => 0,
            };
        }

        public static class WorldChrManDbg
        {
            public static nint Base;
            public const int PoiseBarsFlag = 0x69;
        }

        public static class ChrDbgFlags
        {
            public static nint Base;
            public const int PlayerNoDeath = 0x0;
            public const int OneShot = 0x1;
            public const int InfiniteGoods = 0x2;
            public const int InfiniteStam = 0x3;
            public const int InfiniteFp = 0x4;
            public const int Hidden = 0x5;
            public const int Silent = 0x6;
            public const int AllNoDeath = 0x7;
            public const int AllNoDamage = 0x8;
            public const int AllNoHit = 0x9;
            public const int AllNoAttack = 0xA;
            public const int AllNoMove = 0xB;
            public const int AllDisableAi = 0xC;
            public const int AllDeload = 0x14; // funny
        }

        public static class CsDlcImp
        {
            public static nint Base;

            public const int ByteFlags = 0x10;

            public enum Flags
            {
                PreOrderGestureCheck = 0x0,
                DlcCheck = 0x1,
            }
        }

        public static class WorldAiManagerImp
        {
            public static nint Base;

            public static readonly int[] LuaState = [0x27A0, 0x0, 0x0, 0xB8, 0x28];
        }

        public static class CSSound
        {
            public static nint Base;
        }

        public static class CSHavokMan
        {
            public static nint Base;
        }

        public static class GxRenderer
        {
            public static nint Base;

            public const int AaConfig = 0x14120;
            public const int DisableTaa = 0x9;
            public const int EnableMotionBlur = 0x20;
        }

        public static class Matchmaking
        {
            public static nint NetworkManager;
            public static nint TeamSessionManager;
            public static nint GameSessionManager;
            public static nint QuickMatchStateGetter;
            public static nint QuickMatchRequestName;
        }

        public static class Hooks
        {
            public static nint UpdateCoords;
            public static nint InAirTimer;
            public static nint NoClipKb;
            public static nint NoClipTriggers;
            public static nint HasSpEffect;
            public static nint BlueTargetView;
            public static nint TargetViewRevenantFilter;
            public static nint LockedTargetPtr;
            public static nint InfinitePoise;
            public static nint ShouldUpdateAi;
            public static nint GetForceActIdx;
            public static nint TargetNoStagger;
            public static nint AttackInfo;
            public static nint SetActionRequested;
            public static nint NoGrab;
            public static nint EntityLockHp;
            public static nint PlayerLockHp;
            public static nint DamageApply;
            public static nint PoiseDamageApply;
            public static nint ProcessNearbyRestore;
            public static nint ItemSpawn;
            public static nint ProcessMultiplayer;
            public static nint RequestQuickMatch;
        }

        public static class Functions
        {
            public static nint SetEvent;
            public static nint SetSpEffect;
            public static nint GiveRunes;
            public static nint GiveMurks;
            public static nint GiveSovereignSigils;
            public static nint ExternalEventTempCtor;
            public static nint ExecuteTalkCommand;
            public static nint GetEvent;
            public static nint ChrInsByHandle;
            public static nint FindAndRemoveSpEffect;
            public static nint EmevdSwitch;
            public static nint EmkEventInsCtor;
            public static nint GetMovement;
            public static nint GetChrInsByEntityId;
            public static nint NpcEzStateTalkCtor;
            public static nint EzStateEnvQueryImplCtor;
            public static nint LocalToMapCoords;
            public static nint MapToSceneCoords;
            public static nint WarpPlayer;
            public static nint LuaDoString;
            public static nint TestFloor;

            public static nint
                LevelUp; // 40 53 48 83 EC 40 89 51 68 44 8B C2 48 8D 54 24 20 < this was the old aob search, useful so keep

            public static nint ChangeHero; // CharaInit stuff
            public static nint ChangePlayerStats; // This only updates level and attributes
            public static nint ReflectChangedPlayerstats; // This tells the game to reflect the changes of the new stats
            public static nint AiRequestAttackCooldown;

            // Item spawn
            public static nint GetWeaponSlotItemId;
            public static nint GetInventoryIndexForSlot;
            public static nint FindEmptyGoodsSlot;
            public static nint DiscardInventoryItem;
            public static nint FindGoodsStack;
            public static nint DropItemOnFloor;
            public static nint AcquireItem;
            public static nint PopulateItemSlot;
            public static nint InitItemStruct;
            public static nint GetCustomWeaponParam;
            public static nint BuildWeapon;
        }

        public static class Patches
        {
            public static nint NoRuneLossOnDeath;
            public static nint EnableFreeCam;
            public static nint CanDrawEvents1;
            public static nint CanDrawEvents2;
            public static nint NoLogo;
            public static nint DebugFont;
            public static nint PlayerSound;
            public static nint IsWorldPaused;
            public static nint FpsCap;
            public static nint ToggleRain;
            public static nint NoQuitMessage;
            public static nint NoSkillCooldown;
            public static nint NoUltimateCooldown;
            public static nint UnlockEverdarks;
        }

        private static void InitializeBaseAddresses(nint moduleBase)
        {
            WorldChrMan.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B04378,
                Version1_2_0 or Version1_2_1 => 0x3B7B3B8,
                Version1_2_2 => 0x3B8E3D8,
                Version1_2_3 or Version1_2_4 => 0x3B9A8D8,
                Version1_3_0 => 0x3C06D88,
                Version1_3_1 => 0x3C0BE28,
                Version1_3_2 or Version1_3_3 => 0x3C0F0A8,
                _ => 0
            };

            FieldArea.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B07678,
                Version1_3_3 => 0x3C123F8,
                _ => 0
            };

            LuaEventMan.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B061E0,
                Version1_3_3 => 0x3c10f60,
                _ => 0
            };

            VirtualMemFlag.Base = moduleBase + Version switch // cs event flag man
            {
                Version1_1_5 => 0x3B06828,
                Version1_3_3 => 0x3c115a8,
                _ => 0
            };

            DamageManager.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B04790,
                Version1_3_3 => 0x3c0f4c0,
                _ => 0
            };

            MenuMan.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B09C58,
                Version1_3_3 => 0x3c149d8,
                _ => 0
            };

            TargetView.Base = moduleBase + Version switch // CS Targeting System Base
            {
                Version1_1_5 => 0x3AFFF85,
                Version1_3_3 => 0x3c0a955,
                _ => 0
            };

            GameMan.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B084E8,
                Version1_3_3 => 0x3c13258,
                _ => 0
            };

            WorldHitMan.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B08DD8,
                Version1_3_3 => 0x3C13B30,
                _ => 0
            };

            WorldChrManDbg.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B04608,
                Version1_3_3 => 0x3C0F338,
                _ => 0
            };

            ChrDbgFlags.Base = moduleBase + Version switch // GlobalDebugFlags
            {
                Version1_1_5 => 0x3B045C4,
                Version1_3_3 => 0x3C0F2F4,
                _ => 0
            };

            GameDataMan.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3AFCEF8,
                Version1_3_3 => 0x3C078D0,
                _ => 0
            };

            CsDlcImp.Base = moduleBase + Version switch // Global CSDlc
            {
                Version1_3_3 => 0x3C2D218,
                _ => 0
            };

            MapItemManImpl.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B05DF8,
                Version1_3_3 => 0x3c10b68,
                _ => 0
            };

            FD4PadManager.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x45FBBD8,
                Version1_3_3 => 0x4707d48,
                _ => 0
            };

            CSEmkSystem.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B05F90,
                Version1_3_3 => 0x3C10D08,
                _ => 0
            };

            WorldAreaTimeImpl.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B07858,
                Version1_3_3 => 0x3c125d8,
                _ => 0
            };

            GroupMask.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x38A8858,
                Version1_3_3 => 0x39a8df0, // ?
                _ => 0
            };

            CSFlipperImp.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x4324CE8,
                Version1_3_3 => 0x442fef8,
                _ => 0
            };

            CSDbgEvent.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B06450,
                Version1_3_3 => 0x3c111d0,
                _ => 0
            };

            UserInputManager.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x45FBD38,
                Version1_3_3 => 0x4707ea8, // might be wrong, check again later
                _ => 0
            };

            CSTrophy.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x4324750,
                Version1_3_3 => 0x442f960,
                _ => 0
            };


            SoloParamRepositoryImp.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B1D7E0,
                Version1_3_3 => 0x3c28880,
                _ => 0
            };

            MsgRepository.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x2BD1A58,
                Version1_3_3 => 0x2ca9688,
                _ => 0
            };

            DrawPathing.Base = moduleBase + Version switch
            {
                Version1_3_3 => 0x3C0A580,
                _ => 0
            };

            WorldAiManagerImp.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B001F0,
                Version1_3_3 => 0x3c0abd8,
                _ => 0
            };

            CSSound.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B1F310,
                Version1_3_3 => 0x3c2a3b0,
                _ => 0
            };

            CSHavokMan.Base = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B130A8,
                Version1_3_3 => 0x3C1E028,
                _ => 0
            };

            GxRenderer.Base = moduleBase + Version switch
            {
                Version1_3_3 => 0x4698550,
                _ => 0
            };


            // Functions

            Functions.SetEvent = moduleBase + Version switch // CS::CSFD4VirtualMemoryFlag::SetEventFlagBit
            {
                Version1_1_5 => 0x5E43D0,
                Version1_2_0 => 0x5EBAC0,
                Version1_2_1 => 0x5EBC60,
                Version1_2_2 => 0x5EF480,
                Version1_2_3 or Version1_2_4 => 0x5EF560,
                Version1_3_0 => 0x60AB70,
                Version1_3_1 => 0x60BCD0,
                Version1_3_2 or Version1_3_3 => 0x60D330,
                _ => 0
            };

            Functions.SetSpEffect = moduleBase + Version switch
            {
                Version1_1_5 => 0x3BE960,
                Version1_3_3 => 0x3c7fd0,
                _ => 0
            };

            Functions.GiveRunes = moduleBase + Version switch
            {
                Version1_1_5 => 0x204FE0,
                Version1_3_3 => 0x2098C0,
                _ => 0
            };

            Functions.GiveMurks = moduleBase + Version switch
            {
                Version1_1_5 => 0x204E50,
                Version1_3_3 => 0x209730,
                _ => 0
            };

            Functions.GiveSovereignSigils = moduleBase + Version switch
            {
                Version1_1_5 => 0x205080,
                Version1_3_3 => 0x209970,
                _ => 0
            };

            Functions.GetEvent = moduleBase + Version switch
            {
                Version1_1_5 => 0x5E3EE0,
                Version1_3_3 => 0x60ce40,
                _ => 0
            };

            Functions.ChrInsByHandle = moduleBase + Version switch
            {
                Version1_1_5 => 0x4D75C0,
                Version1_3_3 => 0x4f85c0,
                _ => 0
            };

            Functions.FindAndRemoveSpEffect = moduleBase + Version switch
            {
                Version1_1_5 => 0x3C45E0,
                Version1_3_3 => 0x3cdd40,
                _ => 0
            };

            Functions.EmevdSwitch = moduleBase + Version switch
            {
                Version1_1_5 => 0x5604B0,
                Version1_3_3 => 0x587470,
                _ => 0
            };

            Functions.EmkEventInsCtor = moduleBase + Version switch
            {
                Version1_1_5 => 0x582AA0,
                Version1_3_3 => 0x5aaaa0,
                _ => 0
            };

            Functions.GetMovement = moduleBase + Version switch
            {
                Version1_1_5 => 0x273A5B0,
                Version1_3_3 => 0x27eb8e0,
                _ => 0
            };

            Functions.GetChrInsByEntityId = moduleBase + Version switch
            {
                Version1_1_5 => 0x4F6220,
                Version1_3_3 => 0x5190c0,
                _ => 0
            };

            Functions.NpcEzStateTalkCtor = moduleBase + Version switch
            {
                Version1_1_5 => 0xF3C990,
                Version1_3_3 => 0xfd4d30,
                _ => 0
            };

            Functions.EzStateEnvQueryImplCtor = moduleBase + Version switch
            {
                Version1_1_5 => 0x22609C0,
                Version1_3_3 => 0x2314120,
                _ => 0
            };

            Functions.ExternalEventTempCtor = moduleBase + Version switch
            {
                Version1_1_5 => 0x2225B80,
                Version1_3_3 => 0x22d92e0,
                _ => 0
            };

            Functions.ExecuteTalkCommand = moduleBase + Version switch
            {
                Version1_3_3 => 0xfdee30,
                _ => 0
            };

            Functions.LocalToMapCoords = moduleBase + Version switch
            {
                Version1_1_5 => 0x607B40,
                Version1_3_3 => 0x631740,
                _ => 0
            };

            Functions.MapToSceneCoords = moduleBase + Version switch // loaded game environment
            {
                Version1_1_5 => 0x607930,
                Version1_3_3 => 0x631530,
                _ => 0
            };

            Functions.WarpPlayer = moduleBase + Version switch
            {
                Version1_1_5 => 0x60F4F0,
                Version1_3_3 => 0x639230,
                _ => 0
            };

            Functions.LuaDoString = moduleBase + Version switch
            {
                Version1_1_5 => 0x220B6F0,
                Version1_3_3 => 0x22bee50,
                _ => 0
            };

            Functions.LevelUp = moduleBase + Version switch
            {
                Version1_1_5 => 0x7B1870,
                Version1_3_3 => 0x7ECD70,
                _ => 0
            };

            Functions.ChangeHero = moduleBase + Version switch
            {
                Version1_1_5 => 0x1FE840,
                Version1_3_3 => 0x202AA0,
                _ => 0
            };

            Functions.ChangePlayerStats = moduleBase + Version switch
            {
                Version1_1_5 => 0x205620,
                Version1_3_3 => 0x209E20,
                _ => 0
            };

            Functions.ReflectChangedPlayerstats = moduleBase + Version switch
            {
                Version1_1_5 => 0x2090B0,
                Version1_3_3 => 0x20DCD0,
                _ => 0
            };

            Functions.AiRequestAttackCooldown = moduleBase + Version switch
            {
                Version1_1_5 => 0x270200,
                Version1_3_3 => 0x275E80,
                _ => 0
            };

            Functions.TestFloor = moduleBase + Version switch
            {
                Version1_1_5 => 0xD1E4A0,
                Version1_3_3 => 0xDAC2B0,
                _ => 0
            };

            Functions.GetWeaponSlotItemId = moduleBase + Version switch
            {
                Version1_1_5 => 0x1EE060,
                Version1_3_3 => 0x1F14E0,
                _ => 0
            };

            Functions.GetInventoryIndexForSlot = moduleBase + Version switch
            {
                Version1_1_5 => 0x1EEC90,
                Version1_3_3 => 0x1F2130,
                _ => 0
            };

            Functions.FindEmptyGoodsSlot = moduleBase + Version switch
            {
                Version1_1_5 => 0x1EF090,
                Version1_3_3 => 0x1F2540,
                _ => 0
            };

            Functions.DiscardInventoryItem = moduleBase + Version switch
            {
                Version1_1_5 => 0x1F09C0,
                Version1_3_3 => 0x1F3E90,
                _ => 0
            };

            Functions.FindGoodsStack = moduleBase + Version switch
            {
                Version1_1_5 => 0x1F1F90,
                Version1_3_3 => 0x1F5470,
                _ => 0
            };

            Functions.DropItemOnFloor = moduleBase + Version switch
            {
                Version1_1_5 => 0x54F050,
                Version1_3_3 => 0x574A60,
                _ => 0
            };

            Functions.AcquireItem = moduleBase + Version switch
            {
                Version1_1_5 => 0x554B20,
                Version1_3_3 => 0x57A0F0,
                _ => 0
            };

            Functions.PopulateItemSlot = moduleBase + Version switch
            {
                Version1_1_5 => 0x554E50,
                Version1_3_3 => 0x57A470,
                _ => 0
            };

            Functions.InitItemStruct = moduleBase + Version switch
            {
                Version1_1_5 => 0x68EE50,
                Version1_3_3 => 0x6C0C10,
                _ => 0
            };

            Functions.GetCustomWeaponParam = moduleBase + Version switch
            {
                Version1_1_5 => 0xDE0D80,
                Version1_3_3 => 0xE747F0,
                _ => 0
            };

            Functions.BuildWeapon = moduleBase + Version switch
            {
                Version1_3_3 => 0xE74980,
                _ => 0
            };

            // Hooks
            Hooks.UpdateCoords = moduleBase + Version switch
            {
                Version1_1_5 => 0x451763,
                Version1_3_3 => 0x470933,
                _ => 0
            };

            Hooks.InAirTimer = moduleBase + Version switch
            {
                Version1_1_5 => 0x42C55B,
                Version1_3_3 => 0x4427db,
                _ => 0
            };

            Hooks.NoClipKb = moduleBase + Version switch
            {
                Version1_1_5 => 0x215EFD0,
                Version1_3_3 => 0x22125d0,
                _ => 0
            };

            Hooks.NoClipTriggers = moduleBase + Version switch
            {
                Version1_1_5 => 0x215E0C6,
                Version1_3_3 => 0x22116c6,
                _ => 0
            };

            Hooks.HasSpEffect = moduleBase + Version switch
            {
                Version1_1_5 => 0x4E6DA0,
                Version1_3_3 => 0x509150,
                _ => 0
            };

            Hooks.BlueTargetView = moduleBase + Version switch
            {
                Version1_1_5 => 0x2EEE2F,
                Version1_3_3 => 0x2f4c9f,
                _ => 0
            };

            Hooks.TargetViewRevenantFilter = moduleBase + Version switch
            {
                Version1_3_3 => 0x2f4c86,
                _ => 0
            };

            Hooks.LockedTargetPtr = moduleBase + Version switch
            {
                Version1_1_5 => 0x725D32,
                Version1_3_3 => 0x759335,
                _ => 0
            };

            Hooks.InfinitePoise = moduleBase + Version switch
            {
                Version1_1_5 => 0x42368A,
                Version1_3_3 => 0x43827A,
                _ => 0
            };

            Hooks.ShouldUpdateAi = moduleBase + Version switch
            {
                Version1_1_5 => 0x3935E0,
                Version1_3_3 => 0x39c5c0,
                _ => 0
            };

            Hooks.GetForceActIdx = moduleBase + Version switch
            {
                Version1_1_5 => 0x6E05B88,
                Version1_3_3 => 0xA35528,
                _ => 0
            };


            Hooks.AttackInfo = moduleBase + Version switch
            {
                Version1_1_5 => 0x46E790,
                Version1_3_3 => 0x48DCAC,
                _ => 0
            };


            Hooks.SetActionRequested = moduleBase + Version switch
                // 3 weapon art, 5 backstep, 6 jump, 12 backstep again?, 13 is roll so it moved 2 from er | surely don't need extra stuff for other nightfarers :hu:
                {
                    Version1_1_5 => 0x3DF1D9,
                    Version1_3_3 => 0x3E9849,
                    _ => 0
                };

            Hooks.NoGrab = moduleBase + Version switch
            {
                Version1_1_5 => 0x427628,
                Version1_3_3 => 0x43D3CF,
                _ => 0
            };

            Hooks.TargetNoStagger = moduleBase + Version switch
            {
                Version1_1_5 => 0x46F2C2,
                Version1_3_3 => 0x48E702,
                _ => 0
            };


            Hooks.EntityLockHp = moduleBase + Version switch
            {
                Version1_1_5 => 0x412C79,
                Version1_3_3 => 0x426B49,
                _ => 0
            };

            Hooks.PlayerLockHp = moduleBase + Version switch
            {
                Version1_1_5 => 0x412C30,
                Version1_3_3 => 0x426b00,
                _ => 0
            };

            Hooks.DamageApply = moduleBase + Version switch
            {
                Version1_1_5 => 0x4260B2,
                Version1_3_3 => 0x43BFB1,
                _ => 0
            };

            Hooks.PoiseDamageApply = moduleBase + Version switch
            {
                Version1_1_5 => 0x46E77E,
                Version1_3_3 => 0x48DC90,
                _ => 0
            };


            Hooks.ProcessNearbyRestore = moduleBase + Version switch
            {
                Version1_1_5 => 0xBAD9ED,
                Version1_3_3 => 0xC3A9B9,
                _ => 0
            };

            Hooks.ItemSpawn = moduleBase + Version switch
            {
                Version1_3_3 => 0xc3a9be,
                _ => 0
            };

            Hooks.ProcessMultiplayer = moduleBase + Version switch
            {
                Version1_3_3 => 0xC3AA03,
                _ => 0
            };

            Hooks.RequestQuickMatch = moduleBase + Version switch
            {
                Version1_3_3 => 0x20C5520,
                _ => 0
            };


            // Patches

            Patches.NoLogo = moduleBase + Version switch // Title Step begin logo (look for JZ)
            {
                Version1_1_5 => 0xBBC4CB,
                Version1_2_0 => 0xBFDCDB,
                Version1_2_1 => 0xBFE4CB,
                Version1_2_2 => 0xC025AB,
                Version1_2_3 => 0xC03F5B,
                Version1_2_4 => 0xC03F4B,
                Version1_3_0 => 0xC4409B,
                Version1_3_1 => 0xC46A9B,
                Version1_3_2 or Version1_3_3 => 0xC497CB,
                _ => 0
            };


            Patches.NoRuneLossOnDeath = moduleBase + Version switch // CSEventBloodstainCtrl
            {
                Version1_1_5 => 0x59B47B,
                Version1_3_3 => 0x5C395B,
                _ => 0
            };

            Patches.EnableFreeCam = moduleBase + Version switch
            {
                Version1_1_5 => 0xEEE8A0,
                Version1_3_3 => 0xf86320,
                _ => 0
            };

            Patches.CanDrawEvents1 = moduleBase + Version switch
            {
                Version1_1_5 => 0xEF3AB0,
                Version1_3_3 => 0xf8b630,
                _ => 0
            };

            Patches.CanDrawEvents2 = moduleBase + Version switch
            {
                Version1_1_5 => 0xEF3A90,
                Version1_3_3 => 0xf8b610,
                _ => 0
            };

            Patches.DebugFont = moduleBase + Version switch
            {
                Version1_1_5 => 0x276C8E0,
                Version1_3_3 => 0x281dc10,
                _ => 0
            };


            Patches.PlayerSound = moduleBase + Version switch
            {
                Version1_1_5 => 0x2EF145,
                Version1_3_3 => 0x2F4FB5,
                _ => 0
            };


            Patches.IsWorldPaused = moduleBase + Version switch
            {
                Version1_1_5 => 0xBA9085,
                Version1_3_3 => 0xc35e45,
                _ => 0
            };

            Patches.FpsCap = moduleBase + Version switch
            {
                Version1_1_5 => 0xF1B301,
                Version1_3_3 => 0xFB2FE1,
                _ => 0
            };

            Patches.ToggleRain = moduleBase + Version switch
            {
                Version1_1_5 => 0x3B07E90,
                Version1_3_3 => 0x3C12C00,
                _ => 0
            };

            Patches.NoQuitMessage = moduleBase + Version switch
            {
                Version1_1_5 => 0x83DDAF,
                Version1_3_3 => 0x87E29F,
                _ => 0
            };

            Patches.NoSkillCooldown = moduleBase + Version switch 
            {
                Version1_1_5 => 0x46C050,
                Version1_3_3 => 0x48B570,
                _ => 0
            };

            Patches.NoUltimateCooldown = moduleBase + Version switch
            {
                Version1_1_5 => 0x46C070,
                Version1_3_3 => 0x48B590,
                _ => 0
            };

            Patches.UnlockEverdarks = moduleBase + Version switch
            {
                Version1_3_3 => 0x9E7FCA,
                _ => 0
            };

            // Matchmaking

            Matchmaking.NetworkManager = moduleBase + Version switch
            {
                Version1_3_3 => 0x3C046A8,
                _ => 0
            };

            Matchmaking.TeamSessionManager = moduleBase + Version switch
            {
                Version1_3_3 => 0x3C21FC8,
                _ => 0
            };

            Matchmaking.GameSessionManager = moduleBase + Version switch
            {
                Version1_3_3 => 0x3C21EC8,
                _ => 0
            };

            Matchmaking.QuickMatchStateGetter = moduleBase + Version switch
            {
                Version1_3_3 => 0xB4ED30,
                _ => 0
            };

            Matchmaking.QuickMatchRequestName = moduleBase + Version switch
            {
                Version1_3_3 => 0x3156E70,
                _ => 0
            };
        }


        private static long _printBaseAddr;

        public static void Print(nint moduleBase)
        {
            _printBaseAddr = moduleBase;

            Console.WriteLine("--- Base Pointers ---");
            PrintOffset("WorldChrMan.Base", WorldChrMan.Base);
            PrintOffset("FieldArea.Base", FieldArea.Base);
            PrintOffset("LuaEventMan.Base", LuaEventMan.Base);
            PrintOffset("VirtualMemFlag.Base", VirtualMemFlag.Base);
            PrintOffset("DamageManager.Base", DamageManager.Base);
            PrintOffset("MenuMan.Base", MenuMan.Base);
            PrintOffset("TargetView.Base", TargetView.Base);
            PrintOffset("GameMan.Base", GameMan.Base);
            PrintOffset("WorldHitMan.Base", WorldHitMan.Base);
            PrintOffset("WorldChrManDbg.Base", WorldChrManDbg.Base);
            PrintOffset("GxRenderer.Base", GxRenderer.Base);
            PrintOffset("GameDataMan.Base", GameDataMan.Base);
            PrintOffset("CsDlcImp.Base", CsDlcImp.Base);
            PrintOffset("MapItemManImpl.Base", MapItemManImpl.Base);
            PrintOffset("FD4PadManager.Base", FD4PadManager.Base);
            PrintOffset("CSEmkSystem.Base", CSEmkSystem.Base);
            PrintOffset("WorldAreaTimeImpl.Base", WorldAreaTimeImpl.Base);
            PrintOffset("GroupMask.Base", GroupMask.Base);
            PrintOffset("CSFlipperImp.Base", CSFlipperImp.Base);
            PrintOffset("CSDbgEvent.Base", CSDbgEvent.Base);
            PrintOffset("UserInputManager.Base", UserInputManager.Base);
            PrintOffset("CSTrophy.Base", CSTrophy.Base);
            PrintOffset("SoloParamRepositoryImp.Base", SoloParamRepositoryImp.Base);
            PrintOffset("MsgRepository.Base", MsgRepository.Base);
            PrintOffset("DrawPathing.Base", DrawPathing.Base);
            PrintOffset("ChrDbgFlags.Base", ChrDbgFlags.Base);
            PrintOffset("WorldAiManagerImp.Base", WorldAiManagerImp.Base);
            PrintOffset("CSSound.Base", CSSound.Base);

            Console.WriteLine("\n--- Patches ---");
            PrintOffset("NoLogo", Patches.NoLogo);
            PrintOffset("NoRuneLossOnDeath", Patches.NoRuneLossOnDeath);
            PrintOffset("EnableFreeCam", Patches.EnableFreeCam);
            PrintOffset("CanDrawEvents1", Patches.CanDrawEvents1);
            PrintOffset("CanDrawEvents2", Patches.CanDrawEvents2);
            PrintOffset("DebugFont", Patches.DebugFont);
            PrintOffset("PlayerSound", Patches.PlayerSound);
            PrintOffset("IsWorldPaused", Patches.IsWorldPaused);
            PrintOffset("FpsCap", Patches.FpsCap);
            PrintOffset("ToggleRain", Patches.ToggleRain);


            Console.WriteLine("\n--- Hooks ---");
            PrintOffset("UpdateCoords", Hooks.UpdateCoords);
            PrintOffset("InAirTimer", Hooks.InAirTimer);
            PrintOffset("NoClipKb", Hooks.NoClipKb);
            PrintOffset("NoClipTriggers", Hooks.NoClipTriggers);
            PrintOffset("HasSpEffect", Hooks.HasSpEffect);
            PrintOffset("BlueTargetView", Hooks.BlueTargetView);
            PrintOffset("TargetViewRevenantFilter", Hooks.TargetViewRevenantFilter);
            PrintOffset("LockedTargetPtr", Hooks.LockedTargetPtr);
            PrintOffset("InfinitePoise", Hooks.InfinitePoise);
            PrintOffset("ShouldUpdateAi", Hooks.ShouldUpdateAi);
            PrintOffset("GetForceActIdx", Hooks.GetForceActIdx);
            PrintOffset("AttackInfo", Hooks.AttackInfo);
            PrintOffset("SetActionRequested", Hooks.SetActionRequested);
            PrintOffset("NoGrab", Hooks.NoGrab);
            PrintOffset("TargetNoStagger", Hooks.TargetNoStagger);
            PrintOffset("EntityLockHp", Hooks.EntityLockHp);
            PrintOffset("PlayerLockHp", Hooks.PlayerLockHp);
            PrintOffset("DamageApply", Hooks.DamageApply);
            PrintOffset("ItemSpawn", Hooks.ItemSpawn);

            Console.WriteLine("\n--- Functions ---");
            PrintOffset("SetEvent", Functions.SetEvent);
            PrintOffset("SetSpEffect", Functions.SetSpEffect);
            PrintOffset("GiveRunes", Functions.GiveRunes);
            PrintOffset("GetEvent", Functions.GetEvent);
            PrintOffset("ChrInsByHandle", Functions.ChrInsByHandle);
            PrintOffset("FindAndRemoveSpEffect", Functions.FindAndRemoveSpEffect);
            PrintOffset("EmevdSwitch", Functions.EmevdSwitch);
            PrintOffset("EmkEventInsCtor", Functions.EmkEventInsCtor);
            PrintOffset("GetMovement", Functions.GetMovement);
            PrintOffset("GetChrInsByEntityId", Functions.GetChrInsByEntityId);
            PrintOffset("NpcEzStateTalkCtor", Functions.NpcEzStateTalkCtor);
            PrintOffset("EzStateEnvQueryImplCtor", Functions.EzStateEnvQueryImplCtor);
            PrintOffset("ExternalEventTempCtor", Functions.ExternalEventTempCtor);
            PrintOffset("ExecuteTalkCommand", Functions.ExecuteTalkCommand);
            PrintOffset("LocalToMapCoords", Functions.LocalToMapCoords);
            PrintOffset("LuaDoString", Functions.LuaDoString);
            PrintOffset("GetWeaponSlotItemId", Functions.GetWeaponSlotItemId);
            PrintOffset("GetInventoryIndexForSlot", Functions.GetInventoryIndexForSlot);
            PrintOffset("FindEmptyGoodsSlot", Functions.FindEmptyGoodsSlot);
            PrintOffset("DiscardInventoryItem", Functions.DiscardInventoryItem);
            PrintOffset("FindGoodsStack", Functions.FindGoodsStack);
            PrintOffset("DropItemOnFloor", Functions.DropItemOnFloor);
            PrintOffset("AcquireItem", Functions.AcquireItem);
            PrintOffset("PopulateItemSlot", Functions.PopulateItemSlot);
            PrintOffset("InitItemStruct", Functions.InitItemStruct);
            PrintOffset("GetCustomWeaponParam", Functions.GetCustomWeaponParam);
            PrintOffset("BuildWeapon", Functions.BuildWeapon);
        }

        private static void PrintOffset(string name, nint value)
        {
            var rel = value - _printBaseAddr;
            Console.WriteLine(rel <= 0
                ? $"  {name,-40} *** NOT SET ***"
                : $"  {name,-40} 0x{(long)value:X}  (0x{(long)rel:X})");
        }
    }
}