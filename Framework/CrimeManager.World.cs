using DontComitCrimes.Menus;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Characters;
using StardewValley.Menus;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace DontComitCrimes.Framework;

internal sealed partial class CrimeManager
{
    public bool IsDealerNightToday()
    {
        int interval = Math.Max(1, this.Config.DealerVisitInterval);
        return Game1.Date.TotalDays % interval == 0;
    }

    public int DaysUntilDealer()
    {
        int interval = Math.Max(1, this.Config.DealerVisitInterval);
        int remainder = Game1.Date.TotalDays % interval;
        return remainder == 0 ? 0 : interval - remainder;
    }

    private void TalkToFriend()
    {
        this.SaveData.FriendMet = true;
        int days = this.DaysUntilDealer();
        int stashValue = this.SaveData.StashValue();
        string body;
        if (days == 0)
        {
            body = "Psst. Tonight's the night.\n\nThe dealer will be behind the big bush beside the graveyard, just west of Lewis's house. Look for my note pinned to it. Step into the bush and he will do business.\n\nHe pays for goods. He does not pay for stories. Keep your mouth shut and your loot off your back.";
            if (stashValue == 0)
                body += "\n\nYou have nothing hidden on the farm right now. Go lift something first, or he will laugh at you.";
        }
        else
        {
            string nights = days == 1 ? "tomorrow night" : $"in {days} nights";
            body = $"Not tonight. The dealer comes {nights}.\n\nKeep your goods hidden on the farm until then. Do not carry them around town. People notice missing things, and Lewis talks to the police.";
            if (stashValue > 0)
                body += $"\n\nYou have {this.SaveData.Stash.Count} item(s) hidden, worth about {stashValue}g.";
        }

        this.SaveData.LastHintedDealerDay = Game1.Date.TotalDays;
        this.Save();
        Game1.activeClickableMenu = new MessageMenu("Bandit the Raccoon", body, new[] { "Got it." }, null, 5);
    }

    private void TryBreakIn()
    {
        GameLocation? location = Game1.currentLocation;
        if (location is null)
            return;

        if (location.Name != "Town")
        {
            if (Game1.timeOfDay is >= 2000 or < 600)
                this.Notify("There is no locked front door close enough to pick.");
            else
                this.Notify("Nothing to pick here. Town doors are only locked after 8 PM.");
            return;
        }

        if (Game1.timeOfDay is < 2000 and >= 600)
        {
            this.Notify("It is too early to pick locks. Shop and house doors are still open. Come back after 8 PM.");
            return;
        }

        DoorTarget? target = this.FindNearbyLockedDoor(location);
        if (target is null)
        {
            this.Notify("Stand closer to a locked front door in town after 8 PM, then press the break-in key.");
            return;
        }

        List<NPC> witnesses = WitnessService.FindWitnesses(Game1.player, this.Config.WitnessRadius, null, 2);
        if (witnesses.Count > 0)
        {
            this.GetCaught(witnesses[0], $"picking the lock on the {target.Area} front door");
            return;
        }

        if (!this.SaveData.BreakInHintShown)
        {
            this.SaveData.BreakInHintShown = true;
            this.Notify("You slip inside. People inside are asleep at this hour, unless they are still awake. Stay out of sight.");
        }

        this.SaveData.Heat = Math.Min(100, this.SaveData.Heat + 4);
        this.Save();
        Game1.player.playNearbySoundLocal("doorCreak");
        Game1.warpFarmer(target.Area, target.TileX, target.TileY, 0);
    }

    private DoorTarget? FindNearbyLockedDoor(GameLocation location)
    {
        Vector2 tile = Game1.player.Tile;
        DoorTarget? best = null;
        float bestDistance = 3.1f;
        for (int y = (int)tile.Y - 3; y <= (int)tile.Y + 3; y++)
        {
            for (int x = (int)tile.X - 3; x <= (int)tile.X + 3; x++)
            {
                string? action = location.doesTileHaveProperty(x, y, "Action", "Buildings");
                if (string.IsNullOrWhiteSpace(action) || !action.StartsWith("LockedDoorWarp ", StringComparison.Ordinal))
                    continue;
                string[] parts = action.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 6 || !int.TryParse(parts[1], out int toX) || !int.TryParse(parts[2], out int toY))
                    continue;

                float distance = Vector2.Distance(tile, new Vector2(x, y));
                if (distance >= bestDistance)
                    continue;

                // The door action tile records where the player appears inside the building.
                best = new DoorTarget(parts[3], toX, toY);
                bestDistance = distance;
            }
        }

        return best;
    }

    private sealed record DoorTarget(string Area, int TileX, int TileY);

    private void HandleJailInteraction()
    {
        GameLocation? location = Game1.currentLocation;
        if (location is null || location.Name != LootCatalog.JailLocation)
            return;

        Vector2 tile = Game1.player.Tile;
        Vector2 tray = new(LootCatalog.JailTrayX, LootCatalog.JailTrayY);
        Vector2 tunnel = new(LootCatalog.JailTunnelX, LootCatalog.JailTunnelY);

        if (Vector2.Distance(tile, tray) <= 2.8f)
        {
            this.ClaimJailMeal();
            return;
        }

        if (Vector2.Distance(tile, tunnel) <= 2.9f)
        {
            if (!this.HasLootItem("spoon"))
            {
                this.Say("The stonework near the floor is crumbling, but you need something to dig with. Check your meal tray first.");
                return;
            }

            if (this.SaveData.TunnelDigsToday >= 3)
            {
                this.Say("Your fingers are raw and the guard keeps glancing at your cell. Not again today.");
                return;
            }

            Game1.activeClickableMenu = new TunnelMenu(this.SaveData.TunnelProgress, (success, quality) => this.OnTunnelResult(success, quality));
            return;
        }

        this.Say("Your cell is cold and cramped. There is a meal tray on the shelf. A loose stone sits low in the wall, hidden behind your cot. The bars are too strong to bend.");
    }

    private void ClaimJailMeal()
    {
        if (this.SaveData.MealClaimedToday)
        {
            this.Say("You already took today's spoon. The guard counts them at every meal.");
            return;
        }

        if (!this.HasLootItem("spoon") && !this.AddKeepsake("spoon"))
        {
            this.Say("There is a spoon on the tray, but your backpack is too full to put it anywhere.");
            return;
        }

        this.SaveData.MealClaimedToday = true;
        this.SaveData.TunnelDigsToday = 0;
        Game1.player.Stamina = Math.Min(Game1.player.MaxStamina, Game1.player.Stamina + 35f);
        this.Save();
        this.Say("Cold porridge, a hard roll, and a bent metal spoon.\n\nYou glance at the guard, then pocket the spoon. It might be useful.");
    }

    public void OnTunnelResult(bool success, float quality)
    {
        if (Game1.currentLocation?.Name != LootCatalog.JailLocation)
            return;

        if (!success)
        {
            this.Say("The spoon slips and clatters on the stone. The guard looks up from his paper. You shove dirt back over the hole and try to look innocent.");
            return;
        }

        this.SaveData.TunnelProgress = Math.Min(3, this.SaveData.TunnelProgress + 1);
        this.SaveData.TunnelDigsToday++;
        Game1.timeOfDay = Math.Min(2550, Game1.timeOfDay + 100);
        Game1.player.Stamina = Math.Max(0f, Game1.player.Stamina - 8f);

        if (this.SaveData.TunnelProgress >= 3)
        {
            this.CompleteEscape();
            return;
        }

        this.Save();
        this.Say($"You scrape and scratch at the mortar with the spoon. Dirt cakes under your nails. The hole is {this.SaveData.TunnelProgress}/3 of the way through the wall.\n\nUse the spoon on the loose stone again later.");
    }

    private void CompleteEscape()
    {
        this.SaveData.InJail = false;
        this.SaveData.JailDaysLeft = 0;
        this.SaveData.TunnelProgress = 0;
        this.SaveData.TunnelDigsToday = 0;
        this.SaveData.Escapes++;
        this.SaveData.Heat = Math.Min(100, this.SaveData.Heat + 12);
        this.SaveData.LastJailDay = 0;
        this.Save();
        Game1.timeOfDay = 2200;
        Game1.warpFarmer("Town", 52, 87, 0);
        Game1.player.playNearbySoundLocal("rockGrab");
        this.Say("With a final scrape, the mortar gives way. You wriggle through a tunnel barely wider than your shoulders, past roots and cold stones, and tumble out behind the graveyard.\n\nYou are free. The bent spoon is yours to keep.");
    }

    private void SpawnDealer(GameLocation location)
    {
        try
        {
            if (location.getCharacterFromName("DCC_Dealer") is not null)
                return;

            AnimatedSprite sprite = new(LootCatalog.DealerCharacterAsset, 0, 16, 32);
            NPC dealer = new(sprite, new Vector2(6 * 64, 4 * 64), location.Name, 2, "DCC_Dealer", null, true)
            {
                HideShadow = false
            };
            dealer.Sprite.StopAnimation();
            dealer.Sprite.CurrentFrame = 0;
            location.characters.Add(dealer);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Could not spawn the dealer. Bush trading will use the menu-only fallback. Technical details: {ex}", LogLevel.Error);
        }
    }

    private void RemoveDealer(GameLocation location)
    {
        try
        {
            NPC? dealer = location.getCharacterFromName("DCC_Dealer");
            if (dealer is not null)
                location.characters.Remove(dealer);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Could not remove the dealer while leaving the hideout. Technical details: {ex}", LogLevel.Warn);
        }
    }

    public CourtVerdict ResolveCourt(int lawyerIndex)
    {
        lawyerIndex = Math.Clamp(lawyerIndex, 0, LootCatalog.Lawyers.Count - 1);
        LawyerDefinition lawyer = LootCatalog.Lawyers[lawyerIndex];
        int seizedValue = this.SaveData.SeizedValue();
        int priors = this.SaveData.Priors;
        int fee = Game1.player.Money >= lawyer.Fee ? lawyer.Fee : 0;
        Game1.player.Money -= fee;

        double chance = lawyer.WinChance + (priors == 0 ? 0.05 : 0) - Math.Min(0.10, priors * 0.02);
        chance = Math.Clamp(chance, 0.10, 0.94);
        int seed = unchecked((int)(Game1.uniqueIDForThisGame / 7 + (ulong)this.SaveData.CourtDay * 104729 + (ulong)lawyerIndex * 31 + (ulong)priors * 97));
        double roll = new Random(seed).NextDouble();
        bool won = roll < chance;
        this.SaveData.CourtPending = false;
        this.SaveData.SeenCourtToday = true;

        if (won)
        {
            this.SaveData.Stash.AddRange(this.SaveData.Seized);
            this.SaveData.Seized.Clear();
            this.SaveData.Heat = Math.Max(0, this.SaveData.Heat - 15);
            this.SaveData.NextInvestigationDay = Game1.Date.TotalDays + 3;
            this.Save();
            return new CourtVerdict
            {
                Won = true,
                LawyerName = lawyer.Name,
                Chance = chance,
                FeePaid = fee,
                Headline = "CASE DISMISSED",
                Detail = $"{lawyer.Name} tore the prosecution's paperwork into confetti. The judge grumbled and let you walk.\n\nYour seized property was returned to your farm stash. The lawyer kept the fee."
            };
        }

        int fine = 150 + (int)(seizedValue * 0.55) + priors * 125;
        int jailDays = Math.Clamp(1 + seizedValue / 700 + priors, 1, 7);
        bool fineOnly = false, jailOnly = false, both = false;
        if (seizedValue < 350 && priors == 0)
            fineOnly = true;
        else if (priors >= 3 || (seizedValue >= 1000 && priors >= 1))
            both = true;
        else if (seizedValue >= 700 || priors >= 2)
            jailOnly = true;
        else if (Game1.player.Money >= fine)
            fineOnly = true;
        else
            jailOnly = true;

        string detail;
        if (fineOnly)
        {
            int paid = Math.Min(fine, Game1.player.Money);
            Game1.player.Money -= paid;
            detail = $"The judge bangs the gavel. \"Guilty. That will be {fine}g, and I do not want to see you in this courtroom again.\"\n\nYou pay {paid}g. The seized goods stay in the evidence room.";
            fine = paid;
        }
        else if (jailOnly)
        {
            this.StartJail(jailDays);
            detail = $"The judge bangs the gavel. \"Guilty. {jailDays} day{(jailDays == 1 ? "" : "s")} in the town jail. Maybe the porridge will teach you something.\"\n\nThe bailiff is already reaching for your arm. The seized goods stay in the evidence room.";
            fine = 0;
        }
        else
        {
            int paid = Math.Min(fine, Game1.player.Money);
            Game1.player.Money -= paid;
            this.StartJail(jailDays);
            detail = $"The judge bangs the gavel. \"Guilty. A {fine}g fine AND {jailDays} day{(jailDays == 1 ? "" : "s")} in jail. Perhaps you will use your time to reflect.\"\n\nYou pay {paid}g. The bailiff escorts you out. The seized goods stay in the evidence room.";
            fine = paid;
        }

        this.SaveData.Seized.Clear();
        this.SaveData.Priors++;
        this.SaveData.Heat = Math.Min(100, this.SaveData.Heat + 5);
        this.Save();
        return new CourtVerdict
        {
            Won = false,
            LawyerName = lawyer.Name,
            Chance = chance,
            FeePaid = fee,
            Fine = fine,
            JailDays = jailOnly || both ? jailDays : 0,
            Headline = "GUILTY",
            Detail = detail
        };
    }

    private void StartJail(int jailDays)
    {
        this.SaveData.InJail = true;
        this.SaveData.JailDaysLeft = Math.Clamp(jailDays, 1, 14);
        this.SaveData.TunnelProgress = 0;
        this.SaveData.TunnelDigsToday = 0;
        this.SaveData.MealClaimedToday = false;
        this.PendingJailWarp = true;
    }
}
