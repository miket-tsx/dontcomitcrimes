using DontComitCrimes.Menus;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace DontComitCrimes.Framework;

internal sealed partial class CrimeManager
{
    public bool IsSpotAvailable(SpotDefinition spot)
    {
        if (!this.SaveData.SpotLastStolenDay.TryGetValue(spot.Key, out int lastDay))
            return true;
        return Game1.Date.TotalDays - lastDay >= spot.DaysToRestock;
    }

    private void TryStealNearestSpot()
    {
        GameLocation? location = Game1.currentLocation;
        if (location is null)
            return;

        Vector2 playerTile = Game1.player.Tile;
        SpotDefinition? nearest = null;
        float nearestDistance = 2.6f;
        foreach (SpotDefinition spot in LootCatalog.Spots)
        {
            if (spot.Location != location.Name)
                continue;
            float distance = Vector2.Distance(playerTile, new Vector2(spot.Tile.X, spot.Tile.Y));
            if (distance < nearestDistance)
            {
                nearest = spot;
                nearestDistance = distance;
            }
        }

        if (nearest is null)
        {
            if (this.Config.TutorialMessages && !this.SaveData.StealHintShown)
            {
                this.SaveData.StealHintShown = true;
                this.Notify($"Nothing to take here. Look for a glint, then press [{this.Config.StealKey}] next to it. In Pierre's shop, stand at the seed shelf.");
                this.Save();
            }
            return;
        }

        if (!this.IsSpotAvailable(nearest))
        {
            this.Notify("Nothing worth taking here now. They will replace it in a few days.");
            return;
        }

        this.StealSpot(nearest);
    }

    private void StealSpot(SpotDefinition spot)
    {
        LootDefinition loot = spot.Loot;
        if (spot.Kind == SpotKind.Grave && Game1.timeOfDay is < 2000 and >= 600)
        {
            this.Say("Too many people walk past this grave in daylight. Come back after 8 PM.");
            return;
        }

        List<NPC> witnesses = WitnessService.FindWitnesses(Game1.player, this.Config.WitnessRadius, null, this.SaveData.InvestigationActive ? 2 : 0);
        if (witnesses.Count > 0)
        {
            this.GetCaught(witnesses[0], spot.Kind switch
            {
                SpotKind.Cash => "snooping through their hiding place",
                SpotKind.Furniture => $"hauling off their {loot.Name.ToLowerInvariant()}",
                SpotKind.Grave => "digging at the old grave",
                _ => $"taking the {loot.Name.ToLowerInvariant()}"
            });
            return;
        }

        int before = Game1.player.Items.Count;
        if (!this.AddStolenItem(loot))
        {
            this.Notify("Your backpack is full. You need room before you can take that.");
            return;
        }

        this.SaveData.SpotLastStolenDay[spot.Key] = Game1.Date.TotalDays;
        if (spot.Kind == SpotKind.Grave)
        {
            this.SaveData.Heat = Math.Min(100, this.SaveData.Heat + 18);
            this.Notify($"You pried loose the {loot.Name} (worth {loot.Price}g). Your hands are filthy. Hide it on the farm.");
        }
        else
        {
            this.SaveData.Heat = Math.Min(100, this.SaveData.Heat + (spot.Kind == SpotKind.Cash ? 9 : spot.Kind == SpotKind.Furniture ? 12 : 8));
            this.Notify($"You lifted the {loot.Name} (worth {loot.Price}g). Nobody saw you. Hide it on your farm.");
        }

        this.SaveData.SuccessfulHeists++;
        this.Save();
        Game1.player.playNearbySoundLocal("pickUpItem");
    }

    public void BeginPickpocket(NPC target)
    {
        if (!this.Config.PickpocketMinigame)
        {
            this.ResolvePickpocket(target, true, 0.6f);
            return;
        }

        Game1.activeClickableMenu = new PickpocketMenu(target.Name, target.displayName, (won, quality) => this.ResolvePickpocket(target, won, quality));
    }

    public void ResolvePickpocket(NPC target, bool success, float quality)
    {
        if (Game1.currentLocation is null || target.currentLocation != Game1.currentLocation || target.isSleeping.Value)
        {
            this.Notify("The mark walked off before you could finish.");
            return;
        }

        if (!success)
        {
            this.GetCaught(target, "reaching for their wallet");
            return;
        }

        bool rich = target.Name is "Lewis" or "Pierre" or "Marnie" or "Gus" or "Clint" or "Robin" or "Demetrius" or "Caroline" or "Jodi" or "Kent";
        string lootId;
        if (quality >= 0.82f && rich)
            lootId = "money_clip";
        else if (rich)
            lootId = quality > 0.35f ? "fat_wallet" : "coin_purse";
        else
            lootId = quality > 0.72f ? "fat_wallet" : "coin_purse";
        if (!rich && target.Name is "Pam" or "Shane" && quality > 0.9f)
            lootId = "pocket_watch";

        LootDefinition loot = LootCatalog.Find(lootId)!;
        List<NPC> witnesses = WitnessService.FindWitnesses(Game1.player, this.Config.WitnessRadius, target, this.SaveData.InvestigationActive ? 2 : 0);
        if (!this.AddStolenItem(loot))
        {
            this.Notify("Your backpack is full. You cannot lift the wallet.");
            return;
        }

        this.SaveData.Heat = Math.Min(100, this.SaveData.Heat + (rich ? 10 : 7));
        this.SaveData.SuccessfulHeists++;
        if (witnesses.Count > 0)
        {
            this.GetCaught(witnesses[0], $"picking {target.Name}'s pocket");
            return;
        }

        this.Notify($"{target.Name} never felt a thing. You lifted a {loot.Name} (worth {loot.Price}g). Hide it on the farm.");
        this.Save();
        Game1.player.playNearbySoundLocal("coin");
    }

    public bool IsNearSeedShelf()
    {
        Vector2 tile = Game1.player.Tile;
        Rectangle area = LootCatalog.SeedShelfArea;
        float dx = Math.Max(Math.Max(area.Left - tile.X, 0), tile.X - area.Right);
        float dy = Math.Max(Math.Max(area.Top - tile.Y, 0), tile.Y - area.Bottom);
        return Math.Sqrt(dx * dx + dy * dy) <= 1.6f;
    }

    public void BeginSeedShoplift()
    {
        string key = "seed:SeedShop";
        if (this.SaveData.SpotLastStolenDay.TryGetValue(key, out int lastDay) && Game1.Date.TotalDays - lastDay < 2)
        {
            this.Notify("The seed shelf was just restocked... or rather, it was just robbed. Try again in a couple of days.");
            return;
        }

        if (!this.Config.PickpocketMinigame)
        {
            this.ResolveSeedShoplift(true, 0.7f);
            return;
        }

        Game1.activeClickableMenu = new SeedShopliftMenu(LootCatalog.Find(LootCatalog.SeedLootForSeason(Game1.currentSeason))!, (won, quality) => this.ResolveSeedShoplift(won, quality));
    }

    public void ResolveSeedShoplift(bool success, float quality)
    {
        if (Game1.currentLocation?.Name != "SeedShop")
            return;

        LootDefinition loot = LootCatalog.Find(LootCatalog.SeedLootForSeason(Game1.currentSeason))!;
        if (!success)
        {
            NPC? pierre = this.FindAwakeVillager("Pierre");
            NPC? witness = pierre ?? WitnessService.FindPickpocketTarget(Game1.player, 4f) ?? this.FindAnyAwakeVillager();
            if (witness is null)
            {
                this.Notify("A seed packet slips from your hand. Nobody saw, but you lose your nerve.");
                return;
            }

            this.GetCaught(witness, "stuffing seed packets into your coat");
            return;
        }

        if (!this.AddStolenItem(loot))
        {
            this.Notify("Your backpack is full. Put something away first.");
            return;
        }

        // Pierre has sharp eyes for his own shelves, even across the shop.
        NPC? shopkeeper = this.FindAwakeVillager("Pierre");
        List<NPC> witnesses = WitnessService.FindWitnesses(Game1.player, this.Config.WitnessRadius, null, this.SaveData.InvestigationActive ? 2 : 0);
        if (shopkeeper is not null)
            witnesses.Insert(0, shopkeeper);
        else if (quality < 0.3f)
        {
            NPC? near = this.FindAnyAwakeVillager();
            if (near is not null)
                witnesses.Add(near);
        }

        this.SaveData.Heat = Math.Min(100, this.SaveData.Heat + 9);
        this.SaveData.SuccessfulHeists++;
        if (witnesses.Count > 0)
        {
            this.GetCaught(witnesses[0], "stealing seed packets from the shelf");
            return;
        }

        this.SaveData.SpotLastStolenDay["seed:SeedShop"] = Game1.Date.TotalDays;
        this.Notify($"You slipped a {loot.Name} (worth {loot.Price}g) into your coat. Pierre did not look up. Hide it on the farm.");
        this.Save();
    }

    private NPC? FindAwakeVillager(string name)
    {
        return Game1.currentLocation?.characters.FirstOrDefault(npc =>
            npc.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && !npc.isSleeping.Value && !npc.IsInvisible);
    }

    private NPC? FindAnyAwakeVillager()
    {
        return Game1.currentLocation?.characters.FirstOrDefault(npc =>
            npc.IsVillager && !npc.isSleeping.Value && !npc.IsInvisible && npc.Name != "DCC_Dealer");
    }

    public bool AddStolenItem(LootDefinition loot)
    {
        SObject item = ItemRegistry.Create<SObject>(LootCatalog.QualifiedItemId(loot.Id), 1);
        item.modData[LootCatalog.StealFlag] = "true";
        item.modData[LootCatalog.LootIdFlag] = loot.Id;
        if (!Game1.player.addItemToInventoryBool(item))
            return false;

        this.SaveData.TotalStolenValue += loot.Price;
        return true;
    }

    public bool AddKeepsake(string lootId)
    {
        LootDefinition? loot = LootCatalog.Find(lootId);
        if (loot is null)
            return false;
        if (this.HasLootItem(lootId))
            return true;

        SObject item = ItemRegistry.Create<SObject>(LootCatalog.QualifiedItemId(loot.Id), 1);
        item.modData[LootCatalog.LootIdFlag] = loot.Id;
        return Game1.player.addItemToInventoryBool(item);
    }

    public bool HasLootItem(string lootId)
    {
        return Game1.player.Items.Any(item => item is not null && item.modData.TryGetValue(LootCatalog.LootIdFlag, out string value) && value == lootId);
    }

    private void MarkStolen(SObject item, string lootId)
    {
        item.modData[LootCatalog.StealFlag] = "true";
        item.modData[LootCatalog.LootIdFlag] = lootId;
    }

    /// <summary>Take every carried stolen item from the player. Returns the count and total value.</summary>
    public (int Count, int Value) ConfiscateCarried()
    {
        int count = 0;
        int value = 0;
        foreach (Item item in Game1.player.Items.Where(i => i is not null && i.modData.ContainsKey(LootCatalog.StealFlag)).ToList())
        {
            if (item.modData.TryGetValue(LootCatalog.LootIdFlag, out string lootId))
                value += LootCatalog.Find(lootId)?.Price ?? 0;
            Game1.player.removeItemFromInventory(item);
            count++;
        }

        this.SaveData.Confiscations++;
        return (count, value);
    }

    public void GetCaught(NPC witness, string action)
    {
        (int count, int value) = this.ConfiscateCarried();
        string taken = count > 0
            ? $"They took back everything you had on you: {count} item{(count == 1 ? "" : "s")} worth {value}g."
            : "You were not carrying anything stolen, so they let you off with a warning.";
        this.SaveData.Heat = Math.Max(0, this.SaveData.Heat - 5);
        this.Save();
        this.Say($"{witness.displayName} saw you {action}!\n\n\"I don't think so!\"\n\n{taken} Anything already hidden on your farm is still there.");
    }

    public int StashFromCarried(Item item)
    {
        if (!item.modData.TryGetValue(LootCatalog.LootIdFlag, out string lootId))
            return 0;
        LootDefinition? loot = LootCatalog.Find(lootId);
        if (loot is null)
            return 0;

        Game1.player.removeItemFromInventory(item);
        this.SaveData.Stash.Add(new StashedItem(loot));
        this.ArmInvestigation();
        this.Save();
        return loot.Price;
    }

    private void ArmInvestigation()
    {
        int today = Game1.Date.TotalDays;
        if (!this.SaveData.InvestigationActive && !this.SaveData.CourtPending && this.SaveData.NextInvestigationDay <= today)
        {
            this.SaveData.NextInvestigationDay = today + 1;
            if (!this.SaveData.InvestigationHintShown)
            {
                this.Notify("Stolen goods are now hidden on your farm. People will notice missing things. Expect the police to come looking in a day or two.");
                this.SaveData.InvestigationHintShown = true;
            }
        }
    }

    public bool TakeFromStash(StashedItem entry)
    {
        if (!this.SaveData.Stash.Remove(entry))
            return false;
        LootDefinition? loot = LootCatalog.Find(entry.LootId);
        if (loot is null)
        {
            this.Save();
            return true;
        }

        SObject item = ItemRegistry.Create<SObject>(LootCatalog.QualifiedItemId(loot.Id), 1);
        this.MarkStolen(item, loot.Id);
        if (!Game1.player.addItemToInventoryBool(item))
        {
            this.SaveData.Stash.Add(entry);
            this.Notify("Your backpack is full.");
            return false;
        }

        this.Save();
        return true;
    }

    public double DealerRate()
    {
        double jitter = new Random(unchecked((int)(Game1.uniqueIDForThisGame / 3 + (ulong)Game1.Date.TotalDays * 37))).NextDouble() * 0.07;
        double rate = 0.60 + jitter;
        if (this.SaveData.FriendMet)
            rate += 0.03;
        if (this.SaveData.DealerMet)
            rate += 0.05;
        return Math.Clamp(rate, 0.50, 0.80);
    }

    public int SellGoods(bool fromStash)
    {
        if (fromStash)
        {
            int total = this.SaveData.StashValue();
            if (total <= 0)
                return 0;
            int offer = Math.Max(1, (int)Math.Round(total * this.DealerRate()));
            this.SaveData.Stash.Clear();
            this.SaveData.PendingPayout += offer;
            this.SaveData.TotalLaunderedValue += total;
            this.SaveData.DealerMet = true;
            this.SaveData.Heat = Math.Min(100, this.SaveData.Heat + 5);
            this.Save();
            return offer;
        }

        List<Item> carried = Game1.player.Items.Where(i => i is not null && i.modData.ContainsKey(LootCatalog.StealFlag)).ToList();
        int carriedTotal = carried.Sum(item => item.modData.TryGetValue(LootCatalog.LootIdFlag, out string id) ? LootCatalog.Find(id)?.Price ?? 0 : 0);
        if (carriedTotal <= 0)
            return 0;
        int carriedOffer = Math.Max(1, (int)Math.Round(carriedTotal * this.DealerRate()));
        foreach (Item item in carried)
            Game1.player.removeItemFromInventory(item);
        this.SaveData.PendingPayout += carriedOffer;
        this.SaveData.TotalLaunderedValue += carriedTotal;
        this.SaveData.DealerMet = true;
        this.SaveData.Heat = Math.Min(100, this.SaveData.Heat + 6);
        this.Save();
        return carriedOffer;
    }
}
