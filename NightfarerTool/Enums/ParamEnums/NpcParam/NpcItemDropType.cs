// 

using System.ComponentModel;

namespace NightfarerTool.Enums.ParamEnums.NpcParam;

public enum NpcItemDropType : ushort
{
    [Description("Corpse Emission")]
    CorpseEmission = 0,
    [Description("Item Display")]
    ItemDisplay = 1
}