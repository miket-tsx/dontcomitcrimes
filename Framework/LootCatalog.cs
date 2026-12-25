using Microsoft.Xna.Framework;

namespace DontComitCrimes.Framework;

internal enum LootKind
{
    Purse,
    Cash,
    Furniture,
    Seed,
    Town,
    Grave,
    Keepsake
}

internal enum SpotKind
{
    Cash,
    Furniture,
    Town,
    Grave
}

/// <summary>A custom object sold by the dealer or kept as a memento.</summary>
internal sealed class LootDefinition
{
    public string Id { get; }
    public string Name { get; }
    public string Description { get; }
    public int Price { get; }
    public int SpriteIndex { get; }
    public LootKind Kind { get; }

    public LootDefinition(string id, string name, string description, int price, int spriteIndex, LootKind kind)
    {
        this.Id = id;
        this.Name = name;
        this.Description = description;
        this.Price = price;
        this.SpriteIndex = spriteIndex;
        this.Kind = kind;
    }
}

/// <summary>A place in the vanilla world where something can be stolen.</summary>
internal sealed class SpotDefinition
{
    public string Key { get; }
    public SpotKind Kind { get; }
    public string Location { get; }
    public Point Tile { get; }
    public string LootId { get; }
    public int DaysToRestock { get; }
    public string Verb { get; }

    public SpotDefinition(string kindKey, SpotKind kind, string location, int x, int y, string lootId, int daysToRestock, string verb)
    {
        this.Key = $"{kindKey}:{location}:{x}:{y}";
        this.Kind = kind;
        this.Location = location;
        this.Tile = new Point(x, y);
        this.LootId = lootId;
        this.DaysToRestock = daysToRestock;
        this.Verb = verb;
    }

    public LootDefinition Loot => LootCatalog.Find(this.LootId)!;
}

internal sealed class LawyerDefinition
{
    public string Name { get; }
    public string Blurb { get; }
    public int Fee { get; }
    public double WinChance { get; }
    public int PortraitIndex { get; }

    public LawyerDefinition(string name, string blurb, int fee, double winChance, int portraitIndex)
    {
        this.Name = name;
        this.Blurb = blurb;
        this.Fee = fee;
        this.WinChance = winChance;
        this.PortraitIndex = portraitIndex;
    }
}

/// <summary>All static content tables for the mod.</summary>
internal static class LootCatalog
{
    public const string ItemIdPrefix = "rawlix_DontComitCrimes_";
    public const string TextureAsset = "Mods/rawlix.DontComitCrimes/Items";
    public const string PortraitTexture = "assets/portraits.png";
    public const string PortraitAsset = "Mods/rawlix.DontComitCrimes/Portraits";
    public const string DealerTexture = "assets/dealer.png";
    public const string DealerCharacterAsset = "Characters/DCC_Dealer";
    public const string JailLocation = "rawlix.DontComitCrimes_Jail";
    public const string BushLocation = "rawlix.DontComitCrimes_BushHideout";
    public const string JailMapAsset = "Maps/rawlix.DontComitCrimes_Jail";
    public const string BushMapAsset = "Maps/rawlix.DontComitCrimes_BushHideout";
    public const string StealFlag = "rawlix.DontComitCrimes/Stolen";
    public const string LootIdFlag = "rawlix.DontComitCrimes/LootId";

    public const int FriendTrashTileX = 56;
    public const int FriendTrashTileY = 85;
    public const int FriendReturnTileX = 57;
    public const int FriendReturnTileY = 86;
    public const int BushTileX = 51;
    public const int BushTileY = 83;
    public const int BushReturnTileX = 51;
    public const int BushReturnTileY = 84;
    public const int JailArrivalX = 6;
    public const int JailArrivalY = 6;
    public const int JailTunnelX = 3;
    public const int JailTunnelY = 7;
    public const int JailTrayX = 10;
    public const int JailTrayY = 7;
    public const int StashTileX = 5;
    public const int StashTileY = 5;

    public static readonly string[] HomeLocations =
    {
        "SeedShop", "ManorHouse", "AnimalShop", "HaleyHouse", "JoshHouse", "SamHouse", "Trailer", "Saloon"
    };

    public static readonly Dictionary<string, string> HomeOwners = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SeedShop"] = "Pierre",
        ["ManorHouse"] = "Lewis",
        ["AnimalShop"] = "Marnie",
        ["HaleyHouse"] = "Haley and Emily",
        ["JoshHouse"] = "Alex",
        ["SamHouse"] = "Jodi",
        ["Trailer"] = "Pam",
        ["Saloon"] = "Gus"
    };

    private static readonly List<LootDefinition> Definitions = new()
    {
        // Pickpocket purses.
        new("coin_purse", "Coin Purse", "A worn purse lifted from someone's pocket. Still warm.", 55, 0, LootKind.Purse),
        new("fat_wallet", "Fat Wallet", "Stuffed with folded bills. Someone will miss this.", 130, 0, LootKind.Purse),
        new("money_clip", "Gold Money Clip", "A fancy clip holding more cash than sense.", 230, 22, LootKind.Purse),
        new("pocket_watch", "Pocket Watch", "A gold watch with an inscription that is not yours.", 170, 22, LootKind.Purse),

        // Hidden household cash.
        new("lewis_jar", "Lewis's Rainy-Day Jar", "The mayor's secret cookie jar. It is mostly bills.", 220, 1, LootKind.Cash),
        new("pierre_fund", "Pierre's Emergency Fund", "A tin of rainy-day money from under the counter.", 180, 1, LootKind.Cash),
        new("marnie_money", "Marnie's Egg Money", "Egg money, hay money, and a little something extra.", 150, 0, LootKind.Cash),
        new("emily_tips", "Emily's Tip Jar", "Tips from the saloon, hidden behind a loose panel.", 120, 1, LootKind.Cash),
        new("alex_fund", "Alex's Trophy Fund", "A tin of savings for a trophy polish. Or a new ball.", 110, 1, LootKind.Cash),
        new("jodi_tin", "Jodi's Cookie Tin", "The cookies are gone. The emergency cash is not.", 130, 1, LootKind.Cash),
        new("pam_can", "Pam's Bus Fund Can", "A coffee can labeled 'BUS'. It will not buy a bus.", 90, 1, LootKind.Cash),
        new("gus_tip", "Gus's Tip Jar", "The saloon tip jar, minus the part that goes to the floor.", 200, 1, LootKind.Cash),

        // Furniture and household valuables.
        new("dining_chair", "Mayor's Dining Chair", "Solid oak, upholstered seat, questionable ownership.", 140, 3, LootKind.Furniture),
        new("antique_clock", "Lewis's Antique Clock", "It still ticks. The mayor will notice the silence.", 260, 22, LootKind.Furniture),
        new("butter_churn", "Marnie's Butter Churn", "Heavy, well-oiled, and worth a surprising amount.", 190, 14, LootKind.Furniture),
        new("pink_sofa", "Haley's Pink Sofa", "A statement piece. The statement is now 'it's gone'.", 320, 4, LootKind.Furniture),
        new("big_tv", "Josh's Big-Screen TV", "Enormous. Somehow fits in your backpack.", 480, 7, LootKind.Furniture),
        new("blue_sofa", "Jodi's Blue Sofa", "Comfortable. Too bad Vincent liked it.", 300, 4, LootKind.Furniture),
        new("trailer_tv", "Pam's Trailer TV", "It needs a good smack to change the channel.", 95, 7, LootKind.Furniture),
        new("pool_table", "Gus's Pool Table", "You are not sure how you carried this either.", 650, 14, LootKind.Furniture),
        new("chandelier", "Saloon Chandelier", "The crystals chime softly as you stuff it in a sack.", 380, 5, LootKind.Furniture),
        new("family_portrait", "Haunted Family Portrait", "The eyes follow you. That is probably fine.", 210, 6, LootKind.Furniture),
        new("porcelain_vase", "Porcelain Vase", "Delicate, blue, and probably older than the valley.", 170, 8, LootKind.Furniture),
        new("silverware", "Silverware Chest", "All the forks. Every single one.", 230, 9, LootKind.Furniture),
        new("jewel_box", "Jewel Box", "A little purple box with a very loud clasp.", 340, 11, LootKind.Furniture),
        new("wine_crate", "Crate of Aged Wine", "Dusty bottles from the back of the saloon cellar.", 290, 12, LootKind.Furniture),
        new("gold_trophy", "Gold Trophy", "'First Place, Mayor's Pie Contest'. Suspicious.", 360, 13, LootKind.Furniture),

        // Pierre's seed shelf.
        new("spring_seeds", "Spring Seed Bundle", "Packs of parsnip, potato, and cauliflower seed.", 140, 2, LootKind.Seed),
        new("summer_seeds", "Summer Seed Bundle", "Packs of melon, tomato, and blueberry seed.", 190, 2, LootKind.Seed),
        new("fall_seeds", "Fall Seed Bundle", "Packs of pumpkin, corn, and cranberry seed.", 210, 2, LootKind.Seed),
        new("winter_seeds", "Winter Seed Bundle", "Packs of winter seeds. Pierre over-ordered again.", 120, 2, LootKind.Seed),

        // Town property.
        new("town_bench", "Town Square Bench", "A bench. The whole bench. People will notice.", 85, 3, LootKind.Town),
        new("town_mailbox", "Town Mailbox", "Letters included. Privacy not.", 75, 10, LootKind.Town),
        new("bulletin_board", "Town Bulletin Board", "All the notices, and the board they are pinned to.", 95, 6, LootKind.Town),
        new("ice_cream_sign", "Ice Cream Stand Sign", "A cheerful sign that is now suspiciously absent.", 115, 6, LootKind.Town),

        // Grave robbery.
        new("grave_coin", "Ancient Grave Coin", "An old coin from the dwarf's grave. It hums faintly.", 360, 22, LootKind.Grave),
        new("grave_crown", "Tarnished Grave Crown", "A small iron crown. Best not to think about it.", 520, 13, LootKind.Grave),

        // Keepsakes that never sell.
        new("spoon", "Bent Spoon", "The spoon that dug your way out of jail.", 0, 16, LootKind.Keepsake),
        new("note", "Bush Note", "A note with a bush drawn on it and the words 'TONIGHT' underneath.", 0, 18, LootKind.Keepsake)
    };

    private static readonly Dictionary<string, LootDefinition> ById =
        Definitions.ToDictionary(def => def.Id, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<LootDefinition> AllLoot => Definitions;

    public static LootDefinition? Find(string id)
    {
        return ById.TryGetValue(id, out LootDefinition? def) ? def : null;
    }

    public static string QualifiedItemId(string lootId)
    {
        return "(O)" + ItemIdPrefix + lootId;
    }

    public static string SeedLootForSeason(string season)
    {
        return season?.ToLowerInvariant() switch
        {
            "summer" => "summer_seeds",
            "fall" => "fall_seeds",
            "winter" => "winter_seeds",
            _ => "spring_seeds"
        };
    }

    public static readonly IReadOnlyList<SpotDefinition> Spots = new List<SpotDefinition>
    {
        // Hidden cash in homes and shops.
        new("cash", SpotKind.Cash, "ManorHouse", 22, 3, "lewis_jar", 3, "Swipe"),
        new("cash", SpotKind.Cash, "SeedShop", 6, 4, "pierre_fund", 3, "Swipe"),
        new("cash", SpotKind.Cash, "AnimalShop", 17, 5, "marnie_money", 3, "Swipe"),
        new("cash", SpotKind.Cash, "HaleyHouse", 7, 4, "emily_tips", 3, "Swipe"),
        new("cash", SpotKind.Cash, "JoshHouse", 4, 4, "alex_fund", 3, "Swipe"),
        new("cash", SpotKind.Cash, "SamHouse", 20, 5, "jodi_tin", 3, "Swipe"),
        new("cash", SpotKind.Cash, "Trailer", 5, 3, "pam_can", 3, "Swipe"),
        new("cash", SpotKind.Cash, "Saloon", 18, 14, "gus_tip", 3, "Swipe"),

        // Furniture and valuables.
        new("furniture", SpotKind.Furniture, "ManorHouse", 11, 8, "dining_chair", 5, "Lift"),
        new("furniture", SpotKind.Furniture, "ManorHouse", 20, 8, "antique_clock", 6, "Lift"),
        new("furniture", SpotKind.Furniture, "ManorHouse", 6, 4, "family_portrait", 6, "Lift"),
        new("furniture", SpotKind.Furniture, "AnimalShop", 7, 15, "butter_churn", 5, "Lift"),
        new("furniture", SpotKind.Furniture, "AnimalShop", 17, 4, "porcelain_vase", 6, "Lift"),
        new("furniture", SpotKind.Furniture, "HaleyHouse", 6, 19, "pink_sofa", 6, "Lift"),
        new("furniture", SpotKind.Furniture, "HaleyHouse", 13, 17, "silverware", 5, "Lift"),
        new("furniture", SpotKind.Furniture, "JoshHouse", 16, 19, "big_tv", 6, "Lift"),
        new("furniture", SpotKind.Furniture, "JoshHouse", 13, 13, "gold_trophy", 7, "Lift"),
        new("furniture", SpotKind.Furniture, "SamHouse", 4, 12, "blue_sofa", 6, "Lift"),
        new("furniture", SpotKind.Furniture, "SamHouse", 21, 12, "jewel_box", 6, "Lift"),
        new("furniture", SpotKind.Furniture, "Trailer", 16, 6, "trailer_tv", 5, "Lift"),
        new("furniture", SpotKind.Furniture, "Saloon", 39, 20, "pool_table", 7, "Lift"),
        new("furniture", SpotKind.Furniture, "Saloon", 14, 6, "chandelier", 7, "Lift"),
        new("furniture", SpotKind.Furniture, "Saloon", 33, 11, "wine_crate", 5, "Lift"),

        // Town property.
        new("town", SpotKind.Town, "Town", 44, 77, "town_bench", 4, "Take"),
        new("town", SpotKind.Town, "Town", 49, 63, "town_mailbox", 4, "Take"),
        new("town", SpotKind.Town, "Town", 41, 56, "bulletin_board", 5, "Take"),
        new("town", SpotKind.Town, "Town", 88, 92, "ice_cream_sign", 5, "Take"),

        // Grave robbery.
        new("grave", SpotKind.Grave, "Town", 51, 86, "grave_coin", 7, "Dig up")
    };

    public static readonly IReadOnlyList<LawyerDefinition> Lawyers = new List<LawyerDefinition>
    {
        new("Public Defender", "Overworked. Underpaid. Might sleep through it.", 0, 0.25, 0),
        new("Local Attorney", "Knows the judge's favorite pie. That might help.", 600, 0.45, 1),
        new("City Firm", "Sharp suits, sharper paperwork. Expensive.", 2200, 0.65, 2),
        new("Celebrity Litigator", "Makes juries weep and charges by the minute.", 6000, 0.82, 3)
    };

    public static readonly Rectangle SeedShelfArea = new(9, 17, 10, 7);
    public static readonly Point SeedShelfCenter = new(14, 21);
}
