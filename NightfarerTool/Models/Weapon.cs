// 

namespace NightfarerTool.Models;

public class Weapon : Item
{
    public byte UpgradeType { get; set; } // because I know I will forget: 0 common 1 uncommon 2 rare 3 legendary 4 cursed/unique
    public bool CanCastMagic { get; set; }
    public bool CanCastIncantation { get; set; }
    public int GroupId { get; set; }
    public string Variant { get; set; }
    // things relevant for the hero
    public int? CurrentLevel { get; set; }
    public int? OverrideLevel { get; set; }
    public int? OverrideSwordArt { get; set; }
    public int[] OverrideEffects { get; set; }
}