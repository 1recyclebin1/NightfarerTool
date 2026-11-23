namespace NightfarerTool.Memory;

public static class ItemSpawnLayout
{
    public const int SpawnKind = 0x7D0;
    public const int SpawnIsMutated = 0x7D4;
    public const int SpawnIsCursed = 0x7D8;
    public const int SpawnReinforcement = 0x7DC;
    public const int SpawnMagicTable1 = 0x7E0;
    public const int SpawnMagicTable2 = 0x7E4;
    public const int SpawnMagic1 = 0x7F0;
    public const int SpawnMagic2 = 0x7F4;
    public const int SpawnPresetCopy = 0x7F8;
    public const int SpawnSwordArt = 0x828;
    public const int SpawnSwordArtTable = 0x82C;
    public const int SpawnEffectTable1 = 0x830;
    public const int SpawnEffectTable2 = 0x834;
    public const int SpawnEffectTable3 = 0x838;
    public const int SpawnEffectTable4 = 0x83C;
    public const int SpawnEffectTable5 = 0x840;
    public const int SpawnEffectTable6 = 0x844;
    public const int SpawnEffect1 = 0x848;
    public const int SpawnEffect2 = 0x84C;
    public const int SpawnEffect3 = 0x850;
    public const int SpawnUsedSlot = 0x854;
    public const int SpawnAction = 0x858;
    public const int SpawnState = 0x85C;
    public const int SpawnResult = 0x860;
    public const int SpawnCustomID = 0x864;
    public const int SpawnSlot = 0x868;
    public const int SpawnOutput = 0x86C;
    public const int SpawnItem = 0x87C;
    public const int ItemGiven = 0x8CC;
    public const int ItemDropped = 0x8D0;
    public const int ItemTalismanSlot = 0x8D4;
    public const int ItemFullAction = 0x8D8;
    public const int ItemCategory = 0x8DC;
    public const int ItemQuantity = 0x8E0;
    public const int ItemAction = 0x8E4;
    public const int GameDataMan = 0x8E8;
    public const int WorldChrMan = 0x8F0;
    public const int MapItemMan = 0x8F8;
    public const int GetWeaponSlotItemId = 0x900;
    public const int GetInventoryIndexForSlot = 0x908;
    public const int FindEmptyGoodsSlot = 0x910;
    public const int DiscardInventoryItem = 0x918;
    public const int FindGoodsStack = 0x920;
    public const int DropItemOnFloor = 0x928;
    public const int AcquireItem = 0x930;
    public const int PopulateItemSlot = 0x938;
    public const int InitItemStruct = 0x940;
    public const int GetCustomWeaponParam = 0x948;
    public const int BuildWeapon = 0x950;
    public const int ReturnJump = 0x7C9;
    public const int Size = 0x958;
    public static (int PatchOffset, nint Address)[] AbsolutePatches =>
    [
        (GameDataMan, Offsets.GameDataMan.Base),
        (WorldChrMan, Offsets.WorldChrMan.Base),
        (MapItemMan, Offsets.MapItemManImpl.Base),
        (GetWeaponSlotItemId, Offsets.Functions.GetWeaponSlotItemId),
        (GetInventoryIndexForSlot, Offsets.Functions.GetInventoryIndexForSlot),
        (FindEmptyGoodsSlot, Offsets.Functions.FindEmptyGoodsSlot),
        (DiscardInventoryItem, Offsets.Functions.DiscardInventoryItem),
        (FindGoodsStack, Offsets.Functions.FindGoodsStack),
        (DropItemOnFloor, Offsets.Functions.DropItemOnFloor),
        (AcquireItem, Offsets.Functions.AcquireItem),
        (PopulateItemSlot, Offsets.Functions.PopulateItemSlot),
        (InitItemStruct, Offsets.Functions.InitItemStruct),
        (GetCustomWeaponParam, Offsets.Functions.GetCustomWeaponParam),
        (BuildWeapon, Offsets.Functions.BuildWeapon),
    ];
}
