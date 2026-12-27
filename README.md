# Item Map and Checklist

A mod for [Triforge](https://github.com/Lejiww/Triforge) 1.0.4 (modding API 14.4), for the original, not shuffled game.

- **On the world map** (X outdoors): a mark for every heart piece, heart container, item and upgrade you can reach
  *now* with what Link has. The marks keep a steady size as you zoom. A mark leaves once you have the thing; new ones appear as items open the way.
- **The checklist** (T, or a click of the left stick; also in Options > Mods): 24 heart pieces, 11 heart containers,
  29 items and 14 upgrades, with tabs. In reach first, then got. **Show locked items** (Enter) adds what is
  still locked and what it needs; **Hide locked items** takes it away again.
  **Hide collected items** (H, or Select on a controller) leaves only what is left to get.
- **Your own keys**: with the [Keybind Manager](https://github.com/Ficus117/TriforgeKeybinder) mod (0.4.1 or later), both keys take
  any key, mouse button or controller button, and you are warned when one is used twice. It is not needed.
- **Key names** follow what you are using: T with the keyboard or mouse, LS (L3 on PlayStation) with a controller.
- **Move the HUD** (Options > Video): the key to the marks is a part you can move. The marks stay on their places.
- **A card** under the hearts says what has just come in reach.

It only reads the game file; it never changes it.

![The checklist](docs/checklist.png)

## Install

**[Download ItemMapChecklist-1.1.5.tfmod](https://github.com/Ficus117/LTTPItemChecklist/raw/main/download/ItemMapChecklist-1.1.5.tfmod)**

In the Triforge launcher: **My mods** > **+ Add a .tfmod** > `ItemMapChecklist-1.1.5.tfmod`, then **Install...** and
tick a profile.

## Settings (Options > Mods > Item Map and Checklist)

Each kind of mark on or off, locked places in grey, the map's key panel, the cards, the keys and the controller buttons
(a few choices; any of them with the Keybind Manager).

## Good to know

- "In reach" follows the usual no-glitch route. Bombs and rupees are not counted: the tips say when you need them.
- With a seed of the Randomizer, every mark is a chest, and all the places of its tracker are followed. There is a chest at
  each position, grey while nothing there is in reach; it leaves when everything there is taken, whatever it was. With the Randomizer's Automatic tracker
  off, this mod is off in that file too, unless "Work without its tracker" is on in the settings (shown with the Randomizer).
- Places come from your own game data (doors, heart pieces). People, tablets and dig spots use places written in
  `Spots.cs`; `Mods/mods.log` names any door it could not find.

## Change it

| File | What is in it |
|---|---|
| `Spots.cs` | Every tracked thing: name, place, tip, what it needs, how it counts as got |
| `Needs.cs` | The rules: which items open which regions |
| `Icons.cs` | The marks, drawn as text |
| `Shuffled.cs` | A game file of the Randomizer: its places by door, and which are taken or in reach |
| `MapMarks.cs`, `ChecklistScreen.cs` | The map and the checklist |
| `ModKey.cs` | The keys, open to the Keybind Manager (its own file, unchanged) |
| `Device.cs`, `Names.cs` | Which device is in use, and what it calls each key |
| `MapView.cs` | Where a place of the world is on the screen as the map zooms. The one part that reads the engine past its API |

Build on Windows with the .NET 9 SDK: `dotnet build` (it asks where Triforge is), then
`dotnet publish -p:PublishProfile=Triforge` makes the `.tfmod`.

## License

MIT, see [LICENSE](LICENSE). The build files come from Triforge's mod template, by Lejiww
([THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)).

Fan-made, and not linked to Nintendo in any way. No ROM and no file of the game is here: you need your own copy.
