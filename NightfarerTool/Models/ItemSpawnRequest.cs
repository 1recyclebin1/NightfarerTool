using NightfarerTool.Enums;

namespace NightfarerTool.Models;

public class ItemSpawnRequest
{
    public Item Item { get; set; }
    public int Quantity { get; set; } = 1;
    public SpawnBehaviour Behaviour { get; set; }
    public int PreferredSlot { get; set; } // goes from 0 to 5, 0 being bottom left 5 being top right
    public int Cursed { get; set; } = -1; // red weapon
    public int Mutated { get; set; } = -1; // switches to table 4 5 6
    public int Reinforcement { get; set; } = -1;
    public int SwordArt { get; set; } = -2;
    public int Magic1 { get; set; } = -2;
    public int Magic2 { get; set; } = -2;
    public int Effect1 { get; set; } = -2;
    public int Effect2 { get; set; } = -2;
    public int Effect3 { get; set; } = -2;
    public int SwordArtTable { get; set; } = -2;
    public int MagicTable1 { get; set; } = -2;
    public int MagicTable2 { get; set; } = -2;
    public int EffectTable1 { get; set; } = -2;
    public int EffectTable2 { get; set; } = -2;
    public int EffectTable3 { get; set; } = -2;
    public int EffectTable4 { get; set; } = -2;
    public int EffectTable5 { get; set; } = -2;
    public int EffectTable6 { get; set; } = -2;
}
