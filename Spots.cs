using static ItemMapChecklist.Needs;

namespace ItemMapChecklist;

public enum Kind { HeartPiece, HeartContainer, Item, Upgrade }

/// <summary>
/// Where a mark goes on the world map. The exact place is read from the player's own game data when it can be: a door
/// of <see cref="Area"/> leading into <see cref="Room"/>, or the heart piece lying in the area. MapX and MapY (percent
/// of the map) are used when there is neither, for people, tablets, dig spots...
/// </summary>
public sealed record Place(int Area, float MapX, float MapY, int Room = -1, bool HeartPieceSprite = false)
{
    public bool Dark => (Area & 0x40) != 0;
}

/// <summary>One thing to collect.</summary>
public sealed class Spot
{
    public string Id { get; init; }
    public Kind Kind { get; init; }
    public string Name { get; init; }
    public string Where { get; init; }
    public string Tip { get; init; } = "";
    public Place Place { get; init; }
    public Need Need { get; init; }
    public Func<Save, bool> Got { get; init; }
    /// <summary>A count shown after the name ("3 / 7"), or null.</summary>
    public Func<Save, string> Count { get; init; }
    /// <summary>Got is read from what Link holds, which he can lose or trade: once got, it stays got.</summary>
    public bool Sticky { get; init; }
}

/// <summary>Everything the mod tracks, for the original (not shuffled) game.</summary>
public static class Spots
{
    // the bits of a room's flags
    private const int LeftItem = 0x400, RightItem = 0x200, BossHeart = 0x800;
    // the bit of an overworld area's flags: its heart piece taken
    private const int AreaItem = 0x40;

    private static Spot Piece(string id, string where, Place at, Need need, Func<Save, bool> got, string tip = "") =>
        new() { Id = "piece." + id, Kind = Kind.HeartPiece, Name = "Piece of Heart", Where = where, Tip = tip, Place = at, Need = need, Got = got };

    private static Spot Heart(string id, string where, Place at, Need need, int bossRoom, string tip = "") =>
        new() { Id = "heart." + id, Kind = Kind.HeartContainer, Name = "Heart Container", Where = where, Tip = tip, Place = at, Need = need, Got = s => (s.Room(bossRoom) & BossHeart) != 0 };

    private static Spot Gear(string id, string name, string where, Place at, Need need, Func<Save, bool> got, string tip = "") =>
        new() { Id = "item." + id, Kind = Kind.Item, Name = name, Where = where, Tip = tip, Place = at, Need = need, Got = got, Sticky = true };

    private static Spot Better(string id, string name, string where, Place at, Need need, Func<Save, bool> got, string tip = "", Func<Save, string> count = null) =>
        new() { Id = "up." + id, Kind = Kind.Upgrade, Name = name, Where = where, Tip = tip, Place = at, Need = need, Got = got, Sticky = true, Count = count };

    private static Func<Save, bool> InRoom(int room, int bit) => s => (s.Room(room) & bit) != 0;
    private static Func<Save, bool> InArea(int area) => s => (s.Area(area) & AreaItem) != 0;
    private static Func<Save, bool> InChest(int room, int chest = 0) => s => s.Chest(room, chest);

    // the dungeons' doors
    private static readonly Place
        Castle = new(0x1B, 49.8f, 41f, 0x61),
        EasternDoor = new(0x1E, 94.5f, 38.5f, 0xC9),
        DesertDoor = new(0x30, 7.6f, 78.5f, 0x84),
        HeraDoor = new(0x03, 56f, 5.5f, 0x77),
        DarkPalaceDoor = new(0x5E, 94.5f, 40f, 0x4A),
        SwampDoor = new(0x7B, 47f, 91f, 0x28),
        SkullDoor = new(0x40, 8f, 7f, 0x59),
        SkullFront = new(0x40, 15f, 13f, 0x58),
        ThievesDoor = new(0x58, 12.8f, 48f, 0xDB),
        IceDoor = new(0x75, 79.6f, 85.8f, 0x0E),
        MireDoor = new(0x70, 11.6f, 82.9f, 0x98),
        TurtleDoor = new(0x47, 94.4f, 7f, 0xD6),
        TowerDoor = new(0x43, 55.7f, 5.5f, 0x0C),
        PyramidWall = new(0x5B, 47f, 48.5f, 0x116),
        Waterfall = new(0x0F, 89.9f, 14.7f, 0x114),
        Smithy = new(0x22, 30.4f, 51.8f, 0x121);

    public static readonly IReadOnlyList<Spot> All = new[]
    {
        // ================================================================ pieces of heart (24)
        Piece("woods", "Lost Woods, thieves' hideout", new(0x00, 18.8f, 13f, 0xE1), World, InRoom(0xE1, RightItem), "Drop in the hole hidden under the bushes."),
        Piece("lumberjack", "Under the lumberjacks' tree", new(0x02, 30.3f, 7.6f, 0xE2), World & Agahnim & Boots, InRoom(0xE2, RightItem), "Dash into the odd tree once Agahnim is beaten."),
        Piece("well", "Kakariko well", new(0x18, 1.7f, 41f, 0x2F), World, InChest(0x2F), "Bomb the cracked wall at the top."),
        Piece("blind", "Kakariko, Blind's old hideout", new(0x18, 12.8f, 41f, 0x119), World, InChest(0x11D), "In the basement, behind a wall to bomb."),
        Piece("bonk", "Rock pile west of the Sanctuary", new(0x13, 39f, 29.3f, 0x124), World & Boots, InChest(0x124), "Dash into the rocks."),
        Piece("cave45", "Cave south of the haunted grove", new(0x32, 27f, 82.5f, 0x11B), DarkSouth & Mirror, InRoom(0x11B, LeftItem), "Use the Mirror from the Dark World to reach the ledge."),
        Piece("graveyard", "Ledge above the graveyard", new(0x14, 57f, 27f, 0x11B), DarkWest & Mirror, InRoom(0x11B, RightItem), "Use the Mirror from the Dark World to reach the ledge, then bomb the cave wall."),
        Piece("checkerboard", "Desert, checkerboard cave", new(0x30, 17.6f, 77.3f, 0x126), Mire & Mirror, InRoom(0x126, RightItem), "Use the Mirror from Misery Mire, then lift the rock."),
        Piece("aginah", "Aginah's cave", new(0x30, 20f, 82.6f, 0x10A), World, InChest(0x10A), "Bomb the south wall."),
        Piece("spectaclecave", "Spectacle Rock cave", new(0x03, 48.6f, 14.8f, 0xEA), Mountain, InRoom(0xEA, LeftItem)),
        Piece("spectacle", "On top of Spectacle Rock", new(0x03, 50.8f, 8.5f, HeartPieceSprite: true), Mountain & Mirror, InArea(0x03), "Use the Mirror from the Dark World."),
        Piece("floating", "Death Mountain, floating island", new(0x05, 80.4f, 3f, HeartPieceSprite: true), DarkMountainEast & Mirror, InArea(0x05), "Reach the Dark World's island through the cave to bomb, then use the Mirror."),
        Piece("mimic", "Death Mountain, mimic cave", new(0x05, 85.3f, 9.5f, 0x10C), TurtleRock & Mirror, InChest(0x10C), "Use the Mirror on Turtle Rock's outside ledge."),
        Piece("lake", "Lake Hylia island", new(0x35, 72.2f, 82.9f, HeartPieceSprite: true), Flippers & Mirror & Pearl & (DarkSouth | DarkEast), InArea(0x35), "Use the Mirror from the Dark World's lake."),
        Piece("race", "Kakariko maze race", new(0x28, 3.6f, 69.8f, HeartPieceSprite: true), World, InArea(0x28), "Bomb through the brothers' house, then win the race."),
        Piece("desertledge", "Desert ledge", new(0x30, 2.5f, 91f, HeartPieceSprite: true), Desert, InArea(0x30), "Out of the Desert Palace's west door."),
        Piece("sunken", "Drained moat by the dam", new(0x3B, 44.9f, 93.4f, HeartPieceSprite: true), World, InArea(0x3B), "Pull the right lever inside the dam."),
        Piece("zora", "Ledge in Zora's domain", new(0x0F, 95f, 13f), World & Flippers, InArea(0x81)),
        Piece("bumper", "Bumper cave ledge", new(0x4A, 34.2f, 15.2f, HeartPieceSprite: true), DarkWest & Glove & Cape, InArea(0x4A), "Wear the Cape to pass the bumper."),
        Piece("pyramid", "Pyramid ledge", new(0x5B, 58f, 43.5f, HeartPieceSprite: true), DarkEast, InArea(0x5B)),
        Piece("digging", "Digging game", new(0x68, 5.8f, 69.4f), DarkSouth, InArea(0x68), "80 rupees a try; it can take several."),
        Piece("chestgame", "Village of Outcasts, chest game", new(0x58, 4.2f, 46.4f, 0x106), DarkWest, InRoom(0x106, LeftItem), "30 rupees a try; it can take several."),
        Piece("pegs", "Cave under the hammer pegs", new(0x62, 31.5f, 60.1f, 0x127), DarkWest & Hammer & Mitt, InRoom(0x127, LeftItem), "Hammer every peg to open the cave."),
        Piece("mire", "Misery Mire, west shed", new(0x70, 3.4f, 79.5f, 0x10D), Mire & Pearl, InChest(0x10D)),

        // ================================================================ heart containers (11)
        new Spot { Id = "heart.sanctuary", Kind = Kind.HeartContainer, Name = "Heart Container", Where = "Sanctuary chest", Place = new(0x13, 46f, 28f, 0x12), Need = Sword, Got = InChest(0x12), Tip = "Bring Zelda through the castle's secret passage." },
        Heart("eastern", "Eastern Palace, Armos Knights", EasternDoor, World & Bow & Lamp, 0xC8),
        Heart("desert", "Desert Palace, Lanmolas", DesertDoor, Desert & Boots & Glove & Fire, 0x33, "Its last part has a door of its own, behind rocks to lift."),
        Heart("hera", "Tower of Hera, Moldorm", HeraDoor, MountainTop & Fire & Sword, 0x07),
        Heart("darkpalace", "Palace of Darkness, Helmasaur King", DarkPalaceDoor, DarkPalace & Bow & Hammer & Lamp, 0x5A),
        Heart("swamp", "Swamp Palace, Arrghus", SwampDoor, Swamp & Hammer & Hookshot, 0x06, "Drain the dam in the Light World first."),
        Heart("skull", "Skull Woods, Mothula", SkullDoor, DarkWest & FireRod & Sword, 0x29, "Burn the great skull at the back of the woods."),
        Heart("thieves", "Thieves' Town, Blind", ThievesDoor, DarkWest & Sword, 0xAC, "Bomb the attic floor for light, then bring the maiden down."),
        Heart("ice", "Ice Palace, Kholdstare", IceDoor, Ice & Hammer, 0xDE),
        Heart("mire", "Misery Mire, Vitreous", MireDoor, MirePalace & Somaria & Lamp, 0x90, "Use Ether on the entrance's sign."),
        Heart("turtle", "Turtle Rock, Trinexx", TurtleDoor, TurtleRock & FireRod & IceRod & Lamp, 0xA4, "Use Quake on the turtle's head."),

        // ================================================================ items
        Gear("lamp", "Lamp", "Link's house, the chest", new(0x2C, 54.8f, 67.9f, 0x104), Nothing, s => s.Lamp),
        Gear("sword", "Fighter's Sword and Shield", "Castle's secret passage, from Link's uncle", new(0x1B, 59.8f, 43f, 0x55), Nothing, s => s.Sword >= 1, "Lift the bush east of the castle."),
        Gear("boomerang", "Boomerang", "Hyrule Castle basement", Castle, Sword, s => s.Boomerang >= 1),
        Gear("bow", "Bow", "Eastern Palace, big chest", EasternDoor, World, s => s.Bow >= 1),
        Gear("boots", "Pegasus Boots", "From Sahasrahla, near the Eastern Palace", new(0x1E, 81.4f, 46.7f, 0x105), World & Courage, s => s.Boots),
        Gear("book", "Book of Mudora", "Library south of Kakariko", new(0x29, 15.7f, 65.9f, 0x107), World & Boots, s => s.Book, "Dash into the shelf."),
        Gear("icerod", "Ice Rod", "Cave east of Lake Hylia", new(0x37, 89.4f, 76.9f, 0x120), World, s => s.IceRod, "Bomb the wall."),
        Gear("bottle1", "Bottle", "Kakariko, from the merchant", new(0x18, 9.2f, 46.8f), World, s => s.MerchantBottle, "100 rupees."),
        Gear("bottle2", "Bottle", "Kakariko tavern, back room", new(0x18, 16.2f, 57.8f, 0x103), World, s => s.ChestBottle, "Go in by the back door."),
        Gear("bottle3", "Bottle", "From the man under the bridge", new(0x2D, 70.8f, 69.7f), World & Flippers, s => s.HoboBottle),
        PurpleChest(),
        Gear("net", "Bug-Catching Net", "Kakariko, from the sick kid", new(0x18, 15.6f, 52.2f, 0x102), World & Bottle, s => s.Net, "He gives it to someone who has a bottle."),
        Gear("mushroom", "Mushroom", "Lost Woods", new(0x00, 12.4f, 8.6f), World, s => s.Powder >= 1),
        Gear("powder", "Magic Powder", "Witch's hut", new(0x16, 81.6f, 32.5f, 0x109), World & Mushroom, s => s.Powder >= 2, "Give her the Mushroom, come back later."),
        Gear("flippers", "Flippers", "From King Zora", new(0x0F, 95.5f, 11.5f), World & (Glove | Flippers), s => s.Flippers, "500 rupees."),
        Gear("glove", "Power Glove", "Desert Palace, big chest", DesertDoor, Desert & Boots, s => s.Gloves >= 1),
        Gear("mirror", "Magic Mirror", "From the old man on Death Mountain", new(0x03, 41.6f, 20.4f), Mountain & Lamp, s => s.Mirror, "Lead him home through the dark cave."),
        Gear("pearl", "Moon Pearl", "Tower of Hera, big chest", HeraDoor, MountainTop & Fire, s => s.Pearl),
        Gear("cape", "Magic Cape", "Graveyard, the king's tomb", new(0x14, 61.6f, 29.6f, 0x113), World & Boots & (Mitt | (DarkWest & Mirror)), s => s.Cape, "Dash into the tombstone."),
        Gear("bombos", "Bombos Medallion", "Desert tablet", new(0x30, 22f, 92.2f), DarkSouth & Mirror & Book & MasterSword, s => s.Bombos, "Read the tablet with the Book, sword raised."),
        Gear("ether", "Ether Medallion", "Death Mountain tablet", new(0x03, 42f, 3f), MountainTop & Book & MasterSword, s => s.Ether, "Read the tablet with the Book, sword raised."),
        Gear("hammer", "Magic Hammer", "Palace of Darkness, big chest", DarkPalaceDoor, DarkPalace & Lamp, s => s.Hammer),
        Gear("hookshot", "Hookshot", "Swamp Palace, big chest", SwampDoor, Swamp & Hammer, s => s.Hookshot, "Drain the dam in the Light World first."),
        Gear("firerod", "Fire Rod", "Skull Woods, big chest", SkullFront, DarkWest, s => s.FireRod),
        Gear("quake", "Quake Medallion", "From the catfish", new(0x4F, 92f, 17.2f), DarkEast & Pearl & Glove, s => s.Quake, "Throw a rock into the ring of stones."),
        Gear("shovel", "Shovel", "Dark World's grove, from the flute boy", new(0x6A, 31f, 68.6f), DarkSouth, s => s.Flute >= 1),
        Gear("flute", "Flute", "Buried in the haunted grove", new(0x2A, 28.9f, 66.2f), World & Shovel, s => s.Flute >= 2, "Dig in the flower bed's corner."),
        Gear("byrna", "Cane of Byrna", "Dark Death Mountain, spike cave", new(0x43, 57.3f, 14.9f, 0x117), DarkMountainWest & Glove & Hammer, s => s.Byrna, "The Cape or plenty of magic and hearts helps a lot."),
        Gear("somaria", "Cane of Somaria", "Misery Mire, big chest", MireDoor, MirePalace & Fire, s => s.Somaria, "Use Ether on the entrance's sign."),

        // ================================================================ upgrades
        Better("mastersword", "Master Sword", "Lost Woods, the pedestal", new(0x00, 2.5f, 3.2f), World & AllPendants, s => s.Sword >= 2),
        Better("tempered", "Tempered Sword", "From the smiths", Smithy, MasterSword & DarkWest & Mitt, s => s.Sword >= 3, "Bring the lost smith back from the Village of Outcasts, then pay for the tempering."),
        Better("golden", "Golden Sword", "Pyramid's great fairy", PyramidWall, DarkSouth & RedCrystals & TemperedSword & (Hammer | (Agahnim & Mirror)), s => s.Sword >= 4, "Open the wall with the bomb shop's super bomb."),
        Better("silver", "Silver Arrows", "Pyramid's great fairy", PyramidWall, DarkSouth & RedCrystals & Bow & (Hammer | (Agahnim & Mirror)), s => s.Bow >= 3, "Open the wall with the bomb shop's super bomb, throw in the Bow."),
        Better("redboomerang", "Magical Boomerang", "Waterfall of wishing", Waterfall, World & Flippers & Boomerang, s => s.Boomerang >= 2, "Throw the Boomerang into the fairy's pond."),
        Better("fireshield", "Fire Shield", "Waterfall of wishing", Waterfall, World & Flippers & Shield, s => s.Shield >= 2, "Throw the shield into the fairy's pond."),
        Better("mirrorshield", "Mirror Shield", "Turtle Rock, big chest", TurtleDoor, TurtleRock, s => s.Shield >= 3, "Use Quake on the turtle's head."),
        Better("mitt", "Titan's Mitt", "Thieves' Town, big chest", ThievesDoor, DarkWest & Hammer, s => s.Gloves >= 2),
        Better("bluemail", "Blue Mail", "Ice Palace, big chest", IceDoor, Ice & Hammer, s => s.Armor >= 1),
        Better("redmail", "Red Mail", "Ganon's Tower, big chest", TowerDoor, GanonsTower & Hammer & Hookshot & Somaria & FireRod & Boots, s => s.Armor >= 2),
        Better("magic", "Half Magic", "Cave by the smiths, from the mad bat", new(0x22, 32.5f, 55f, 0xE3), World & Powder & (Hammer | (Mitt & Mirror & Pearl)), s => s.MagicUse >= 1, "Sprinkle Magic Powder on the altar."),
        Better("bird", "The flute's bird", "Kakariko's weathercock", new(0x18, 13.5f, 49.5f), World & Flute, s => s.Flute >= 3, "Play the flute in front of it."),
        Better("bombs", "Bomb capacity", "Lake Hylia, pond of happiness", new(0x35, 72.8f, 86.4f, 0x115), World & Flippers, s => s.BombUpgrades >= 7, "Throw in rupees; 100 buy one upgrade.", s => $"{Math.Min(s.BombUpgrades, 7)} / 7"),
        Better("arrows", "Arrow capacity", "Lake Hylia, pond of happiness", new(0x35, 72.8f, 86.4f, 0x115), World & Flippers, s => s.ArrowUpgrades >= 7, "Throw in rupees; 100 buy one upgrade.", s => $"{Math.Min(s.ArrowUpgrades, 7)} / 7"),
    };

    private static Spot PurpleChest() => Gear("bottle4", "Bottle", "Purple chest, from the man by the desert", new(0x3A, 33.5f, 90f),
        DarkWest & Mitt & Smith, s => s.PurpleChest, "The chest is where the lost smith was. Bring it to the man by the sign, without dashing.");
}
