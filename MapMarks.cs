using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace ItemMapChecklist;

/// <summary>The marks on the game's world map (X outdoors, and the flute's map), in both worlds: drawn over it at a steady
/// size whatever its zoom, or, should the map's camera not be readable, painted into it.</summary>
internal sealed class MapMarks
{
    private const int World = 4096;   // the world's width and height, pixels
    private readonly List<(int X, int Y, bool Dark)> _shown = new();
    private readonly List<Mark> _marks = new();
    private readonly List<SeedDoor> _doors = new();
    private readonly MapView _view = new();
    private bool _painted;

    /// <summary>A mark: its true place (world pixels), how far it stands aside for others (its own pixels), whether that is
    /// for another mark of the very same place (then it does at every zoom).</summary>
    private readonly record struct Mark(Kind Kind, bool Locked, bool Dark, Vector2 At, Vector2 Aside, bool Shared);
    private readonly Dictionary<Place, (int X, int Y)> _where = new();
    private OverworldPlaces _data;

    /// <summary>Puts these marks in place of the ones shown. Kinds are given most important first.</summary>
    /// <param name="chests">The items are shuffled: every mark is a chest, whatever lies there in the original game.</param>
    public void Show(IEnumerable<(Spot Spot, bool Locked)> marks, bool chests = false)
    {
        Clear();
        var map = Game.World.Map;
        int scale = map.Scale, size = Icons.Size, last = World / scale - size;
        var taken = new List<(int X, int Y, bool Dark)>();
        var places = new HashSet<Place>();
        _painted = !_view.Works;
        // two things of one kind at one door are one mark
        foreach (var (spot, locked) in marks.OrderBy(m => m.Locked).DistinctBy(m => (m.Spot.Place, chests ? Kind.Item : m.Spot.Kind)))
        {
            bool dark = spot.Place.Dark;
            var (wx, wy) = Locate(spot.Place);
            int x0 = wx / scale - size / 2, y0 = wy / scale - size / 2;
            (int X, int Y) Moved((int X, int Y) by) => (Math.Clamp(x0 + by.X, 0, last), Math.Clamp(y0 + by.Y, 0, last));
            bool Free((int X, int Y) at) => !taken.Any(t => t.Dark == dark && Math.Abs(t.X - at.X) < size && Math.Abs(t.Y - at.Y) < size);
            // the nearest free place; none (never seen): over the others
            var (x, y) = kNudges.Select(Moved).Where(Free).DefaultIfEmpty(Moved((0, 0))).First();
            taken.Add((x, y, dark));
            var kind = chests ? Kind.Item : spot.Kind;
            _marks.Add(new Mark(kind, locked, dark, new Vector2(wx, wy), new Vector2(x - x0, y - y0), !places.Add(spot.Place)));
            if (!_painted) continue;
            map.SetPicture(x * scale, y * scale, Icons.Image(kind, locked), 0, dark);
            _shown.Add((x * scale, y * scale, dark));
        }
    }

    /// <summary>Puts the Randomizer's doors in place of the marks shown: a chest each, with how many places are in reach behind it.</summary>
    public void Show(IEnumerable<SeedDoor> doors)
    {
        Clear();
        _painted = !_view.Works;
        var map = Game.World.Map;
        int scale = map.Scale, half = Icons.Size / 2, last = World / scale - Icons.Size;
        foreach (var door in doors)
        {
            _doors.Add(door);
            if (!_painted) continue;
            int x = Math.Clamp(door.X / scale - half, 0, last) * scale, y = Math.Clamp(door.Y / scale - half, 0, last) * scale;
            map.SetPicture(x, y, Icons.Image(Kind.Item, door.Count(State.InReach) == 0), 0, door.Dark);
            _shown.Add((x, y, door.Dark));
        }
    }

    // The doors as chests: those that would lie over one another are one, with the places of all. As the map comes nearer
    // they part. The first of them (the one with the most places) keeps its place, so that they don't slide about.
    private void DrawDoors(UiPainter p, Func<float, float, Vector2?> place, int pixel, Rectangle? within)
    {
        bool dark = Game.World.Map.IsDarkWorld;
        int size = pixel * Icons.Size;
        var groups = new List<(Vector2 At, int Reach)>();
        foreach (var door in _doors.Where(d => d.Dark == dark).OrderBy(d => d.Count(State.InReach) == 0))
        {
            if (place(door.X, door.Y) is not { } at) continue;
            int reach = door.Count(State.InReach), near = groups.FindIndex(g => Math.Abs(g.At.X - at.X) < size * 1.15f && Math.Abs(g.At.Y - at.Y) < size * 1.15f);
            if (near < 0) groups.Add((at, reach));
            else groups[near] = (groups[near].At, groups[near].Reach + reach);
        }
        for (int i = groups.Count - 1; i >= 0; i--)    // (the most important last, over the others)
        {
            var (at, reach) = groups[i];
            var box = new Rectangle((int)MathF.Round(at.X - size / 2f), (int)MathF.Round(at.Y - size / 2f), size, size);
            if (within is { } view && !box.Intersects(view)) continue;
            p.Pixels(Icons.Size, Icons.Size, Icons.Pixels(Kind.Item, reach == 0), box);
            if (reach < 2) continue;
            // how many, on the chest's lower corner
            string count = reach.ToString();
            var letters = within != null ? UiTextSize.Large : UiTextSize.Small;    // (the whole screen's map is written smaller than the panel)
            float line = p.LineHeight(letters), wide = p.Measure(count, letters).X + 6 * p.S;
            var tag = new Rectangle((int)(box.Right - size * 0.3f), (int)(box.Bottom - line * 0.75f), (int)wide, (int)(line * 0.95f));
            // (at the world's right edge: the other corner, or the number would be cut)
            if (tag.Right > (within?.Right ?? place(World, 0)?.X ?? float.MaxValue)) tag.X = (int)(box.X + size * 0.3f) - tag.Width;
            p.Fill(tag, new Color(20, 14, 8) * 0.9f);
            p.TextCentered(count, tag.Center.X, tag.Y + (tag.Height - line) / 2, UiTheme.GoldLight, letters);
        }
    }

    public void Clear()
    {
        _doors.Clear();
        var map = Game.World.Map;
        foreach (var (x, y, dark) in _shown)
            map.ClearPicture(x, y, Icons.Size * map.Scale, Icons.Size * map.Scale, dark);
        _shown.Clear();
        _marks.Clear();
    }

    /// <summary>Draws the marks over the map, each picture. They grow a little as the map zooms in, up to twice their size.
    /// False: they can no longer be drawn so, <see cref="Show"/> has to paint them.</summary>
    public bool Draw(UiPainter p)
    {
        if (_painted || _marks.Count + _doors.Count == 0) return true;
        if (!_view.Read(p, out var place, out float shown, out float zoom)) return _view.Works;
        bool dark = Game.World.Map.IsDarkWorld;
        int pixel = PixelSize(p.GameScale, zoom), size = pixel * Icons.Size;
        p.Alpha = shown;
        p.Clip(p.GameView);
        DrawDoors(p, place, pixel, p.GameView);
        // locked ones first, under the others
        foreach (var mark in _marks.Where(m => m.Dark == dark).OrderByDescending(m => m.Locked))
        {
            if (place(mark.At.X, mark.At.Y) is not { } at) continue;
            at += mark.Aside * pixel / (mark.Shared ? 1 : Math.Max(1, zoom));    // (there is room as the map comes nearer)
            var box = new Rectangle((int)MathF.Round(at.X - size / 2f), (int)MathF.Round(at.Y - size / 2f), size, size);
            if (box.Intersects(p.GameView))
                p.Pixels(Icons.Size, Icons.Size, Icons.Pixels(mark.Kind, mark.Locked), box);
        }
        p.Clip(null);
        p.Alpha = 1;
        return true;
    }

    /// <summary>Draws the marks on the map of the panel beside the game, of the same world. <paramref name="place"/>: from a world
    /// point to its place there.</summary>
    public void DrawOnPanel(UiPainter p, Func<float, float, Vector2> place)
    {
        if (_marks.Count + _doors.Count == 0) return;
        bool dark = Game.World.Map.IsDarkWorld;
        int pixel = Math.Max(1, (int)MathF.Round(1.6f * p.S)), size = pixel * Icons.Size;
        DrawDoors(p, (x, y) => place(x, y), pixel, null);
        // how far the map is zoomed in, from a mark's room on it: aside as much as is needed, never further than at its smallest
        float apart = (place(16, 0).X - place(0, 0).X) / pixel;
        foreach (var mark in _marks.Where(m => m.Dark == dark).OrderByDescending(m => m.Locked))
        {
            var at = place(mark.At.X, mark.At.Y) + mark.Aside * pixel * (mark.Shared ? 1 : 1 / Math.Max(1, apart));
            p.Pixels(Icons.Size, Icons.Size, Icons.Pixels(mark.Kind, mark.Locked), new Rectangle((int)MathF.Round(at.X - size / 2f), (int)MathF.Round(at.Y - size / 2f), size, size));
        }
    }

    /// <summary>The window pixels of one of a mark's own pixels.</summary>
    internal static int PixelSize(float gameScale, float zoom) =>
        Math.Max(1, (int)MathF.Round(0.85f * gameScale * Math.Clamp(MathF.Pow(zoom, 0.25f), 1, 2)));

    // Where a mark goes when its place is taken: around it, the nearest first (sideways before up and down).
    private static readonly (int X, int Y)[] kNudges = Enumerable.Range(-14, 29)
        .SelectMany(x => Enumerable.Range(-14, 29).Select(y => (x, y)))
        .OrderBy(p => p.x * p.x + p.y * p.y).ThenBy(p => Math.Abs(p.y)).ThenBy(p => -p.x)
        .ToArray();

    /// <summary>A place's world pixel: its door or heart piece in the player's own game data, else the place written here.</summary>
    public (int X, int Y) Locate(Place p)
    {
        if (_where.TryGetValue(p, out var at)) return at;
        return _where[p] = FromData(p) ?? ((int)(p.MapX / 100 * World), (int)(p.MapY / 100 * World));
    }

    private (int X, int Y)? FromData(Place p)
    {
        try
        {
            _data ??= new OverworldPlaces(Game.Data.Assets);
            if (p.Room >= 0)
                foreach (var d in _data.Entrances.Concat(_data.Holes))
                    if (d.Area == p.Area && d.Entrance < Game.World.Entrances.Count && (int)Game.World.Entrances.RoomOf((EntranceId)d.Entrance) == p.Room)
                        return At(p.Area, d.X, d.Y);
            if (p.HeartPieceSprite)
                for (int step = 2; step >= 0; step--)
                    foreach (var s in _data.Sprites(p.Area, step))
                        if (s.Type == (int)SpriteId.HeartPiece)
                            return At(p.Area, s.X, s.Y);
        }
        catch (Exception ex)
        {
            Game.Log.Write("ItemMapChecklist", $"area 0x{p.Area:X2}: its place could not be read, the written one is used ({ex.Message})");
        }
        return null;
    }

    // a tile (16 pixels) of an area: its middle, in world pixels
    private static (int, int) At(int area, int x, int y) => ((area & 7) * 512 + x * 16 + 8, (area >> 3 & 7) * 512 + y * 16 + 8);

    /// <summary>Compares the written places with the game data's: a line for each that is not found, or far off.</summary>
    public IEnumerable<string> SelfCheck()
    {
        foreach (var spot in Spots.All.DistinctBy(s => s.Place))
        {
            var p = spot.Place;
            if (p.Room < 0 && !p.HeartPieceSprite) continue;
            if (FromData(p) is not { } at)
                yield return $"{spot.Id}: not found in the game data, the written place is used";
            else if (Math.Max(Math.Abs(at.X - p.MapX / 100 * World), Math.Abs(at.Y - p.MapY / 100 * World)) is var off && off > 256)
                yield return $"{spot.Id}: {off:0} pixels from the written place (the game data's is used)";
        }
    }
}
