using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;
using Buttons = Triforge.Api.Buttons;

namespace ItemMapChecklist;

/// <summary>The checklist: what is in reach, then what is collected (unless hidden; and, if asked, what is still locked and why).</summary>
internal sealed class ChecklistScreen(Tracker tracker, Options options) : ModHdScreen
{
    private static readonly (string Name, Kind? Kind)[] kTabs =
    {
        ("All", null), ("Heart pieces", Kind.HeartPiece), ("Containers", Kind.HeartContainer), ("Items", Kind.Item), ("Upgrades", Kind.Upgrade),
    };

    private int _tab, _row;
    private float _scroll;
    private bool _keyUp, _hideHeld = true;
    private bool _follow = true;      // the list scrolls to the chosen row (not after the wheel)
    private List<(Spot Spot, State State)> _rows;
    private readonly List<(Rectangle Box, int Tab)> _tabBoxes = new();
    private Rectangle _list, _lockedBox, _gotBox;
    private float _rowHeight = 1;

    private List<(Spot Spot, State State)> Rows => _rows ??= Spots.All
        .Where(s => kTabs[_tab].Kind is not { } k || s.Kind == k)
        .Select(s => (s, tracker[s]))
        .Where(r => r.Item2 != State.Locked || options.ShowLocked)
        .Where(r => r.Item2 != State.Got || !options.HideGot)
        .OrderBy(r => r.Item2 switch { State.InReach => 0, State.Locked => 1, _ => 2 })
        .ToList();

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
        _tab = (tab + kTabs.Length) % kTabs.Length;
        _row = 0;
        _scroll = 0;
        _follow = true;
        _rows = null;
    }

    public override void Update(UiInput input)
    {
        Device.Poll();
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
        _lockedBox = Button(p, LockedLabel, ref right, 24 * s);
        _gotBox = Button(p, GotLabel, ref right, 24 * s);
        string counts = $"{tracker.Count(State.InReach)} in reach, {tracker.Count(State.Got)} of {Spots.All.Count} collected";
        if (left + p.Measure(counts, UiTextSize.Normal).X < right)    // (big letters may leave no room: the tabs count too)
            p.Text(counts, left, 32 * s, UiTheme.Text);

        // tabs
        float x = margin, y = 84 * s, tabHeight = p.LineHeight(UiTextSize.Normal) + 14 * s;
        _tabBoxes.Clear();
        for (int i = 0; i < kTabs.Length; i++)
        {
            int got = tracker.Count(State.Got, kTabs[i].Kind), all = Spots.All.Count(t => kTabs[i].Kind == null || t.Kind == kTabs[i].Kind);
            string label = $"{kTabs[i].Name}  {got}/{all}";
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
        tracker.Count(State.Got, kTabs[_tab].Kind) == Spots.All.Count(t => kTabs[_tab].Kind is not { } k || t.Kind == k) ? "Everything here is collected!"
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
            var (spot, state) = Rows[i];
            var box = new Rectangle(_list.X, (int)y, _list.Width - (int)(14 * s), (int)(_rowHeight - 4 * s));
            p.Round(box, i == _row ? UiTheme.RowSel : UiTheme.Row, 5 * s);
            int icon = box.Height - (int)(8 * s);
            p.Pixels(Icons.Size, Icons.Size, Icons.Pixels(spot.Kind, state != State.InReach), new Rectangle(box.X + (int)(10 * s), box.Y + (int)(4 * s), icon, icon));
            var color = state == State.InReach ? UiTheme.Text : UiTheme.Dim;
            float x = box.X + icon + 22 * s, ty = box.Y + 5 * s, right = box.Right - 40 * s;
            x += p.Text(Title(spot), x, ty, i == _row ? UiTheme.GoldLight : color) + 14 * s;
            p.Text(p.Ellipsis(spot.Where, Math.Max(0, right - x), UiTextSize.Small), x, ty + 3 * s, UiTheme.Dim, UiTextSize.Small);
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
            var (spot, state) = Rows[_row];
            y += p.Paragraph(Title(spot), x, y, w, UiTheme.Gold, UiTextSize.Large) + 6 * s;
            y += p.Paragraph(spot.Where, x, y, w, UiTheme.Text) + 4 * s;
            y += p.Paragraph(spot.Place.Dark ? "Dark World" : "Light World", x, y, w, UiTheme.Dim, UiTextSize.Small) + 14 * s;
            y += p.Paragraph(state switch { State.Got => "Collected", State.InReach => "In reach now", _ => "Still needs:" }, x, y, w,
                state switch { State.Got => UiTheme.Ok, State.InReach => UiTheme.Gold, _ => UiTheme.Warn }) + 4 * s;
            if (state == State.Locked)
                foreach (string need in spot.Need.Missing(tracker.Save))
                    y += p.Paragraph("- " + need, x, y, w, UiTheme.Text) + 2 * s;
            if (spot.Tip != "" && state != State.Got)
                p.Paragraph(spot.Tip, x, y + 10 * s, w, UiTheme.HelpText);
        }
        // what the list leaves out
        int locked = tracker.Count(State.Locked, kTabs[_tab].Kind), got = tracker.Count(State.Got, kTabs[_tab].Kind);
        string hidden = string.Join(", ", new[] { locked > 0 && !options.ShowLocked ? $"{locked} still out of reach" : null, got > 0 && options.HideGot ? $"{got} collected" : null }.Where(t => t != null));
        if (hidden != "")
            p.Paragraph("Hidden: " + hidden, x, r.Bottom - p.LineHeight(UiTextSize.Small) - 14 * s, w, UiTheme.Dim, UiTextSize.Small, 1);
    }

    private string Title(Spot spot) => spot.Count == null ? spot.Name : $"{spot.Name}  {spot.Count(tracker.Save)}";
}
