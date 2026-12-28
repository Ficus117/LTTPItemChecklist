using Triforge.Api;

namespace ItemMapChecklist;

/// <summary>Fills a <see cref="Save"/> from the game file being played.</summary>
internal static class SaveReader
{
    public static Save Read()
    {
        var i = Game.Items;
        var f = Game.File;
        var quests = Game.Story.SideQuests;
        int here = Game.World.Room is { } room ? (int)room : -1;
        // the game writes a room's flags to the file as Link leaves it: while he is in it, its live ones count too
        int live = here >= 0 ? Game.Memory.dung_savegame_state_bits >> 4 : 0;
        return new Save
        {
            Sword = i[Equipment.Sword].OwnedLevel, Shield = i[Equipment.Shield].OwnedLevel, Armor = i[Equipment.Armor].OwnedLevel,
            SwordAtSmiths = i[Equipment.Sword].IsAtSmiths, Gloves = i[Equipment.Gloves].Level,
            Boots = i[Equipment.Boots].Has, Flippers = i[Equipment.Flippers].Has, Pearl = i[Equipment.MoonPearl].Has,
            Bow = i[ItemId.Bow].Level, Boomerang = i[ItemId.Boomerang].Level, Powder = i[ItemId.Mushroom].Level, Flute = i[ItemId.Flute].Level,
            Hookshot = i[ItemId.Hookshot].Has, FireRod = i[ItemId.FireRod].Has, IceRod = i[ItemId.IceRod].Has,
            Bombos = i[ItemId.Bombos].Has, Ether = i[ItemId.Ether].Has, Quake = i[ItemId.Quake].Has,
            Lamp = i[ItemId.Lamp].Has, Hammer = i[ItemId.Hammer].Has, Net = i[ItemId.BugNet].Has, Book = i[ItemId.Book].Has,
            Somaria = i[ItemId.CaneOfSomaria].Has, Byrna = i[ItemId.CaneOfByrna].Has, Cape = i[ItemId.Cape].Has, Mirror = i[ItemId.Mirror].Has,
            Bottles = i.Bottles.Count(b => f[(FileField)((int)FileField.Bottle1 + b.Number - 1)] != 0),

            Progress = (int)Game.Story.Progress,
            Pendants = i.Pendants.Count(p => p.Has), PendantOfCourage = DungeonPrize.Pendant(1).Has,
            Crystals = i.Crystals.Count(c => c.Has), Crystal5 = DungeonPrize.Crystal(5).Has, Crystal6 = DungeonPrize.Crystal(6).Has,

            MagicUse = f[FileField.MagicUse], BombUpgrades = f[FileField.BombCapacityUpgrades], ArrowUpgrades = f[FileField.ArrowCapacityUpgrades],

            HoboBottle = quests.HasFlag(SideQuests.HoboGaveBottle), MerchantBottle = quests.HasFlag(SideQuests.BottleBought),
            PurpleChest = quests.HasFlag(SideQuests.PurpleChestOpened), SmithRescued = quests.HasFlag(SideQuests.SmithRescued),
            ChestBottle = Game.World.Rooms[RoomId.KakarikoTavernAndInn].IsChestOpened(0) || here == (int)RoomId.KakarikoTavernAndInn && (live & 0x10) != 0,

            Room = r => Game.World.Rooms[(RoomId)r].Flags | (r == here ? live : 0),
            Area = a => Game.World.Areas[(AreaId)a].Flags,
        };
    }
}
