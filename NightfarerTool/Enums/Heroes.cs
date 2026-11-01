using System.Collections.Generic;

namespace NightfarerTool.Enums;

public static class Heroes
{
    public enum HeroId : byte // PlayerGameData + C7
    {
        Wylder = 1,
        Guardian = 2,
        Ironeye = 3,
        Duchess = 4,
        Raider = 5,
        Revenant = 6,
        Recluse = 7,
        Executor = 8,
        Scholar = 9,
        Undertaker = 10
    }

    public enum CharaInitParamId
    {
        Wylder = 50000,
        Guardian = 50100,
        Ironeye = 50200,
        Duchess = 50300,
        Raider = 50400,
        Revenant = 50500,
        Recluse = 50600,
        Executor = 50700,
        Scholar = 50800,
        Undertaker = 50900
    }

    public enum Outfit
    {
        LastEquipped = -1,
        Default = 0,
        Dawn = 10,
        Darkness = 20,
        Remembrance = 30,
        Custom1 = 50,
        Custom2 = 60,
    }

    private static readonly Dictionary<HeroId, CharaInitParamId> CharaInitParamIds = new()
    {
        [HeroId.Wylder] = CharaInitParamId.Wylder,
        [HeroId.Guardian] = CharaInitParamId.Guardian,
        [HeroId.Ironeye] = CharaInitParamId.Ironeye,
        [HeroId.Duchess] = CharaInitParamId.Duchess,
        [HeroId.Raider] = CharaInitParamId.Raider,
        [HeroId.Revenant] = CharaInitParamId.Revenant,
        [HeroId.Recluse] = CharaInitParamId.Recluse,
        [HeroId.Executor] = CharaInitParamId.Executor,
        [HeroId.Scholar] = CharaInitParamId.Scholar,
        [HeroId.Undertaker] = CharaInitParamId.Undertaker
    };

    private static readonly Dictionary<(HeroId Hero, Outfit Outfit), string> OutfitNames = new()
    {
        // Wylder
        [(HeroId.Wylder, Outfit.Custom1)] = "Abysswalker",
        [(HeroId.Wylder, Outfit.Custom2)] = "Lion Knight",
        
        // Guardian
        [(HeroId.Guardian, Outfit.Custom1)] = "Sunlight Knight",
        [(HeroId.Guardian, Outfit.Custom2)] = "Wayfarer",
        
        // Ironeye
        [(HeroId.Ironeye, Outfit.Custom1)] = "Ringfinger",
        [(HeroId.Ironeye, Outfit.Custom2)] = "Sellsword",
        
        // Duchess
        [(HeroId.Duchess, Outfit.Custom1)] = "Black Leather",
        [(HeroId.Duchess, Outfit.Custom2)] = "Wraith",
        
        // Raider
        [(HeroId.Raider, Outfit.Custom1)] = "Rock-Like",
        [(HeroId.Raider, Outfit.Custom2)] = "Catarina",
        
        // Revenant
        [(HeroId.Revenant, Outfit.Custom1)] = "The Sister in the Painting",
        [(HeroId.Revenant, Outfit.Custom2)] = "Dragon School",
        
        // Recluse
        [(HeroId.Recluse, Outfit.Custom1)] = "Heretic Sorcerer",
        [(HeroId.Recluse, Outfit.Custom2)] = "Emerald Fate",
        
        // Executor
        [(HeroId.Executor, Outfit.Custom1)] = "Thorns",
        [(HeroId.Executor, Outfit.Custom2)] = "Sable Church",
        
        // Scholar
        [(HeroId.Scholar, Outfit.Custom1)] = "Pardoner",
        [(HeroId.Scholar, Outfit.Custom2)] = "Xanthous",
        
        // Undertaker
        [(HeroId.Undertaker, Outfit.Custom1)] = "Brass",
        [(HeroId.Undertaker, Outfit.Custom2)] = "Lord's Blade",
    };
    
    

    public static CharaInitParamId GetCharaInitParamId(HeroId hero) =>
        CharaInitParamIds[hero];

    public static string GetName(HeroId hero) =>
        CharaInitParamIds.ContainsKey(hero) ? hero.ToString() : "Nightfarer";
    
    public static string GetOutfitName(HeroId hero, Outfit outfit) =>
    OutfitNames.TryGetValue((hero, outfit), out var name)
        ? name
        : outfit switch
        {
            Outfit.LastEquipped => "Last Equipped",
            Outfit.Custom1 => "Custom 1",
            Outfit.Custom2 => "Custom 2",
            _ => outfit.ToString()
        };
}
