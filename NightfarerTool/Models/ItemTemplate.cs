// 

using NightfarerTool.Enums;

namespace NightfarerTool.Models;

public class ItemTemplate
{
    public int ItemId { get; set; }
    public string ItemName { get; set; }
    public Param SourceParam { get; set; }
    public string Variant { get; set; }
    public int Quantity { get; set; } = 1;
    public int Upgrade { get; set; } = -1;
    public SpawnBehaviour Behaviour { get; set; }
    public int PreferredSlot { get; set; }
    public int Cursed { get; set; } = -1;
    public int Mutated { get; set; } = -1;
    public int SwordArt { get; set; } = -2;
    public int SwordArtTable { get; set; } = -2;
    public int Magic1 { get; set; } = -2;
    public int Magic2 { get; set; } = -2;
    public int MagicTable1 { get; set; } = -2;
    public int MagicTable2 { get; set; } = -2;
    public int Effect1 { get; set; } = -2;
    public int Effect2 { get; set; } = -2;
    public int Effect3 { get; set; } = -2;
    public int EffectTable1 { get; set; } = -2;
    public int EffectTable2 { get; set; } = -2;
    public int EffectTable3 { get; set; } = -2;
    public int EffectTable4 { get; set; } = -2;
    public int EffectTable5 { get; set; } = -2;
    public int EffectTable6 { get; set; } = -2;
}
