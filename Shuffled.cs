using System.Reflection;
using Triforge.Api;

namespace ItemMapChecklist;

/// <summary>
/// A game file started with a seed of the Randomizer: the items are elsewhere, so a place is done when it was opened,
/// whatever was in it. The Randomizer keeps the places taken with the game file, under their usual names; they are read there.
/// </summary>
internal sealed class Shuffled
{
    private Mod _randomizer;
    private bool _looked;

    /// <summary>The places taken in the game file being played; null: it is not a shuffled one.</summary>
    public HashSet<string> Taken()
    {
        try
        {
            if (!_looked)
            {
                _looked = true;    // (asked in play: every mod is loaded)
                var loader = typeof(Mod).Assembly.GetType("Triforge.Modding.ModLoader");
                var loaded = loader?.GetProperty("Loaded", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as IEnumerable<Mod>;
                _randomizer = loaded?.FirstOrDefault(m => m.Id == "Randomizer");
            }
            return _randomizer?.Context?.FileData is { } data && data.Has("Seed") ? new HashSet<string>(data.Get("Taken", new List<string>())) : null;
        }
        catch (Exception ex)
        {
            _randomizer = null;
            Game.Log.Warning("ItemMapChecklist", "the Randomizer's places could not be read, the original game's are followed: " + ex.Message);
            return null;
        }
    }

    /// <summary>The Randomizer's name for a spot's place; null: it has none (what was never shuffled).</summary>
    public static string PlaceOf(string spot) => kPlaces.GetValueOrDefault(spot);

    private static readonly Dictionary<string, string> kPlaces = new()
    {
        ["piece.woods"] = "Lost Woods Hideout", ["piece.lumberjack"] = "Lumberjack Tree", ["piece.well"] = "Kakariko Well - Top",
        ["piece.blind"] = "Blind's Hideout - Top", ["piece.bonk"] = "Pegasus Rocks", ["piece.cave45"] = "Cave 45",
        ["piece.graveyard"] = "Graveyard Ledge", ["piece.checkerboard"] = "Checkerboard Cave", ["piece.aginah"] = "Aginah's Cave",
        ["piece.spectaclecave"] = "Spectacle Rock Cave", ["piece.spectacle"] = "Spectacle Rock", ["piece.floating"] = "Floating Island",
        ["piece.mimic"] = "Mimic Cave", ["piece.lake"] = "Lake Hylia Island", ["piece.race"] = "Maze Race",
        ["piece.desertledge"] = "Desert Ledge", ["piece.sunken"] = "Sunken Treasure", ["piece.zora"] = "Zora's Ledge",
        ["piece.bumper"] = "Bumper Cave", ["piece.pyramid"] = "Pyramid", ["piece.digging"] = "Digging Game",
        ["piece.chestgame"] = "Chest Game", ["piece.pegs"] = "Hammer Pegs", ["piece.mire"] = "Mire Shed - Left",

        ["heart.sanctuary"] = "Sanctuary", ["heart.eastern"] = "Eastern Palace - Boss", ["heart.desert"] = "Desert Palace - Boss",
        ["heart.hera"] = "Tower of Hera - Boss", ["heart.darkpalace"] = "Palace of Darkness - Boss", ["heart.swamp"] = "Swamp Palace - Boss",
        ["heart.skull"] = "Skull Woods - Boss", ["heart.thieves"] = "Thieves' Town - Boss", ["heart.ice"] = "Ice Palace - Boss",
        ["heart.mire"] = "Misery Mire - Boss", ["heart.turtle"] = "Turtle Rock - Boss",

        ["item.lamp"] = "Link's House", ["item.sword"] = "Link's Uncle", ["item.boomerang"] = "Hyrule Castle - Boomerang Chest",
        ["item.bow"] = "Eastern Palace - Big Chest", ["item.boots"] = "Sahasrahla", ["item.book"] = "Library", ["item.icerod"] = "Ice Rod Cave",
        ["item.bottle1"] = "Bottle Merchant", ["item.bottle2"] = "Kakariko Tavern", ["item.bottle3"] = "Hobo", ["item.bottle4"] = "Purple Chest",
        ["item.net"] = "Sick Kid", ["item.mushroom"] = "Mushroom", ["item.powder"] = "Potion Shop", ["item.flippers"] = "King Zora",
        ["item.glove"] = "Desert Palace - Big Chest", ["item.mirror"] = "Old Man", ["item.pearl"] = "Tower of Hera - Big Chest",
        ["item.cape"] = "King's Tomb", ["item.bombos"] = "Bombos Tablet", ["item.ether"] = "Ether Tablet",
        ["item.hammer"] = "Palace of Darkness - Big Chest", ["item.hookshot"] = "Swamp Palace - Big Chest",
        ["item.firerod"] = "Skull Woods - Big Chest", ["item.quake"] = "Catfish", ["item.shovel"] = "Stumpy", ["item.flute"] = "Flute Spot",
        ["item.byrna"] = "Spike Cave", ["item.somaria"] = "Misery Mire - Big Chest",

        ["up.mastersword"] = "Master Sword Pedestal", ["up.tempered"] = "Blacksmith", ["up.golden"] = "Pyramid Fairy - Left",
        ["up.silver"] = "Pyramid Fairy - Right", ["up.redboomerang"] = "Waterfall Fairy - Left", ["up.fireshield"] = "Waterfall Fairy - Right",
        ["up.mirrorshield"] = "Turtle Rock - Big Chest", ["up.mitt"] = "Thieves' Town - Big Chest", ["up.bluemail"] = "Ice Palace - Big Chest",
        ["up.redmail"] = "Ganon's Tower - Big Chest", ["up.magic"] = "Magic Bat",
    };
}
