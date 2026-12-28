namespace ItemMapChecklist;

/// <summary>
/// What the rules look at: Link's gear, the story and the flags of the game file, as plain values.
/// Reading the game is SaveReader's job; keeping this free of the API lets the rules be tested without a game.
/// </summary>
public class Save
{
    // equipment, by level (0: none)
    public int Sword, Shield, Armor, Gloves;
    public bool SwordAtSmiths;  // being tempered: Sword says nothing then (the game's number for it is above them all)
    public bool Boots, Flippers, Pearl;

    // Y items (those with levels as the game counts them)
    public int Bow;             // 1-2 bow, 3-4 silver
    public int Boomerang;       // 1 blue, 2 red
    public int Powder;          // 1 mushroom, 2 powder
    public int Flute;           // 1 shovel, 2 flute, 3 the bird is awake
    public bool Hookshot, FireRod, IceRod, Bombos, Ether, Quake, Lamp, Hammer, Net, Book, Somaria, Byrna, Cape, Mirror;
    public int Bottles;

    // story
    public int Progress;        // 0 start, 1 uncle's sword, 2 Zelda rescued, 3 Agahnim beaten
    public int Pendants;        // how many
    public bool PendantOfCourage;
    public int Crystals;        // how many
    public bool Crystal5, Crystal6;

    // upgrades with no item of their own
    public int MagicUse, BombUpgrades, ArrowUpgrades;

    // side quests
    public bool HoboBottle, MerchantBottle, ChestBottle, PurpleChest, SmithRescued;

    // the file's flags for a room (saved form, as Room.Flags) and an overworld area
    public Func<int, int> Room = _ => 0;
    public Func<int, int> Area = _ => 0;

    public bool Chest(int room, int chest) => (Room(room) >> (4 + chest) & 1) != 0;
}
