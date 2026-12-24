using System.Reflection;
using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace ItemMapChecklist;

/// <summary>
/// Where a point of the world shows on the map now, in window pixels, whatever its zoom.
/// The Original maps: the API's Map.ScreenPoint. The Real world and Parchment maps have a camera of their own that the
/// API does not give, so it is read from the engine by name (public types of Triforge 1.0.0); should a later version
/// move them, <see cref="Works"/> turns false and the marks are painted into the map as before.
/// </summary>
internal sealed class MapView
{
    private readonly Func<object> _texture, _zoom, _pan, _amount, _running, _keep, _keptZoom, _keptPan, _keptPlane, _env;
    private FieldInfo _ppu, _plane, _side, _fade;

    /// <summary>The engine's camera can be read.</summary>
    public bool Works { get; private set; }

    public MapView()
    {
        try
        {
            static Func<object> Of(string type, string name)
            {
                var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(type)).FirstOrDefault(x => x != null) ?? throw new MissingMemberException(type);
                const BindingFlags f = BindingFlags.Public | BindingFlags.Static;
                if (t.GetProperty(name, f) is { } p) return () => p.GetValue(null);
                if (t.GetField(name, f) is { } v) return () => v.GetValue(null);
                throw new MissingMemberException(type, name);
            }
            const string art = "Triforge.Host.Rendering.WorldMapArt", cam = "Triforge.Host.Rendering.WorldMapCamera", zoom = "Triforge.Host.Rendering.WorldMapZoom";
            _texture = Of(art, "Texture");
            _zoom = Of(cam, "Zoom"); _pan = Of(cam, "Pan");
            _amount = Of(zoom, "Amount"); _running = Of(zoom, "Running"); _keep = Of(zoom, "KeepMap");
            _keptZoom = Of(zoom, "CameraZoom"); _keptPan = Of(zoom, "CameraPan"); _keptPlane = Of(zoom, "Mode7");
            _env = Of("Triforge.ZeldaGame.ZeldaRtl", "Env");
            Works = true;
        }
        catch (Exception ex) { Game.Log.Warning("ItemMapChecklist", "the map's camera could not be read, the marks grow with the map: " + ex.Message); }
    }

    /// <summary>This picture's map: how a world point goes to the window, how much its marks show (0-1), and how far it is
    /// zoomed in (1: the whole world). False: no map on the screen.</summary>
    public bool Read(UiPainter p, out Func<float, float, Vector2?> place, out float shown, out float zoom)
    {
        place = null;
        shown = zoom = 0;
        if (!Works || p.GameView.Width <= 0) return false;
        try
        {
            if (_texture() == null)
            {
                if (!Game.World.Map.IsOpen) return false;
                shown = Math.Clamp((Game.Memory.INIDISP_copy & 0x80) != 0 ? 0 : (Game.Memory.INIDISP_copy & 15) / 15f, 0, 1);
                // the game's own two views: the whole world, or close on Link
                zoom = (Game.Memory.overworld_map_flags & 0x7f) == 0 ? 1f : 4f;
                place = (x, y) => Game.World.Map.ScreenPoint((int)x, (int)y, out int sx, out int sy) ? p.GamePoint(sx, sy) : null;
                return shown > 0;
            }
            object env = _env();
            _ppu ??= env.GetType().GetField("ppu");
            object ppu = _ppu.GetValue(env);
            _plane ??= ppu.GetType().GetField("m7Frame");
            _side ??= ppu.GetType().GetField("extraLeftRight");
            _fade ??= ppu.GetType().GetField("enhFade");
            bool keep = (bool)_keep();
            var m = (float[])(keep ? _keptPlane() : _plane.GetValue(ppu));
            float camera = (float)(keep ? _keptZoom() : _zoom());
            var pan = (Vector2)(keep ? _keptPan() : _pan());
            float side = Convert.ToSingle(_side.GetValue(ppu));
            float up = Math.Clamp(((float)_amount() - 0.85f) / 0.15f, 0, 1);    // (as the game's own marks come in)
            shown = up * up * (3 - 2 * up) * ((bool)_running() ? 1 : (float)_fade.GetValue(ppu));
            zoom = camera * ((Game.Memory.overworld_map_flags & 0x7f) == 0 ? 1f : 4f);
            // the game's picture in its own pixels, from what the painter says of it
            float perPixel = p.GamePoint(1, 0).X - p.GamePoint(0, 0).X;
            var size = new Vector2(p.GameView.Width / perPixel, p.GameView.Height / p.GameScale);
            var view = p.GameView;
            place = (x, y) => Project(x, y, m, side, size, camera, pan) is { } uv ? new Vector2(view.X + uv.X * view.Width, view.Y + uv.Y * view.Height) : null;
            return shown > 0 && m[1] == 0 && m[2] == 0 && (m[7] > 0 || m[0] > 0);
        }
        catch (Exception ex)
        {
            Works = false;
            Game.Log.Warning("ItemMapChecklist", "the map's camera could not be read, the marks grow with the map: " + ex.Message);
            return false;
        }
    }

    /// <summary>A world point on the Real world and Parchment maps, in parts of the picture: the way of the map's
    /// shader (WorldMap.fx: Untilt, CameraView, PlaneAt) backwards. Null: behind the view.</summary>
    internal static Vector2? Project(float x, float y, float[] m, float side, Vector2 size, float zoom, Vector2 pan)
    {
        const float tilt = 0.32f, distance = 1.6f;
        // the world on the map's plane, then on the game's flat picture (its pixels)
        float px = 128 + x / 16f, py = 128 + y / 16f - m[6], a, line;
        if (m[7] > 0)    // its own perspective: 1 / a goes evenly from the first line to the last
        {
            float slope = 1 - py * (m[8] - m[7]) / 223f;
            if (slope <= 0.01f) return null;
            line = (py * m[7] - 0.5f - m[4]) / slope;
            float inverse = m[7] + (m[8] - m[7]) * line / 223f;
            if (inverse <= 0) return null;
            a = 1 / inverse;
        }
        else
        {
            a = m[0];
            line = py / a - 0.5f - m[4];
        }
        var flat = new Vector2((px - m[5]) / a + side + 0.5f - m[3] + 0.125f, line + 0.125f) / size;
        // the player's zoom and shift
        var seen = new Vector2(0.5f) + (flat - new Vector2(0.5f) - pan) * zoom;
        // the plane leaning back
        float up = 0.5f - seen.Y, sin = MathF.Sin(tilt), cos = MathF.Cos(tilt), deep = distance + up * sin;
        if (deep <= 0.05f) return null;
        return new Vector2(0.5f + (seen.X - 0.5f) * distance / deep, 0.5f - up * distance * cos / deep);
    }
}
