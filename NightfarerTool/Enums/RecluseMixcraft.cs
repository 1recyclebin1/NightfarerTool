using System;
using System.Collections.Generic;

namespace NightfarerTool.Enums;

public enum Ingredient : byte
{
    Empty = 0,
    Magic = 1,
    Fire = 2,
    Lightning = 3,
    Holy = 4,
}

public enum Cocktail // just taking one magic id
{
    None = -1,
    WhirlwindOfFlame = 8000,
    EncirclingMagic = 8001,
    LightningStep = 8002,
    DivineProtection = 8003,
    WraithFlame = 8010,
    Flamebolt = 8011,
    WarmTorch = 8012,
    MagicBlade = 8013,
    MagicVeil = 8014,
    LightningParry = 8015,
    GravityOrb = 8020,
    AffinityBreath = 8021,
    LightningRod = 8022,
    ColdStorm = 8023,
}

// Which distinct ingredients are present, ignoring order and duplicates
[Flags]
internal enum IngredientSet : byte
{
    None = 0,
    Magic = 1 << 0,
    Fire = 1 << 1,
    Lightning = 1 << 2,
    Holy = 1 << 3,
}

public static class CocktailExtensions
{
    private static readonly Dictionary<Cocktail, string> Names = new()
    {
        [Cocktail.None] = "None",
        [Cocktail.WhirlwindOfFlame] = "Whirlwind of Flame",
        [Cocktail.EncirclingMagic] = "Encircling Magic",
        [Cocktail.LightningStep] = "Lightning Step",
        [Cocktail.DivineProtection] = "Divine Protection",
        [Cocktail.WraithFlame] = "Wraith Flame",
        [Cocktail.Flamebolt] = "Flamebolt",
        [Cocktail.WarmTorch] = "Warm Torch",
        [Cocktail.MagicBlade] = "Magic Blade",
        [Cocktail.MagicVeil] = "Magic Veil",
        [Cocktail.LightningParry] = "Lightning Parry",
        [Cocktail.GravityOrb] = "Gravity Orb",
        [Cocktail.AffinityBreath] = "Affinity Breath",
        [Cocktail.LightningRod] = "Lightning Rod",
        [Cocktail.ColdStorm] = "Cold Storm",
    };

    private static readonly Dictionary<Cocktail, Ingredient[]> Recipes = new()
    {
        [Cocktail.None] = [Ingredient.Empty, Ingredient.Empty, Ingredient.Empty],
        [Cocktail.WhirlwindOfFlame] = [Ingredient.Fire, Ingredient.Fire, Ingredient.Fire],
        [Cocktail.EncirclingMagic] = [Ingredient.Magic, Ingredient.Magic, Ingredient.Magic],
        [Cocktail.LightningStep] = [Ingredient.Lightning, Ingredient.Lightning, Ingredient.Lightning],
        [Cocktail.DivineProtection] = [Ingredient.Holy, Ingredient.Holy, Ingredient.Holy],
        [Cocktail.WraithFlame] = [Ingredient.Fire, Ingredient.Fire, Ingredient.Magic],
        [Cocktail.Flamebolt] = [Ingredient.Fire, Ingredient.Fire, Ingredient.Lightning],
        [Cocktail.WarmTorch] = [Ingredient.Fire, Ingredient.Fire, Ingredient.Holy],
        [Cocktail.MagicBlade] = [Ingredient.Magic, Ingredient.Magic, Ingredient.Lightning],
        [Cocktail.MagicVeil] = [Ingredient.Magic, Ingredient.Magic, Ingredient.Holy],
        [Cocktail.LightningParry] = [Ingredient.Lightning, Ingredient.Lightning, Ingredient.Holy],
        [Cocktail.GravityOrb] = [Ingredient.Fire, Ingredient.Magic, Ingredient.Lightning],
        [Cocktail.AffinityBreath] = [Ingredient.Fire, Ingredient.Magic, Ingredient.Holy],
        [Cocktail.LightningRod] = [Ingredient.Fire, Ingredient.Lightning, Ingredient.Holy],
        [Cocktail.ColdStorm] = [Ingredient.Magic, Ingredient.Lightning, Ingredient.Holy],
    };

    public static string GetName(this Cocktail cocktail) => Names[cocktail];

    public static Ingredient[] GetIngredients(this Cocktail cocktail) => (Ingredient[])Recipes[cocktail].Clone();
}

public static class RecluseMixcraft
{
    private const IngredientSet M = IngredientSet.Magic;
    private const IngredientSet F = IngredientSet.Fire;
    private const IngredientSet L = IngredientSet.Lightning;
    private const IngredientSet H = IngredientSet.Holy;

    private static readonly Dictionary<IngredientSet, Cocktail> BySet = new()
    {
        [IngredientSet.None] = Cocktail.None,
        [F] = Cocktail.WhirlwindOfFlame,
        [M] = Cocktail.EncirclingMagic,
        [L] = Cocktail.LightningStep,
        [H] = Cocktail.DivineProtection,
        [M | F] = Cocktail.WraithFlame,
        [F | L] = Cocktail.Flamebolt,
        [F | H] = Cocktail.WarmTorch,
        [M | L] = Cocktail.MagicBlade,
        [M | H] = Cocktail.MagicVeil,
        [L | H] = Cocktail.LightningParry,
        [M | F | L] = Cocktail.GravityOrb,
        [M | F | H] = Cocktail.AffinityBreath,
        [F | L | H] = Cocktail.LightningRod,
        [M | L | H] = Cocktail.ColdStorm,
    };

    public static Cocktail? GetCocktail(Ingredient first, Ingredient second, Ingredient third)
    {
        if (first == Ingredient.Empty ||
            second == Ingredient.Empty ||
            third == Ingredient.Empty)
            return Cocktail.None;

        if (!first.IsValid() || !second.IsValid() || !third.IsValid()) return null;
        
        return BySet[first.ToSet() | second.ToSet() | third.ToSet()];
    }

    private static bool IsValid(this Ingredient ingredient) =>
        ingredient is >= Ingredient.Magic and <= Ingredient.Holy;

    private static IngredientSet ToSet(this Ingredient ingredient) =>
        ingredient == Ingredient.Empty ? IngredientSet.None : (IngredientSet)(1 << ((int)ingredient - 1));
}