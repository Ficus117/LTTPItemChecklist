using Microsoft.Xna.Framework.Input;
using Triforge.Api;

namespace ItemMapChecklist;

public enum DeviceKind { Keyboard, Xbox, PlayStation, Nintendo, Touch }

/// <summary>
/// What the player is using now: the last of the keyboard or mouse, or a controller, to do something (the rules of the
/// engine's own key help, which a mod cannot read). Until something is used, a connected controller counts.
/// </summary>
internal static class Device
{
    private static DeviceKind? s_kind;
    private static KeyboardState s_keys;
    private static MouseState s_mouse;
    private static bool s_primed;

    public static DeviceKind Kind => s_kind ?? DeviceKind.Keyboard;
    public static bool IsController => Kind is DeviceKind.Xbox or DeviceKind.PlayStation or DeviceKind.Nintendo;

    /// <summary>Looks at the devices, each picture.</summary>
    public static void Poll()
    {
        if (Game.Controls.ByTouch) { s_kind = DeviceKind.Touch; return; }
        if (s_kind == DeviceKind.Touch) s_kind = null;
        var keys = Keyboard.GetState();
        string used = null, connected = null;
        for (int i = 0; i < 4; i++)
        {
            var pad = GamePad.GetState(i);
            if (!pad.IsConnected) continue;
            if (Used(pad)) { used = NameOf(i); break; }
            if (s_kind == null) connected ??= NameOf(i);
        }
        // a controller the system does not know: the game's buttons held with no key down
        if (used == null && keys.GetPressedKeyCount() == 0 && Game.Controls.Held != 0) used = "";
        Update(keys, Mouse.GetState(), used, connected);
    }

    private static string NameOf(int pad) => GamePad.GetCapabilities(pad).DisplayName ?? "";

    /// <summary>The rule itself: <paramref name="used"/> is the name of the controller used now, null for none.</summary>
    internal static void Update(KeyboardState keys, MouseState mouse, string used, string connected)
    {
        if (!s_primed)
        {
            s_primed = true;
            s_keys = keys;
            s_mouse = mouse;
        }
        bool typed = keys.GetPressedKeys().Any(k => !s_keys.IsKeyDown(k));
        // (a few pixels are a table knocked, not a hand on the mouse)
        bool pointed = Math.Abs(mouse.X - s_mouse.X) + Math.Abs(mouse.Y - s_mouse.Y) > 6 || mouse.ScrollWheelValue != s_mouse.ScrollWheelValue
            || mouse.LeftButton == ButtonState.Pressed && s_mouse.LeftButton == ButtonState.Released;
        if (used != null) s_kind = KindOf(used);
        else if (typed || pointed) s_kind = DeviceKind.Keyboard;
        else if (s_kind == null && connected != null) s_kind = KindOf(connected);
        s_keys = keys;
        s_mouse = mouse;
    }

    private static bool Used(GamePadState pad) =>
        pad.Buttons != default || pad.DPad != default
        || pad.ThumbSticks.Left.Length() > 0.5f || pad.ThumbSticks.Right.Length() > 0.5f || pad.Triggers.Left > 0.5f || pad.Triggers.Right > 0.5f;

    internal static DeviceKind KindOf(string name)
    {
        bool Has(params string[] words) => words.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase));
        return Has("ps3", "ps4", "ps5", "playstation", "dualshock", "dualsense", "sony") ? DeviceKind.PlayStation
            : Has("nintendo", "switch", "joy-con", "joycon", "pro controller") ? DeviceKind.Nintendo : DeviceKind.Xbox;
    }

    /// <summary>What opens the checklist, as the device in use names it ("T", "LS", "L3"); null: nothing on it does.</summary>
    public static string OpenKey(Options options) => Kind switch
    {
        DeviceKind.Touch => null,
        DeviceKind.Keyboard => options.Key == Keys.None ? null : options.Key.ToString(),
        _ => options.Pad == "" ? null : Kind == DeviceKind.PlayStation ? "L3" : "LS",
    };
}
