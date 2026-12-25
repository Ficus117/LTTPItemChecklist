using Microsoft.Xna.Framework.Input;
using Triforge.Api;

namespace ItemMapChecklist;

/// <summary>A key or a button as the player reads it on the device in use; null: none.</summary>
internal static class Names
{
    public static string Key(string name) => name switch
    {
        "MouseLeft" => "Left click", "MouseRight" => "Right click", "MouseMiddle" => "Middle click", "Mouse4" => "Mouse 4", "Mouse5" => "Mouse 5",
        _ => Enum.TryParse(name, out Keys k) && k != Keys.None ? ControlInput.OfKey(k).Name : null,
    };

    public static string Pad(string name)
    {
        // Xbox, PlayStation, Nintendo
        string Of(string xbox, string sony, string nintendo) => Device.Kind switch { DeviceKind.PlayStation => sony, DeviceKind.Nintendo => nintendo, _ => xbox };
        return name switch
        {
            null or "" => null,
            "L3" => Of("LS", "L3", "LS"), "R3" => Of("RS", "R3", "RS"),
            "Lb" => Of("LB", "L1", "L"), "Rb" => Of("RB", "R1", "R"), "L2" => Of("LT", "L2", "ZL"), "R2" => Of("RT", "R2", "ZR"),
            _ => ControlInput.OfController(name)?.Name,
        };
    }

    /// <summary>The one of the console's buttons that has this controller button (its picture can then be drawn), or none.</summary>
    public static Triforge.Api.Buttons Console(string pad) =>
        string.IsNullOrEmpty(pad) || ControlInput.OfController(pad) is not { } input ? Triforge.Api.Buttons.None
        : Game.Controls.All.FirstOrDefault(b => input.Equals(Game.Controls.Controller(b)));
}
