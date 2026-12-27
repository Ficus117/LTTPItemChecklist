using System.Collections;
using System.Reflection;
using Triforge.Api;

namespace ItemMapChecklist;

/// <summary>A door of the overworld (or a person, a ledge...) with places of the Randomizer behind it: where it is, in world
/// pixels, and what each place not taken yet is now.</summary>
internal sealed record SeedDoor(string Name, bool Dark, int X, int Y, IReadOnlyList<(string Place, State State)> Places)
{
    public int Count(State state) => Places.Count(p => p.State == state);
}

/// <summary>
/// A game file started with a seed of the Randomizer: the items are elsewhere, so a place is done when it was opened,
/// whatever was in it. Which places there are, behind which door, and what can be reached is the Randomizer's own tracker's
/// work, read from it by name. With that tracker off this one is off too, unless the player wants it all the same. Should a
/// later version move things, the places taken (kept with the game file) still tell for the original game's 78.
/// </summary>
internal sealed class Shuffled
{
    private const BindingFlags kAny = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    private Mod _randomizer;
    private bool _looked, _blind;
    private object _tracker, _answers, _squares;
    private PropertyInfo _squaresNow, _sight, _taken, _name, _dark, _x, _y, _places;
    private MethodInfo _refresh, _ask, _reach;
    private int _count = -1;

    /// <summary>The game file being played is a shuffled one.</summary>
    public bool On { get; private set; }

    /// <summary>Nothing to follow in it: the Randomizer's own tracker is off (and the player did not ask for this one all the same).</summary>
    public bool Off { get; private set; }

    /// <summary>Its places are still being worked out (the Randomizer does it beside the game), or it is <see cref="Off"/>: nothing to show.</summary>
    public bool Silent => On && Doors == null && (Off || !_blind);

    /// <summary>The Randomizer is among the mods in use.</summary>
    public bool Installed
    {
        get
        {
            Look();
            return _randomizer != null;
        }
    }

    /// <summary>The places taken in it.</summary>
    public HashSet<string> Taken { get; private set; } = new();

    /// <summary>Every place of the seed, by door; null: <see cref="Silent"/>, or the tracker cannot be read.</summary>
    public IReadOnlyList<SeedDoor> Doors { get; private set; }

    /// <summary>Another game file is played.</summary>
    public void Reset() => (On, Off, Doors, _squares, _answers, _count) = (false, false, null, null, null, -1);

    /// <summary>Reads the Randomizer again.</summary>
    /// <param name="always">Even with its own tracker off.</param>
    public void Update(bool always)
    {
        Look();
        On = _randomizer?.Context?.FileData?.Has("Seed") == true;
        Off = On && !always && !Tracks;
        if (!On || Off)
        {
            Doors = null;
            _squares = null;
            return;
        }
        Taken = new HashSet<string>(_randomizer.Context.FileData.Get("Taken", new List<string>()));
        if (_blind) return;
        try { ReadDoors(); }
        catch (Exception ex)
        {
            _blind = true;
            Doors = null;
            Game.Log.Warning("ItemMapChecklist", "the Randomizer's tracker could not be read, the original game's places are followed: " + (ex.InnerException ?? ex).Message);
        }
    }

    // Its option "Automatic tracker" (Comfort) is on. One that cannot be read counts as on.
    private bool Tracks
    {
        get
        {
            try { return _randomizer.GetType().GetProperty("Tracks", kAny)?.GetValue(_randomizer) as bool? ?? true; }
            catch (Exception) { return true; }
        }
    }

    private void Look()
    {
        if (_looked) return;
        _looked = true;    // (asked in play: every mod is loaded)
        try
        {
            var loader = typeof(Mod).Assembly.GetType("Triforge.Modding.ModLoader");
            var loaded = loader?.GetProperty("Loaded", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as IEnumerable<Mod>;
            _randomizer = loaded?.FirstOrDefault(m => m.Id == "Randomizer");
        }
        catch (Exception ex) { Game.Log.Warning("ItemMapChecklist", "the mods could not be listed: " + ex.Message); }
    }

    private static PropertyInfo Of(Type type, string name) => type.GetProperty(name, kAny) ?? throw new MissingMemberException(type.Name, name);

    private void ReadDoors()
    {
        if (_squaresNow == null)
        {
            var mod = _randomizer.GetType();
            var tracker = Of(mod, "Tracker").PropertyType;
            (_squaresNow, _sight) = (Of(tracker, "Squares"), Of(tracker, "Sight"));
            _refresh = tracker.GetMethod("Refresh", kAny, Type.EmptyTypes) ?? throw new MissingMemberException("Tracker", "Refresh");
            _ask = tracker.GetMethod("Ask", kAny, Type.EmptyTypes) ?? throw new MissingMemberException("Tracker", "Ask");
            _reach = _ask.ReturnType.GetMethod("Of", kAny, new[] { typeof(string) }) ?? throw new MissingMemberException("Answers", "Of");
            _taken = Of(_sight.PropertyType, "Taken");
            var square = _squaresNow.PropertyType.GetGenericArguments()[0];
            (_name, _dark, _x, _y, _places) = (Of(square, "Name"), Of(square, "Dark"), Of(square, "X"), Of(square, "Y"), Of(square, "Places"));
        }
        _tracker = Of(_randomizer.GetType(), "Tracker").GetValue(_randomizer);
        _refresh.Invoke(_tracker, null);
        if (_squaresNow.GetValue(_tracker) is not IList squares) return;
        var answers = _ask.Invoke(_tracker, null);    // (worked out on another thread: null until then, what is here stands)
        var taken = (HashSet<string>)_taken.GetValue(_sight.GetValue(_tracker));
        if (answers == null || ReferenceEquals(squares, _squares) && ReferenceEquals(answers, _answers) && taken.Count == _count) return;
        (_squares, _answers, _count) = (squares, answers, taken.Count);
        State Now(string place) => taken.Contains(place) ? State.Got
            : Convert.ToInt32(_reach.Invoke(answers, new object[] { place })) == 2 ? State.InReach : State.Locked;    // (Reach.Yes)
        Doors = squares.Cast<object>()
            .Select(s => new SeedDoor((string)_name.GetValue(s), (bool)_dark.GetValue(s), (int)_x.GetValue(s), (int)_y.GetValue(s),
                ((IEnumerable<string>)_places.GetValue(s)).Select(p => (p, Now(p))).ToList()))
            .Where(d => d.Places.Count > 0)
            .OrderByDescending(d => d.Places.Count).ThenBy(d => d.Name, StringComparer.Ordinal).ToList();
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
