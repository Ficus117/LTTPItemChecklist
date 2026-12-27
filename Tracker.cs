using Triforge.Api;

namespace ItemMapChecklist;

public enum State { Locked, InReach, Got }

/// <summary>What the game file being played has got and can reach now.</summary>
public sealed class Tracker
{
    private readonly State[] _states = new State[Spots.All.Count];
    private readonly HashSet<string> _kept = new();

    public Save Save { get; private set; } = new();
    public State this[int spot] => _states[spot];
    public State this[Spot spot] => _states[IndexOf(spot)];
    public IEnumerable<string> Kept => _kept;

    private static readonly Dictionary<Spot, int> kIndex = Spots.All.Select((s, i) => (s, i)).ToDictionary(p => p.s, p => p.i);
    private static int IndexOf(Spot s) => kIndex[s];

    /// <summary>Starts over for a game file, with the things it is known to have had.</summary>
    public void Start(IEnumerable<string> kept)
    {
        _kept.Clear();
        _kept.UnionWith(kept);
        Array.Clear(_states);
    }

    /// <summary>Works everything out again. <paramref name="changed"/>: anything is different;
    /// the result: the spots that have just come in reach.</summary>
    /// <param name="taken">The Randomizer's places taken, when the game file is one of its own: those count, not what Link holds.</param>
    public List<Spot> Update(Save save, out bool changed, HashSet<string> taken = null)
    {
        Save = save;
        changed = false;
        var fresh = new List<Spot>();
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
            if (now == State.InReach && _states[i] == State.Locked) fresh.Add(spot);
            _states[i] = now;
            changed = true;
        }
        return fresh;
    }

    public int Count(State state, Kind? kind = null) =>
        Spots.All.Where((s, i) => _states[i] == state && (kind == null || s.Kind == kind)).Count();
}
