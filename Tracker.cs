using Triforge.Api;

namespace ItemMapChecklist;

public enum State { Locked, InReach, Got }

/// <summary>A line of the checklist: a thing of the original game, or a place of the Randomizer's.</summary>
public sealed record Entry(string Name, string Where, string Tip, bool Dark, Kind Kind, State State, IReadOnlyList<string> Missing)
{
    /// <summary>In a dungeon (the Randomizer's places alone say it).</summary>
    public bool Dungeon { get; init; }
}

/// <summary>What the game file being played has got and can reach now.</summary>
public sealed class Tracker
{
    private readonly State[] _states = new State[Spots.All.Count];
    private readonly HashSet<string> _kept = new();

    public Save Save { get; private set; } = new();
    public State this[int spot] => _states[spot];
    public IEnumerable<string> Kept => _kept;

    /// <summary>The game file's items are shuffled: a place may hold anything.</summary>
    public bool IsShuffled { get; private set; }
    /// <summary>The Randomizer's places by door; null: the original game's 78 things.</summary>
    internal IReadOnlyList<SeedDoor> Doors { get; private set; }
    /// <summary>The Randomizer's own tracker is off, and so is this one.</summary>
    public bool Off { get; private set; }
    /// <summary>Nothing to follow now: <see cref="Off"/>, or the seed's places are still being worked out.</summary>
    public bool Silent { get; private set; }
    /// <summary>The checklist's lines.</summary>
    public IReadOnlyList<Entry> Entries { get; private set; } = Array.Empty<Entry>();
    /// <summary>Another one each time the lines change.</summary>
    public int Version { get; private set; }

    /// <summary>Starts over for a game file, with the things it is known to have had.</summary>
    public void Start(IEnumerable<string> kept)
    {
        _kept.Clear();
        _kept.UnionWith(kept);
        Array.Clear(_states);
        Doors = null;
        Entries = Array.Empty<Entry>();
    }

    /// <summary>Works everything out again. <paramref name="changed"/>: anything is different;
    /// the result: the spots that have just come in reach.</summary>
    /// <param name="shuffled">The Randomizer's part: in a game file of its own its places count, not what Link holds.</param>
    internal List<Entry> Update(Save save, out bool changed, Shuffled shuffled)
    {
        Swords(save);
        Save = save;
        changed = IsShuffled != shuffled.On || Silent != shuffled.Silent || !ReferenceEquals(Doors, shuffled.Doors);
        (IsShuffled, Doors, Off, Silent) = (shuffled.On, shuffled.Doors, shuffled.Off, shuffled.Silent);
        if (Silent) return Fresh(Array.Empty<Entry>());
        if (Doors != null)
            return changed ? Fresh(Doors.SelectMany(d => d.Places.Select(p => new Entry(p.Place, d.Name, "", d.Dark, Kind.Item, p.State, Array.Empty<string>()) { Dungeon = kDungeons.Contains(d.Name) }))) : new();
        var taken = IsShuffled ? shuffled.Taken : null;
        for (int i = 0; i < _states.Length; i++)
        {
            var spot = Spots.All[i];
            bool got;
            if (taken != null && Shuffled.PlaceOf(spot.Id) is { } place)
                got = taken.Contains(place);
            else
            {
                got = spot.Got(save) || spot.Sticky && _kept.Contains(spot.Id);
                if (got && spot.Sticky) _kept.Add(spot.Id);
            }
            var now = got ? State.Got : spot.Need.Met(save) ? State.InReach : State.Locked;
            if (now == _states[i]) continue;
            _states[i] = now;
            changed = true;
        }
        // (some lines count something: they may differ with nothing got or reached)
        return Fresh(Spots.All.Select((s, i) => new Entry(
            taken != null ? Shuffled.PlaceOf(s.Id) ?? s.Name : s.Count == null ? s.Name : $"{s.Name}  {s.Count(save)}", s.Where, s.Tip, s.Place.Dark,
            taken != null ? Kind.Item : s.Kind, _states[i], _states[i] == State.Locked ? s.Need.Missing(save).ToList() : Array.Empty<string>())));
    }

    // What the swords say, put right before it is looked at.
    private void Swords(Save save)
    {
        // while the smiths have it, the one he gave them still counts, so that nothing goes out of reach meanwhile
        // (they take none better than the Master Sword)
        if (save.SwordAtSmiths) save.Sword = _kept.Contains("up.mastersword") ? 2 : 1;
        // no sword is ever traded for a lesser one: with a lesser one, the better were never had
        // (up to 1.1.5 the tempered and the golden were ticked while the smiths had his sword)
        if (save.Sword is 1 or 2) _kept.Remove("up.tempered");
        if (save.Sword is >= 1 and <= 3) _kept.Remove("up.golden");
    }

    // The lines in place of the last ones; those that have just come in reach.
    private List<Entry> Fresh(IEnumerable<Entry> now)
    {
        var next = now.ToList();
        var fresh = next.Count != Entries.Count ? new() : next.Where((e, i) => e.State == State.InReach && Entries[i].State == State.Locked && Entries[i].Name == e.Name).ToList();
        if (next.Count != Entries.Count || next.Where((e, i) => e.State != Entries[i].State || e.Name != Entries[i].Name || !e.Missing.SequenceEqual(Entries[i].Missing)).Any())
            Version++;
        Entries = next;
        return fresh;
    }

    private static readonly HashSet<string> kDungeons = new()
    {
        "Hyrule Castle", "Eastern Palace", "Desert Palace", "Tower of Hera", "Castle Tower", "Agahnim's Tower", "Palace of Darkness", "Swamp Palace",
        "Skull Woods", "Thieves' Town", "Ice Palace", "Misery Mire", "Turtle Rock", "Ganon's Tower",
    };
}
