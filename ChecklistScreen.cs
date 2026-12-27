using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;
using Buttons = Triforge.Api.Buttons;

namespace ItemMapChecklist;

/// <summary>The checklist: what is in reach, then what is collected (unless hidden; and, if asked, what is still locked and why).</summary>
internal sealed class ChecklistScreen(Tracker tracker, Options options) : ModHdScreen
{
    private static readonly (string Name, Func<Entry, bool> Has)[] kThings =
    {
        ("All", _ => true), ("Heart pieces", e => e.Kind == Kind.HeartPiece), ("Containers", e => e.Kind == Kind.HeartContainer), ("Items", e => e.Kind == Kind.Item), ("Upgrades", e => e.Kind == Kind.Upgrade),
    };
    // (what a place of the Randomizer's holds is not known: the lists go by where it is)
    private static readonly (string Name, Func<Entry, bool> Has)[] kWheres =
    {
        ("All", _ => true), ("Light World", e => !e.Dark && !e.Dungeon), ("Dark World", e => e.Dark && !e.Dungeon), ("Dungeons", e => e.Dungeon),
    };

    private (string Name, Func<Entry, bool> Has)[] Tabs => !tracker.IsShuffled ? kThings : tracker.Doors != null ? kWheres : kWheres[..3];
    private int Count(State state) => tracker.Entries.Count(e => e.State == state && Tabs[_tab].Has(e));

    private int _tab, _row;
    private float _scroll;
    private bool _keyUp, _hideHeld = true;
    private bool _follow = true;      // the list scrolls to the chosen row (not after the wheel)
    private List<Entry> _rows;
    private int _rowsOf = -1;
    private readonly List<(Rectangle Box, int Tab)> _tabBoxes = new();
    private Rectangle _list, _lockedBox, _gotBox;
    private float _rowHeight = 1;

    private List<Entry> Rows
    {
        get
        {
            if (_rowsOf != tracker.Version) (_rowsOf, _rows) = (tracker.Version, null);    // (on the panel the game goes on under it)
            return _rows ??= tracker.Entries
                .Where(Tabs[Math.Min(_tab, Tabs.Length - 1)].Has)
                .Where(e => e.State != State.Locked || options.ShowLocked)
                .Where(e => e.State != State.Got || !options.HideGot)
                .OrderBy(e => e.State switch { State.InReach => 0, State.Locked => 1, _ => 2 })
                .ToList();
        }
    }

    private string LockedLabel => options.ShowLocked ? "Hide locked items" : "Show locked items";

    private string GotLabel => options.HideGot ? "Show collected items" : "Hide collected items";

    private void SwitchGot()
    {
        options.HideGot = !options.HideGot;
        Tab(_tab);
    }

    private void SwitchLocked()
    {
        options.ShowLocked = !options.ShowLocked;
        Tab(_tab);
    }

    private void Tab(int tab)
    {
        _tab = (tab + Tabs.Length) % Tabs.Length;
        _row = 0;
        _scroll = 0;
        _follow = true;
        _rows = null;
    }

    public override void Update(UiInput input)
    {
        Device.Poll();
        _tab = Math.Min(_tab, Tabs.Length - 1);
        bool key = options.Open.Held;
        if (input.Back || key && _keyUp) { Close(); return; }
        if (!key) _keyUp = true;    // the press that opened it is over: the next one closes it
        if (input.PrevTab || input.Left) Tab(_tab - 1);
        if (input.NextTab || input.Right) Tab(_tab + 1);
        if (input.Confirm && !input.Click) SwitchLocked();
        bool hide = options.Hide.Held;
        if (hide && !_hideHeld || input.Select && Device.Kind == DeviceKind.Touch) SwitchGot();    // (Select of the buttons on a touch screen)
        _hideHeld = hide;

        int page = Math.Max(1, (int)(_list.Height / _rowHeight) - 1), before = _row;
        if (input.Up) _row--;
        if (input.Down) _row++;
        if (input.PageUp) _row -= page;
        if (input.PageDown) _row += page;
        _row = Math.Clamp(_row, 0, Math.Max(0, Rows.Count - 1));
        if (_row != before) _follow = true;

        if (input.Wheel != 0) { _scroll -= input.Wheel * _rowHeight * 2; _follow = false; }
        if (input.Click)
        {
            if (_lockedBox.Contains(input.Mouse)) { SwitchLocked(); return; }
            if (_gotBox.Contains(input.Mouse)) { SwitchGot(); return; }
            foreach (var (box, tab) in _tabBoxes)
                if (box.Contains(input.Mouse)) { Tab(tab); return; }
            if (_list.Contains(input.Mouse))
            {
                int row = (int)((input.Mouse.Y - _list.Y + _scroll) / _rowHeight);
                if (row >= 0 && row < Rows.Count) _row = row;
            }
        }
        if (_list.Height <= 0) return;    // not drawn yet: its size is not known
        float most = Math.Max(0, Rows.Count * _rowHeight - _list.Height);
        if (_follow) _scroll = Math.Min(Math.Max(_scroll, (_row + 1) * _rowHeight - _list.Height), _row * _rowHeight);
        _scroll = Math.Clamp(_scroll, 0, most);
    }

    public override void Draw(UiPainter p)
    {
        float s = p.S, margin = 40 * s;
        p.Background();
        float left = margin + p.Text("Item checklist", margin, 22 * s, UiTheme.Gold, UiTextSize.Title) + 24 * s, right = p.Width - margin;
        if (tracker.Silent)
        {
            _tabBoxes.Clear();
            _list = _lockedBox = _gotBox = default;
            p.Paragraph(tracker.Off ? "The Randomizer's automatic tracker is off, so the checklist is off too. Turn the tracker on under Comfort, or turn on \"Work without its tracker\" in this mod's settings." : "Working out the places of this seed...",
                margin, 100 * s, p.Width - 2 * margin, UiTheme.Text);
            p.Hints(margin, p.Height - 40 * s, (Key("back"), "Close"));
            return;
        }
        _lockedBox = Button(p, LockedLabel, ref right, 24 * s);
        _gotBox = Button(p, GotLabel, ref right, 24 * s);
        _tab = Math.Min(_tab, Tabs.Length - 1);
        string counts = $"{tracker.Entries.Count(e => e.State == State.InReach)} in reach, {tracker.Entries.Count(e => e.State == State.Got)} of {tracker.Entries.Count} {(tracker.IsShuffled ? "opened" : "collected")}";
        if (left + p.Measure(counts, UiTextSize.Normal).X < right)    // (big letters may leave no room: the tabs count too)
            p.Text(counts, left, 32 * s, UiTheme.Text);

        // tabs
        float x = margin, y = 84 * s, tabHeight = p.LineHeight(UiTextSize.Normal) + 14 * s;
        _tabBoxes.Clear();
        for (int i = 0; i < Tabs.Length; i++)
        {
            int got = tracker.Entries.Count(e => e.State == State.Got && Tabs[i].Has(e)), all = tracker.Entries.Count(Tabs[i].Has);
            string label = $"{Tabs[i].Name}  {got}/{all}";
            var box = new Rectangle((int)x, (int)y, (int)(p.Measure(label, UiTextSize.Normal).X + 28 * s), (int)tabHeight);
            p.Round(box, i == _tab ? UiTheme.Gold : UiTheme.Row, 6 * s);
            p.Text(label, box.X + 14 * s, box.Y + 7 * s, i == _tab ? UiTheme.ChosenText : UiTheme.Text);
            _tabBoxes.Add((box, i));
            x = box.Right + 8 * s;
        }

        float top = y + tabHeight + 14 * s, foot = p.Height - 56 * s;
        _rowHeight = p.LineHeight(UiTextSize.Normal) + 14 * s;
        _list = new Rectangle((int)margin, (int)top, (int)(p.Width * 0.6f - margin), (int)(foot - top));
        DrawList(p);
        DrawDetails(p, new Rectangle(_list.Right + (int)(20 * s), _list.Y, (int)(p.Width - margin) - _list.Right - (int)(20 * s), _list.Height));

        x = margin;
        y = p.Height - 40 * s;
        x += p.Hints(x, y, (Key("updown"), "Choose"), (Key("tab"), "Lists"), (Key("confirm"), LockedLabel));
        x += HideHint(p, x, y);
        p.Hints(x, y, (Key("back"), "Close"));
    }

    // a button at the right of what is there already: its place, `right` moved to its left
    private static Rectangle Button(UiPainter p, string label, ref float right, float y)
    {
        float s = p.S;
        int width = (int)(p.Measure(label, UiTextSize.Normal).X + 28 * s);
        var box = new Rectangle((int)right - width, (int)y, width, (int)(p.LineHeight(UiTextSize.Normal) + 12 * s));
        p.RoundFrame(box, UiTheme.Gold, 6 * s);
        p.Text(label, box.X + 14 * s, box.Y + 6 * s, UiTheme.Gold);
        right = box.X - 10 * s;
        return box;
    }

    // the help of the key that hides what is collected, as the device in use names it; its width
    private float HideHint(UiPainter p, float x, float y)
    {
        float s = p.S, x0 = x;
        bool pad = Device.IsController;
        var button = Device.Kind == DeviceKind.Touch ? Buttons.Select : pad ? Names.Console(options.Hide.PadName) : Buttons.None;
        if (button != Buttons.None) x += p.GameButton(button, x, y + p.LineHeight(UiTextSize.Small) / 2);
        else if ((pad ? Names.Pad(options.Hide.PadName) : Names.Key(options.Hide.KeyName)) is { } name) x += p.Key(name, x, y);
        else return 0;
        x += 6 * s;
        return x + p.Text(GotLabel, x, y, UiTheme.Dim, UiTextSize.Small) + 20 * s - x0;
    }

    private static string Key(string name) => Game.Texts.Engine["keys." + name].Text;

    private string EmptyText =>
        Count(State.Got) == tracker.Entries.Count(Tabs[_tab].Has) ? "Everything here is collected!"
        : "Nothing in reach here now. Play on, and this list fills up.";

    private void DrawList(UiPainter p)
    {
        float s = p.S;
        if (Rows.Count == 0)
        {
            p.Paragraph(EmptyText, _list.X, _list.Y + 8 * s, _list.Width, UiTheme.Dim);
            return;
        }
        p.Clip(_list);
        for (int i = 0; i < Rows.Count; i++)
        {
            float y = _list.Y + i * _rowHeight - _scroll;
            if (y > _list.Bottom || y + _rowHeight < _list.Y) continue;
            var entry = Rows[i];
            var state = entry.State;
            var box = new Rectangle(_list.X, (int)y, _list.Width - (int)(14 * s), (int)(_rowHeight - 4 * s));
            p.Round(box, i == _row ? UiTheme.RowSel : UiTheme.Row, 5 * s);
            int icon = box.Height - (int)(8 * s);
            p.Pixels(Icons.Size, Icons.Size, Icons.Pixels(entry.Kind, state != State.InReach), new Rectangle(box.X + (int)(10 * s), box.Y + (int)(4 * s), icon, icon));
            var color = state == State.InReach ? UiTheme.Text : UiTheme.Dim;
            float x = box.X + icon + 22 * s, ty = box.Y + 5 * s, right = box.Right - 40 * s;
            x += p.Text(entry.Name, x, ty, i == _row ? UiTheme.GoldLight : color) + 14 * s;
            p.Text(p.Ellipsis(entry.Where, Math.Max(0, right - x), UiTextSize.Small), x, ty + 3 * s, UiTheme.Dim, UiTextSize.Small);
            var c = new Vector2(box.Right - 20 * s, box.Center.Y);
            if (state == State.Got) p.Check(c, 9 * s, UiTheme.Ok);
            else if (state == State.InReach) p.Circle(c, 6 * s, UiTheme.Gold);
        }
        p.Clip(null);
        float all = Rows.Count * _rowHeight;
        if (all > _list.Height)
        {
            int w = (int)(5 * s), h = (int)(_list.Height * _list.Height / all);
            p.Fill(new Rectangle(_list.Right - w, _list.Y, w, _list.Height), UiTheme.ScrollTrack);
            p.Fill(new Rectangle(_list.Right - w, _list.Y + (int)(_scroll / all * _list.Height), w, h), UiTheme.Scroll);
        }
    }

    private void DrawDetails(UiPainter p, Rectangle r)
    {
        float s = p.S, x = r.X + 20 * s, y = r.Y + 18 * s, w = r.Width - 40 * s;
        p.Panel(r);
        if (_row < Rows.Count)
        {
            var entry = Rows[_row];
            var state = entry.State;
            y += p.Paragraph(entry.Name, x, y, w, UiTheme.Gold, UiTextSize.Large) + 6 * s;
            y += p.Paragraph(entry.Where, x, y, w, UiTheme.Text) + 4 * s;
            y += p.Paragraph(entry.Dark ? "Dark World" : "Light World", x, y, w, UiTheme.Dim, UiTextSize.Small) + 14 * s;
            y += p.Paragraph(state switch { State.Got => tracker.IsShuffled ? "Opened" : "Collected", State.InReach => "In reach now", _ => entry.Missing.Count > 0 ? "Still needs:" : "Not in reach yet, or not known" }, x, y, w,
                state switch { State.Got => UiTheme.Ok, State.InReach => UiTheme.Gold, _ => UiTheme.Warn }) + 4 * s;
            if (state == State.Locked)
                foreach (string need in entry.Missing)
                    y += p.Paragraph("- " + need, x, y, w, UiTheme.Text) + 2 * s;
            if (entry.Tip != "" && state != State.Got)
                p.Paragraph(entry.Tip, x, y + 10 * s, w, UiTheme.HelpText);
        }
        // what the list leaves out
        int locked = Count(State.Locked), got = Count(State.Got);
        string hidden = string.Join(", ", new[] { locked > 0 && !options.ShowLocked ? $"{locked} still out of reach" : null, got > 0 && options.HideGot ? $"{got} collected" : null }.Where(t => t != null));
        if (hidden != "")
            p.Paragraph("Hidden: " + hidden, x, r.Bottom - p.LineHeight(UiTextSize.Small) - 14 * s, w, UiTheme.Dim, UiTextSize.Small, 1);
    }
}
