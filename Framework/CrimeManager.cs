using DontComitCrimes.Menus;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace DontComitCrimes.Framework;

/// <summary>Owns the per-save crime state and runs all gameplay systems.</summary>
internal sealed partial class CrimeManager
{
    private const string SaveDataKey = "crime-state";
    private readonly IModHelper Helper;
    private readonly IMonitor Monitor;
    private readonly ModConfig Config;

    private CrimeState SaveData = new();
    private bool PendingJailWarp;
    private bool PendingCourtOpen;
    private Texture2D? ItemTexture;
    private Texture2D? PortraitTexture;

    public CrimeManager(IModHelper helper, IMonitor monitor, ModConfig config)
    {
        this.Helper = helper;
        this.Monitor = monitor;
        this.Config = config;
    }

    public CrimeState State => this.SaveData;
    public ModConfig Settings => this.Config;

    public void Subscribe()
    {
        this.Helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        this.Helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        this.Helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
        this.Helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        this.Helper.Events.Input.ButtonsChanged += this.OnButtonsChanged;
        this.Helper.Events.Player.Warped += this.OnWarped;
        this.Helper.Events.Display.RenderedWorld += this.OnRenderedWorld;
    }

    public void Save()
    {
        this.SaveData.Normalize();
        this.Helper.Data.WriteSaveData(SaveDataKey, this.SaveData);
    }

    public void ReloadConfig()
    {
        // The config object is shared with ModEntry; nothing to reload here.
    }

    public void Notify(string text)
    {
        Game1.addHUDMessage(new HUDMessage(text, HUDMessage.newQuest_type));
    }

    public void Say(string text)
    {
        Game1.activeClickableMenu = new DialogueBox(text);
    }

    public Texture2D GetPortraitTexture()
    {
        this.PortraitTexture ??= this.Helper.ModContent.Load<Texture2D>(LootCatalog.PortraitTexture);
        return this.PortraitTexture;
    }

    public Texture2D GetItemTexture()
    {
        this.ItemTexture ??= this.Helper.ModContent.Load<Texture2D>("assets/items.png");
        return this.ItemTexture;
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        this.PendingJailWarp = false;
        this.PendingCourtOpen = false;
        try
        {
            this.SaveData = this.Helper.Data.ReadSaveData<CrimeState>(SaveDataKey) ?? new CrimeState();
            this.SaveData.Normalize();
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Could not read saved crime data; starting a fresh criminal record. Technical details: {ex}", LogLevel.Warn);
            this.SaveData = new CrimeState();
        }

        if (!Context.IsMainPlayer)
            this.Monitor.Log("This mod's story systems are designed for single-player. Farmhands share the host's save data.", LogLevel.Info);

        // If the player saved on the morning of a hearing before it opened, make sure they still get their day in court.
        if (Context.IsMainPlayer && this.SaveData.CourtPending && !this.SaveData.InJail && Game1.Date.TotalDays >= this.SaveData.CourtDay)
            this.PendingCourtOpen = true;
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.PendingJailWarp = false;
        this.PendingCourtOpen = false;
        this.SaveData = new CrimeState();
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;

        int today = Game1.Date.TotalDays;
        this.SaveData.MealClaimedToday = false;
        this.SaveData.TunnelDigsToday = 0;
        this.SaveData.SeenCourtToday = false;
        this.PendingCourtOpen = false;

        if (this.Config.TutorialMessages && !this.SaveData.IntroShown)
        {
            this.SaveData.IntroShown = true;
            this.SaveData.MorningNotices.Add($"Don't Commit Crimes is active. Press [{this.Config.LedgerKey}] any time for your black ledger. Pickpocket with [{this.Config.PickpocketKey}], steal with [{this.Config.StealKey}], hide loot with [{this.Config.StashKey}], talk with [{this.Config.TalkKey}], and pick locks with [{this.Config.BreakInKey}].");
        }

        this.PayDealerEnvelope();
        this.HandleJailMorning(today);
        this.HandleInvestigationMorning(today);
        this.QueueCourtIfDue(today);
        this.ShowMorningNotices();
        this.Save();
    }

    private void PayDealerEnvelope()
    {
        if (this.SaveData.PendingPayout <= 0)
            return;

        int payout = this.SaveData.PendingPayout;
        this.SaveData.PendingPayout = 0;
        Game1.player.Money += payout;
        this.Notify($"A plain envelope was shoved under your door in the night: {payout}g. Word from the bush: pleasure doing business.");
    }

    private void HandleJailMorning(int today)
    {
        if (!this.SaveData.InJail)
            return;

        this.SaveData.JailDaysLeft = Math.Max(0, this.SaveData.JailDaysLeft - 1);
        if (this.SaveData.JailDaysLeft <= 0)
        {
            this.SaveData.InJail = false;
            this.SaveData.TunnelProgress = 0;
            this.SaveData.TunnelDigsToday = 0;
            this.SaveData.LastJailDay = 0;
            this.Notify("You served your time. The guard opens the cell door and points you toward home. Try to stay out of trouble.");
            return;
        }

        this.SaveData.LastJailDay = today;
        this.PendingJailWarp = true;
        this.SaveData.MorningNotices.Add($"Day {this.SaveData.JailDaysLeft} of your sentence. The porridge is cold. The wall is still stone.");
    }

    private void HandleInvestigationMorning(int today)
    {
        if (this.SaveData.InJail || this.SaveData.CourtPending)
            return;

        // Gossip needs a day to reach Lewis, then the police spend a day searching town before visiting the farm.
        if (!this.SaveData.InvestigationActive && this.SaveData.Stash.Count > 0 && today >= this.SaveData.NextInvestigationDay)
        {
            this.SaveData.InvestigationActive = true;
            this.SaveData.DaysUntilSearch = 2;
            this.SaveData.MorningNotices.Add("Rumors are going around town about missing property. Lewis was seen talking to the police.");

            if (!this.SaveData.InvestigationHintShown)
            {
                this.SaveData.MorningNotices.Add("The police will search town before they search your farm. Move or sell anything you have hidden before they arrive.");
                this.SaveData.InvestigationHintShown = true;
            }
        }

        if (!this.SaveData.InvestigationActive)
            return;

        if (this.SaveData.DaysUntilSearch > 1)
        {
            this.SaveData.DaysUntilSearch--;
            string[] places = { "Pierre's store", "the saloon", "the blacksmith", "the museum", "the animal shop" };
            string place = places[(today + this.SaveData.Heat) % places.Length];
            this.SaveData.MorningNotices.Add($"Police searched {place} and several homes. They are asking who has been spending too freely.");
            return;
        }

        // Search day: look at the farm stash.
        this.SaveData.InvestigationActive = false;
        if (this.SaveData.Stash.Count == 0)
        {
            this.SaveData.MorningNotices.Add("Police searched your farm and found nothing. They left, red-faced and empty-handed.");
            this.SaveData.Heat = Math.Max(0, this.SaveData.Heat - 15);
            this.SaveData.NextInvestigationDay = today + 2;
            return;
        }

        int searchSeed = unchecked((int)(Game1.uniqueIDForThisGame + (ulong)today * 7919 + (ulong)this.SaveData.Heat));
        double roll = new Random(searchSeed).NextDouble();
        bool found = roll <= Math.Clamp(this.Config.SearchDiscoveryChance, 0f, 1f);
        if (!found)
        {
            this.SaveData.MorningNotices.Add("Police searched your farm. They kicked over a few bushes and left without finding your stash.");
            this.SaveData.NextInvestigationDay = today + 1;
            return;
        }

        int value = this.SaveData.StashValue();
        this.SaveData.Seized.AddRange(this.SaveData.Stash);
        this.SaveData.Stash.Clear();
        this.SaveData.CourtPending = true;
        this.SaveData.CourtDay = today + 1;
        this.SaveData.Heat = Math.Min(100, this.SaveData.Heat + 10);
        this.SaveData.MorningNotices.Add($"Police found stolen property hidden on your farm (worth {value}g). You are ordered to appear in court tomorrow morning.");
    }

    private void QueueCourtIfDue(int today)
    {
        if (this.SaveData.InJail || !this.SaveData.CourtPending || today < this.SaveData.CourtDay)
            return;

        this.PendingCourtOpen = true;
        this.SaveData.MorningNotices.Add("Court is in session today. The judge is already banging the gavel.");
    }

    private void ShowMorningNotices()
    {
        foreach (string notice in this.SaveData.MorningNotices)
            this.Notify(notice);
        this.SaveData.MorningNotices.Clear();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsPlayerFree || Game1.activeClickableMenu is not null)
            return;
        if (Game1.eventUp || Game1.killScreen || Game1.fadeToBlack || Game1.isWarping)
            return;

        if (this.PendingJailWarp)
        {
            this.PendingJailWarp = false;
            this.WarpToJail();
            return;
        }

        if (this.PendingCourtOpen && !this.SaveData.SeenCourtToday)
        {
            this.PendingCourtOpen = false;
            this.SaveData.SeenCourtToday = true;
            Game1.activeClickableMenu = new CourtMenu(this);
        }
    }

    private void WarpToJail()
    {
        try
        {
            this.SaveData.MealClaimedToday = false;
            this.SaveData.TunnelDigsToday = 0;
            Game1.warpFarmer(LootCatalog.JailLocation, LootCatalog.JailArrivalX, LootCatalog.JailArrivalY, 0);
            this.Save();
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Could not warp the player to jail. Technical details: {ex}", LogLevel.Error);
            this.Notify("The jail transport paperwork was lost. You stay home today.");
        }
    }

    private void OnWarped(object? sender, WarpedEventArgs e)
    {
        if (!Context.IsWorldReady || e.NewLocation is null)
            return;

        if (e.OldLocation?.Name == LootCatalog.BushLocation)
            this.RemoveDealer(e.OldLocation);

        string name = e.NewLocation.Name;
        if (name == LootCatalog.BushLocation)
        {
            this.SpawnDealer(e.NewLocation);
            this.Helper.Input.SuppressActiveKeybinds(this.Config.TalkKey);
        }
        else if (name == "FarmHouse" || name == "Farm")
        {
            this.ShowHideHint();
        }
        else if (name == LootCatalog.JailLocation)
        {
            this.Helper.Input.SuppressActiveKeybinds(this.Config.StealKey);
        }

        if (name == LootCatalog.BushLocation && this.Config.TutorialMessages)
            this.Notify("The dealer is here. Press the talk key near him to do business, or step back through the doorway to leave.");
    }

    private void ShowHideHint()
    {
        if (this.SaveData.HideHintShown || this.SaveData.Stash.Count > 0)
            return;
        if (Game1.player.Items.All(item => item?.modData?.ContainsKey(LootCatalog.StealFlag) != true))
            return;

        this.SaveData.HideHintShown = true;
        this.Notify($"You are carrying stolen goods. Press [{this.Config.StashKey}] near the loose floorboard in the farmhouse (or anywhere on the farm) to hide them.");
        this.Save();
    }

    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsPlayerFree || Game1.activeClickableMenu is not null || Game1.eventUp)
            return;
        if (!Context.IsMainPlayer)
            return;

        try
        {
            if (this.Config.LedgerKey.JustPressed())
            {
                Game1.activeClickableMenu = new LedgerMenu(this);
                this.Helper.Input.SuppressActiveKeybinds(this.Config.LedgerKey);
                return;
            }

            if (this.SaveData.InJail || Game1.currentLocation?.Name == LootCatalog.JailLocation)
            {
                if (this.Config.StealKey.JustPressed() || this.Config.TalkKey.JustPressed())
                {
                    this.HandleJailInteraction();
                    this.Helper.Input.SuppressActiveKeybinds(this.Config.StealKey);
                    this.Helper.Input.SuppressActiveKeybinds(this.Config.TalkKey);
                }
                return;
            }

            if (this.Config.StashKey.JustPressed())
            {
                this.Helper.Input.SuppressActiveKeybinds(this.Config.StashKey);
                this.HandleStashKey();
                return;
            }

            if (this.Config.TalkKey.JustPressed())
            {
                this.Helper.Input.SuppressActiveKeybinds(this.Config.TalkKey);
                this.HandleTalkKey();
                return;
            }

            if (this.Config.BreakInKey.JustPressed())
            {
                this.Helper.Input.SuppressActiveKeybinds(this.Config.BreakInKey);
                this.TryBreakIn();
                return;
            }

            if (this.Config.PickpocketKey.JustPressed())
            {
                NPC? target = WitnessService.FindPickpocketTarget(Game1.player);
                if (target is not null)
                {
                    this.Helper.Input.SuppressActiveKeybinds(this.Config.PickpocketKey);
                    this.BeginPickpocket(target);
                    return;
                }

                if (this.Config.TutorialMessages && !this.SaveData.PickpocketHintShown)
                {
                    this.SaveData.PickpocketHintShown = true;
                    this.Notify($"Stand right next to an awake villager and press [{this.Config.PickpocketKey}] to try lifting their wallet. Three clean lifts win; one slip gets you caught.");
                    this.Save();
                }
            }

            if (this.Config.StealKey.JustPressed())
            {
                this.Helper.Input.SuppressActiveKeybinds(this.Config.StealKey);
                this.TryStealKey();
            }
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Input handler failed. Impact: the current crime action did nothing. Technical details: {ex}", LogLevel.Error);
            this.Notify("Something went wrong. Check the SMAPI log for details.");
        }
    }

    public void HandleStashKey()
    {
        GameLocation? location = Game1.currentLocation;
        if (location is null)
            return;

        if (location.Name == "FarmHouse")
        {
            Vector2 stash = new(LootCatalog.StashTileX, LootCatalog.StashTileY);
            if (Vector2.Distance(Game1.player.Tile, stash) <= 3.2f)
            {
                Game1.activeClickableMenu = new StashMenu(this);
                return;
            }

            this.Notify($"The loose floorboard is in the middle of the farmhouse floor. Stand near it (tile {LootCatalog.StashTileX}, {LootCatalog.StashTileY}) and press [{this.Config.StashKey}].");
            return;
        }

        if (location.Name == "Farm")
        {
            Game1.activeClickableMenu = new StashMenu(this);
            return;
        }

        this.Say("You can only hide stolen goods on your own farm. Anywhere else is asking to be caught.");
    }

    public void HandleTalkKey()
    {
        GameLocation? location = Game1.currentLocation;
        if (location is null)
            return;

        if (location.Name == LootCatalog.BushLocation)
        {
            Game1.activeClickableMenu = new DealerMenu(this);
            return;
        }

        if (location.Name != "Town")
            return;

        Vector2 friendTile = new(LootCatalog.FriendTrashTileX, LootCatalog.FriendTrashTileY);
        if (Vector2.Distance(Game1.player.Tile, friendTile) <= 2.8f)
        {
            this.TalkToFriend();
            return;
        }

        Vector2 bushTile = new(LootCatalog.BushTileX, LootCatalog.BushTileY);
        if (Vector2.Distance(Game1.player.Tile, bushTile) <= 2.8f)
        {
            if (this.IsDealerNightToday())
                this.EnterBush();
            else
                this.Say("A big, dense bush beside the graveyard. A slip of paper is pinned under a thorn, but it is blank tonight. Nothing to do here until the dealer comes.");
        }
    }

    public void EnterBush()
    {
        if (!this.IsDealerNightToday())
        {
            this.Say("The note is blank. A man in a hood does not do business on a night like this.");
            return;
        }

        this.Helper.Input.SuppressActiveKeybinds(this.Config.TalkKey);
        Game1.warpFarmer(LootCatalog.BushLocation, 6, 6, 0);
    }

    public void TryStealKey()
    {
        GameLocation? location = Game1.currentLocation;
        if (location is null)
            return;

        if (location.Name == "SeedShop" && this.IsNearSeedShelf())
        {
            this.BeginSeedShoplift();
            return;
        }

        this.TryStealNearestSpot();
    }

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (!Context.IsWorldReady || !this.Config.ShowSpotMarkers || Game1.currentLocation is null || Game1.eventUp)
            return;
        if (Game1.currentLocation.Name == LootCatalog.JailLocation || Game1.currentLocation.Name == LootCatalog.BushLocation)
            return;

        try
        {
            Texture2D texture = this.GetItemTexture();
            string locName = Game1.currentLocation.Name;
            float time = (float)Game1.currentGameTime.TotalGameTime.TotalSeconds;

            foreach (SpotDefinition spot in LootCatalog.Spots)
            {
                if (spot.Location != locName || !this.IsSpotAvailable(spot))
                    continue;

                this.DrawWorldIcon(e.SpriteBatch, texture, 19, new Vector2(spot.Tile.X * 64 + 32, spot.Tile.Y * 64 + 24 - (float)Math.Sin(time * 3 + spot.Tile.X) * 3f), 1.5f);
            }

            if (locName == "Town" && this.IsDealerNightToday())
                this.DrawWorldIcon(e.SpriteBatch, texture, 18, new Vector2((LootCatalog.BushTileX + 0.5f) * 64 + 14, (LootCatalog.BushTileY - 0.4f) * 64 - (float)Math.Sin(time * 2.5) * 2f), 1.5f);

            if (locName == "FarmHouse" && this.SaveData.Stash.Count > 0)
                this.DrawWorldIcon(e.SpriteBatch, texture, 21, new Vector2((LootCatalog.StashTileX + 0.5f) * 64, (LootCatalog.StashTileY + 0.4f) * 64), 1f);

            if (locName == LootCatalog.JailLocation && this.SaveData.TunnelProgress > 0)
                this.DrawWorldIcon(e.SpriteBatch, texture, 16, new Vector2((LootCatalog.JailTunnelX + 0.5f) * 64, (LootCatalog.JailTunnelY + 0.8f) * 64), 1f);
        }
        catch (Exception ex)
        {
            this.Monitor.LogOnce($"Could not draw world markers; they are disabled for this session. Technical details: {ex}", LogLevel.Warn);
            this.Config.ShowSpotMarkers = false;
        }
    }

    private void DrawWorldIcon(SpriteBatch batch, Texture2D texture, int index, Vector2 worldPosition, float scale)
    {
        Rectangle source = new((index % 8) * 16, (index / 8) * 16, 16, 16);
        batch.Draw(texture, worldPosition, source, Color.White, 0f, new Vector2(8, 8), scale, SpriteEffects.None, 0.9999f);
    }
}
