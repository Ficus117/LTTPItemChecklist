using Microsoft.Xna.Framework.Input;
using Triforge.Api;

namespace ItemMapChecklist;

/// <summary>The player's choices (kept for every game file).</summary>
internal sealed class Options(ModContext context)
{
    public static readonly (Keys Key, string Name)[] KeyChoices = { (Keys.T, "T"), (Keys.L, "L"), (Keys.K, "K"), (Keys.J, "J"), (Keys.None, "None") };
    public static readonly (Keys Key, string Name)[] HideKeyChoices = { (Keys.H, "H"), (Keys.G, "G"), (Keys.N, "N"), (Keys.None, "None") };
    public static readonly (string Input, string Name)[] PadChoices = { ("L3", "Left stick click"), ("", "None") };

    private bool Get(string key, bool fallback) => context.Settings.Get(key, fallback);
    private void Set<T>(string key, T value) => context.Settings.Set(key, value);

    public bool MapMarks { get => Get("mapMarks", true); set => Set("mapMarks", value); }
    public bool MapLocked { get => Get("mapLocked", false); set => Set("mapLocked", value); }
    public bool Legend { get => Get("legend", true); set => Set("legend", value); }
    public bool Cards { get => Get("cards", true); set => Set("cards", value); }
    public bool ShowLocked { get => Get("showLocked", false); set => Set("showLocked", value); }
    public bool HideGot { get => Get("hideCollected", false); set => Set("hideCollected", value); }
    public Keys HideKey { get => (Keys)context.Settings.Get("hideKey", (int)Keys.H); set => Set("hideKey", (int)value); }
    public Keys Key { get => (Keys)context.Settings.Get("key", (int)Keys.T); set => Set("key", (int)value); }
    public string Pad { get => context.Settings.Get("pad", "L3"); set => Set("pad", value); }

    /// <summary>What opens the checklist (and closes it) is held, on any device.</summary>
    public bool OpenHeld => Key != Keys.None && Game.Controls.IsHeld(ControlInput.OfKey(Key))
        || Pad != "" && ControlInput.OfController(Pad) is { } pad && Game.Controls.IsHeld(pad);

    public bool Marks(Kind kind) => Get("mark" + kind, true);
    public void Marks(Kind kind, bool on) => Set("mark" + kind, on);
}
