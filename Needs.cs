namespace ItemMapChecklist;

/// <summary>Something Link needs to reach a place: one thing, all of several, or any of several.</summary>
public abstract class Need
{
    public abstract bool Met(Save s);
    /// <summary>What is still missing, in words (of an "any of", the shortest way).</summary>
    public abstract IEnumerable<string> Missing(Save s);

    public static Need operator &(Need a, Need b) => new AllOf(a, b);
    public static Need operator |(Need a, Need b) => new AnyOf(a, b);

    private sealed class AllOf(Need a, Need b) : Need
    {
        public override bool Met(Save s) => a.Met(s) && b.Met(s);
        public override IEnumerable<string> Missing(Save s) => a.Missing(s).Concat(b.Missing(s)).Distinct();
    }

    private sealed class AnyOf(Need a, Need b) : Need
    {
        public override bool Met(Save s) => a.Met(s) || b.Met(s);
        public override IEnumerable<string> Missing(Save s)
        {
            if (Met(s)) return Array.Empty<string>();
            var x = a.Missing(s).Distinct().ToList();
            var y = b.Missing(s).Distinct().ToList();
            return x.Count <= y.Count ? x : y;
        }
    }
}

public sealed class Thing(string name, Func<Save, bool> has) : Need
{
    public override bool Met(Save s) => has(s);
    public override IEnumerable<string> Missing(Save s) => has(s) ? Array.Empty<string>() : new[] { name };
}

/// <summary>The original game's rules: what each item opens, then the regions made from them. No glitches.</summary>
public static class Needs
{
    public static readonly Need Nothing = new Thing("", _ => true);

    // ---- gear
    public static readonly Need
        Sword = new Thing("a sword", s => s.Sword >= 1),
        MasterSword = new Thing("Master Sword", s => s.Sword >= 2),
        TemperedSword = new Thing("Tempered Sword", s => s.Sword >= 3),
        Glove = new Thing("Power Glove", s => s.Gloves >= 1),
        Mitt = new Thing("Titan's Mitt", s => s.Gloves >= 2),
        Boots = new Thing("Pegasus Boots", s => s.Boots),
        Flippers = new Thing("Flippers", s => s.Flippers),
        Pearl = new Thing("Moon Pearl", s => s.Pearl),
        Bow = new Thing("Bow", s => s.Bow >= 1),
        Boomerang = new Thing("Boomerang", s => s.Boomerang >= 1),
        Shield = new Thing("a shield", s => s.Shield >= 1),
        Mushroom = new Thing("Mushroom", s => s.Powder >= 1),
        Powder = new Thing("Magic Powder", s => s.Powder >= 2),
        Shovel = new Thing("Shovel", s => s.Flute >= 1),
        Flute = new Thing("Flute", s => s.Flute >= 2),
        Bird = new Thing("Flute (with the bird awake)", s => s.Flute >= 3),
        Hookshot = new Thing("Hookshot", s => s.Hookshot),
        FireRod = new Thing("Fire Rod", s => s.FireRod),
        IceRod = new Thing("Ice Rod", s => s.IceRod),
        Bombos = new Thing("Bombos", s => s.Bombos),
        Ether = new Thing("Ether", s => s.Ether),
        Quake = new Thing("Quake", s => s.Quake),
        Lamp = new Thing("Lamp", s => s.Lamp),
        Hammer = new Thing("Magic Hammer", s => s.Hammer),
        Book = new Thing("Book of Mudora", s => s.Book),
        Bottle = new Thing("a bottle", s => s.Bottles >= 1),
        Somaria = new Thing("Cane of Somaria", s => s.Somaria),
        Cape = new Thing("Magic Cape", s => s.Cape),
        Mirror = new Thing("Magic Mirror", s => s.Mirror);

    // ---- story
    public static readonly Need
        World = new Thing("Zelda rescued", s => s.Progress >= 2),
        Agahnim = new Thing("Agahnim beaten", s => s.Progress >= 3),
        Courage = new Thing("Pendant of Courage", s => s.PendantOfCourage),
        AllPendants = new Thing("the 3 pendants", s => s.Pendants >= 3),
        RedCrystals = new Thing("crystals 5 and 6", s => s.Crystal5 && s.Crystal6),
        AllCrystals = new Thing("the 7 crystals", s => s.Crystals >= 7),
        Smith = new Thing("the smith's partner rescued", s => s.SmithRescued);

    public static readonly Need Fire = Lamp | FireRod;

    // ---- the Light World
    public static readonly Need
        Mountain = World & (Bird | (Glove & Lamp)),                       // Death Mountain, west
        MountainTop = Mountain & (Mirror | (Hookshot & Hammer)),          // the Tower of Hera's door
        MountainEast = Mountain & (Hookshot | (Mirror & Hammer));

    // ---- the Dark World
    public static readonly Need
        DarkEast = World & (Agahnim | (Pearl & ((Hammer & Glove) | (Mitt & Flippers)))),       // the pyramid's side
        DarkWest = World & Pearl & ((Hammer & Glove) | Mitt | (DarkEast & Hookshot & (Hammer | Glove | Flippers))),
        DarkSouth = World & Pearl & ((Hammer & Glove) | Mitt | (DarkEast & (Hammer | (Hookshot & (Glove | Flippers))))),
        Mire = World & Bird & Mitt,
        DarkMountainWest = Mountain & Pearl,
        DarkMountainEast = MountainEast & Mitt & Pearl;

    // ---- the dungeons' insides
    public static readonly Need
        Desert = World & (Book | (Mire & Mirror)),
        DarkPalace = DarkEast & Pearl,
        Swamp = DarkSouth & Mirror & Flippers,
        Ice = World & Pearl & Flippers & Mitt & (FireRod | (Bombos & Sword)),
        MirePalace = Mire & Pearl & Ether & Sword & (Boots | Hookshot),
        TurtleRock = DarkMountainEast & Hammer & Quake & Sword & Somaria,
        GanonsTower = DarkMountainEast & AllCrystals;
}
