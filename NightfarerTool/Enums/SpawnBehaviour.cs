using System.ComponentModel;

namespace NightfarerTool.Enums;

public enum SpawnBehaviour
{
    [Description("(Default) Drop old when full")]
    DropOldWhenFull = 0,
    [Description("Drop new when full")]
    DropNewWhenFull = 1,
    [Description("Discard old when full")]
    DiscardOldWhenFull = 2,
    [Description("Always Drop")]
    AlwaysDropNew = 3
}
