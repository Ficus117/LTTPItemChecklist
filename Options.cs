using Microsoft.Xna.Framework.Input;
using Triforge.Api;

namespace ItemMapChecklist;

/// <summary>The player's choices (kept for every game file).</summary>
internal sealed class Options(ModContext context)
{
    /// <summary>The keys, which the Keybind Manager lists too when it is installed (ModKey.cs). Versions up to 1.0.2 kept them as "key", "pad" and "hideKey": what was chosen there is where they start.</summary>
    public readonly ModKey Open = new(context, "open", "Open the checklist", (Keys)context.Settings.Get("key", (int)Keys.T), context.Settings.Get("pad", "L3"));
    public readonly ModKey Hide = new(context, "hide", "Hide collected items", (Keys)context.Settings.Get("hideKey", (int)Keys.H), "Back", "ItemMapChecklist");

    private bool Get(string key, bool fallback) => context.Settings.Get(key, fallback);
    private void Set<T>(string key, T value) => context.Settings.Set(key, value);

    public bool MapMarks { get => Get("mapMarks", true); set => Set("mapMarks", value); }
    public bool MapLocked { get => Get("mapLocked", false); set => Set("mapLocked", value); }
    public bool Legend { get => Get("legend", true); set => Set("legend", value); }
    public bool Cards { get => Get("cards", true); set => Set("cards", value); }
    /// <summary>In a Randomizer file, on even when the Randomizer's own tracker is off.</summary>
    public bool WithoutTracker { get => Get("withoutTracker", false); set => Set("withoutTracker", value); }
    public bool ShowLocked { get => Get("showLocked", false); set => Set("showLocked", value); }
    public bool HideGot { get => Get("hideCollected", false); set => Set("hideCollected", value); }

    /// <summary>Changes one of the keys, as the Keybind Manager does ("key.open", "pad.hide"...).</summary>
    public void SetKey(string which, string name) => Set(which, name);

    /// <summary>A few choices for the settings, with the present one when it is another (chosen in the Keybind Manager).</summary>
    public static (string, string)[] KeyChoices(string now, params string[] keys) => Choices(now, keys.Select(k => (k, k)), Names.Key);
    public static (string, string)[] PadChoices(string now, params (string, string)[] buttons) => Choices(now, buttons, Names.Pad);

    private static (string, string)[] Choices(string now, IEnumerable<(string Input, string Name)> usual, Func<string, string> name)
    {
        var all = usual.Append(("", "None")).ToList();
        if (Clean(now) is var n && all.All(c => c.Item1 != n)) all.Add((n, name(n)));
        return all.ToArray();
    }

    public static string Clean(string name) => name is null or "None" ? "" : name;

    public bool Marks(Kind kind) => Get("mark" + kind, true);
    public void Marks(Kind kind, bool on) => Set("mark" + kind, on);
}
