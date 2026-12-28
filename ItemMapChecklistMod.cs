using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace ItemMapChecklist;

/// <summary>
/// Marks on the world map what Link can get now, and keeps a checklist of the heart pieces, heart containers, items
/// and upgrades. It only reads the game: nothing of the game file changes.
/// </summary>
public sealed class ItemMapChecklistMod : Mod
{
    public override string Id => "ItemMapChecklist";
    public override string Name => "Item Map and Checklist";
    public override Version Version => new(1, 1, 6);
    public override string Author => "Ficus117";
    public override string Description =>
        "Shows on the world map the hearts, items and upgrades you can reach now, and keeps a checklist of all 78.\n" +
        "\n" +
        "ON THE MAP\n" +
        "- Marks in both worlds for what you can get with what Link has. A mark leaves once you have the thing, and new ones appear as your items open the way.\n" +
        "- A small key at the corner counts what is in reach.\n" +
        "- What you cannot reach yet stays hidden, so nothing is given away. You can show it in grey if you want the help.\n" +
        "\n" +
        "IN THE CHECKLIST (T, or a click of the left stick)\n" +
        "- 24 heart pieces, 11 heart containers, 29 items and 14 upgrades, each with its place, and a tip for many of them.\n" +
        "- Show locked items to see what each one still needs. Hide collected items to see only what is left.\n" +
        "\n" +
        "A card also tells you when something new comes in reach. Each kind of mark, the cards and the keys can be changed in Options > Mods.\n" +
        "\n" +
        "GOOD TO KNOW\n" +
        "- Made for the original game. With a seed of the Randomizer, there is a chest at every place its own tracker follows, grey while nothing there is in reach, gone once everything there is taken. With that tracker off, this mod is off in the file too, unless you change it in the settings.\n" +
        "- \"In reach\" follows the usual route without glitches. It does not check that you have the bombs or rupees a place asks for.\n" +
        "- It only reads your game file and never changes your progress.";

    private static readonly (Kind Kind, string Name)[] kKinds =
    {
        (Kind.HeartPiece, "Heart pieces"), (Kind.HeartContainer, "Heart containers"), (Kind.Item, "Items"), (Kind.Upgrade, "Upgrades"),
    };

    private readonly Tracker _tracker = new();
    private readonly MapMarks _marks = new();
    private readonly Shuffled _shuffled = new();
    private Options _options;
    private bool _playing, _quiet, _redraw, _held, _checked;
    private int _wait;
    private readonly int[,] _legend = new int[2, 4];

    public override void LoadServer(ModServer server) { }   // each player's own list: nothing shared

    public override void Load(ModContext context)
    {
        _options = new Options(context);
        if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Randomizer"))
            context.Log("the Randomizer moves the items: in its game files, a place counts as done once it was opened, whatever it held");

        Game.Events.Game.FileStarted.Subscribe(_ => Start());
        Game.Events.Game.StateLoaded.Subscribe(_ => Start());
        Game.Events.Game.Reset.Subscribe(_ => Stop());
        Game.Events.Frame.Ended.Subscribe(_ => Frame());
        // The marks belong to places of the map: the player's own HUD (Options > Video > Move the HUD) must not take them along.
        // The key to them is a part of its own, which can be moved.
        Game.Ui.Hud.AddFixed(DrawMarks);
        // On the map of the panel beside the game too (a second screen, a phone held upright), with the Triforge that has it.
        typeof(GameMap).GetMethod("DrawOnPanel")?.Invoke(Game.World.Map, new object[] { (Action<UiPainter, Func<float, float, Vector2>>)DrawPanelMarks });
        Game.Ui.Hud.Add("ItemMapChecklist.Legend", "Item map: key to the marks", DrawLegend);
        context.AddMenu("Open the checklist", () => new ChecklistScreen(_tracker, _options));
        context.AddMenu("Settings", Settings);
    }

    public override void OnSaving(ModFileData data) => data.Set("kept", _tracker.Kept.ToArray());

    private void Start()
    {
        _shuffled.Reset();
        _tracker.Start(Context.FileData.Get<string[]>("kept") ?? Array.Empty<string>());
        _playing = true;
        _quiet = true;    // what is in reach already is not news
        _redraw = true;
        _wait = 0;
    }

    private void Stop()
    {
        if (!_playing) return;
        _playing = false;
        _marks.Clear();
        _tracker.Start(Array.Empty<string>());
    }

    private void Frame()
    {
        if (!_playing) return;
        if (Game.World.Here == null) return;    // the file is loading, or the title is back

        bool held = _options.Open.Held;
        bool open = held && !_held && (Game.World.IsPlaying || Game.World.Map.IsOpen);
        _held = held;

        if (open || --_wait <= 0)
        {
            _wait = 20;    // three times a second is plenty
            Refresh();
        }
        if (open) Game.Ui.Screens.Open(new ChecklistScreen(_tracker, _options));
    }

    private void Refresh()
    {
        if (!_checked)
        {
            _checked = true;
            foreach (string line in _marks.SelfCheck()) Log(line);
        }
        _shuffled.Update(_options.WithoutTracker);
        var fresh = _tracker.Update(SaveReader.Read(), out bool changed, _shuffled);
        if (changed)
            Context.FileData.Set("kept", _tracker.Kept.ToArray());   // (goes with the save states)
        if (changed || _redraw)
        {
            _redraw = false;
            ShowMarks();
        }
        if (!_quiet && _options.Cards) Announce(fresh);
        _quiet = false;
    }

    private void ShowMarks()
    {
        Array.Clear(_legend);
        // (a seed's file: every place has its chest until all that was there is taken, grey as long as none of it is in reach)
        if (_tracker.Doors is { } doors)
        {
            foreach (var door in doors) _legend[door.Dark ? 1 : 0, (int)Kind.Item] += door.Count(State.InReach);
            _marks.Show(_options.MapMarks ? doors.Where(d => d.Places.Count > d.Count(State.Got)) : Array.Empty<SeedDoor>());
            return;
        }
        if (_tracker.Silent)
        {
            _marks.Clear();
            return;
        }
        var marks = new List<(Spot, bool)>();
        for (int i = 0; i < Spots.All.Count; i++)
        {
            var spot = Spots.All[i];
            var state = _tracker[i];
            if (!_options.MapMarks || !_tracker.IsShuffled && !_options.Marks(spot.Kind) || state == State.Got || state == State.Locked && !_options.MapLocked && !_tracker.IsShuffled) continue;
            marks.Add((spot, state == State.Locked));
            if (state == State.InReach) _legend[spot.Place.Dark ? 1 : 0, (int)(_tracker.IsShuffled ? Kind.Item : spot.Kind)]++;
        }
        _marks.Show(marks, _tracker.IsShuffled);
    }

    private static void Announce(List<Entry> fresh)
    {
        if (fresh.Count == 0) return;
        if (fresh.Count <= 2)
            foreach (var spot in fresh)
                Game.Ui.Notifications.Show(Icons.Image(spot.Kind), 0, "In reach: " + spot.Name, spot.Where);
        else
            Game.Ui.Notifications.Show(Icons.Image(fresh[0].Kind), 0, $"{fresh.Count} more things in reach",
                string.Join(", ", kKinds.Where(k => fresh.Any(f => f.Kind == k.Kind)).Select(k => $"{k.Name.ToLowerInvariant()} {fresh.Count(f => f.Kind == k.Kind)}")));
    }

    private void DrawMarks(UiPainter p)
    {
        if (!_playing) return;
        Device.Poll();
        if (!_marks.Draw(p)) _redraw = true;
    }

    private void DrawPanelMarks(UiPainter p, Func<float, float, Vector2> place)
    {
        if (_playing) _marks.DrawOnPanel(p, place);
    }

    // The map's key: what each mark is, and how many are in reach in the world shown.
    private void DrawLegend(UiPainter p)
    {
        if (!_playing || _tracker.Silent || !_options.Legend || !_options.MapMarks || !Game.World.Map.IsOpen) return;
        float s = p.S, line = Math.Max(p.LineHeight(UiTextSize.Small), 20 * s) + 4 * s;
        int world = Game.World.Map.IsDarkWorld ? 1 : 0;
        var kinds = _tracker.IsShuffled ? new[] { (Kind: Kind.Item, Name: "Places in reach") } : kKinds.Where(k => _options.Marks(k.Kind)).ToArray();
        string key = Device.OpenKey(_options);    // (of the keyboard or the controller, whichever is in use)
        const string opens = "Checklist";
        float width = kinds.Select(k => p.Measure($"{k.Name}  00", UiTextSize.Small).X).Append(key == null ? 0 : p.Measure(key + opens, UiTextSize.Small).X - 6 * s).Max() + 56 * s;
        var box = new Rectangle((int)(p.GameView.X + 12 * s), (int)(p.GameView.Y + 12 * s), (int)width, (int)(line * (kinds.Length + (key == null ? 0 : 1)) + (key == null ? 18 : 24) * s));
        p.Panel(box);
        float y = box.Y + 9 * s;
        foreach (var (kind, name) in kinds)
        {
            int icon = (int)(18 * s), count = _legend[world, (int)kind];
            p.Pixels(Icons.Size, Icons.Size, Icons.Pixels(kind, count == 0), new Rectangle((int)(box.X + 12 * s), (int)y, icon, icon));
            p.Text(name, box.X + 40 * s, y, count == 0 ? UiTheme.Dim : UiTheme.Text, UiTextSize.Small);
            p.TextRight(count.ToString(), box.Right - 12 * s, y, count == 0 ? UiTheme.Dim : UiTheme.Gold, UiTextSize.Small);
            y += line;
        }
        if (key == null) return;
        y += 5 * s;
        p.Text(opens, box.X + 18 * s + p.Key(key, box.X + 12 * s, y), y, UiTheme.Dim, UiTextSize.Small);
    }

    private const string More = " With the Keybind Manager mod, any key or button.";

    private ModMenu Settings()
    {
        Action<bool> Then(Action<bool> set) => v => { set(v); _redraw = true; _wait = 0; };
        var menu = new ModMenu("Item Map and Checklist", "The original game's places")
            .Header("World map")
            .Toggle("Marks on the map", () => _options.MapMarks, Then(v => _options.MapMarks = v), "What you can reach now, on the map of the world you are in.");
        foreach (var (kind, name) in kKinds)
            menu.Toggle(name, () => _options.Marks(kind), Then(v => _options.Marks(kind, v)), enabled: () => _options.MapMarks);
        // (what is about the Randomizer shows with it alone)
        bool randomizer = _shuffled.Installed;
        menu
            .Toggle("Locked ones too, in grey", () => _options.MapLocked, Then(v => _options.MapLocked = v), "Also marks what you cannot reach yet. It gives places away." + (randomizer ? " With a seed of the Randomizer they always show." : ""), () => _options.MapMarks)
            .Toggle("Key to the marks", () => _options.Legend, v => _options.Legend = v, "The small panel at the map's corner.", () => _options.MapMarks)
            .Header("Checklist")
            .Choice("Locked items", new[] { (false, "Hidden"), (true, "Shown") }, () => _options.ShowLocked, v => _options.ShowLocked = v, "Shown: lists what you cannot reach yet and what it needs. It gives places away.")
            .Choice("Collected items", new[] { (true, "Hidden"), (false, "Shown") }, () => _options.HideGot, v => _options.HideGot = v, "Hidden: the checklist keeps only what is left to get.")
            .Toggle("Tell me what comes in reach", () => _options.Cards, v => _options.Cards = v, "A card under the hearts when something new can be got.")
            .Choice("Key to open it", Options.KeyChoices(_options.Open.KeyName, "T", "L", "K", "J"), () => Options.Clean(_options.Open.KeyName), v => _options.SetKey("key.open", v), "Opens the checklist while you play or look at the map." + More)
            .Choice("Controller button to open it", Options.PadChoices(_options.Open.PadName, ("L3", "Left stick click")), () => Options.Clean(_options.Open.PadName), v => _options.SetKey("pad.open", v), More.Trim())
            .Choice("Key to hide collected items", Options.KeyChoices(_options.Hide.KeyName, "H", "G", "N"), () => Options.Clean(_options.Hide.KeyName), v => _options.SetKey("key.hide", v), "In the checklist." + More)
            .Choice("Controller button to hide them", Options.PadChoices(_options.Hide.PadName, ("Back", "Select")), () => Options.Clean(_options.Hide.PadName), v => _options.SetKey("pad.hide", v), "In the checklist." + More);
        if (randomizer)
            menu.Header("Randomizer").Toggle("Work without its tracker", () => _options.WithoutTracker, Then(v => _options.WithoutTracker = v),
                "On: the chests and the checklist stay in a Randomizer file even when the Randomizer's own Automatic tracker (Comfort) is off. Off: they go with it.");
        return menu;
    }
}
