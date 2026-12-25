namespace DontComitCrimes.Framework;

/// <summary>A single stolen item resting in the farm stash or the police evidence locker.</summary>
internal sealed class StashedItem
{
    public string LootId { get; set; } = "";
    public string Name { get; set; } = "";
    public int Value { get; set; }

    public StashedItem() { }

    public StashedItem(LootDefinition loot)
    {
        this.LootId = loot.Id;
        this.Name = loot.Name;
        this.Value = loot.Price;
    }
}

/// <summary>All per-save crime state. Saved with the save file through SMAPI's save data API.</summary>
internal sealed class CrimeState
{
    public int Version { get; set; } = 1;

    /// <summary>Town-wide suspicion, 0-100. Rises with crime and makes gossip travel faster.</summary>
    public int Heat { get; set; }

    public int TotalStolenValue { get; set; }
    public int TotalLaunderedValue { get; set; }
    public int Confiscations { get; set; }
    public int Priors { get; set; }
    public int Escapes { get; set; }
    public int SuccessfulHeists { get; set; }

    /// <summary>Earliest day a new police investigation may start after hiding goods.</summary>
    public int NextInvestigationDay { get; set; }

    public bool InvestigationActive { get; set; }
    public int DaysUntilSearch { get; set; }

    /// <summary>HUD notices queued for the next morning.</summary>
    public List<string> MorningNotices { get; set; } = new();

    public List<StashedItem> Stash { get; set; } = new();
    public List<StashedItem> Seized { get; set; } = new();

    /// <summary>Money the dealer left under the door during the night.</summary>
    public int PendingPayout { get; set; }

    /// <summary>Spot keys ("cash:ManorHouse:22:3") mapped to the last day they were robbed.</summary>
    public Dictionary<string, int> SpotLastStolenDay { get; set; } = new();

    public bool CourtPending { get; set; }
    public int CourtDay { get; set; }

    public bool InJail { get; set; }
    public int JailDaysLeft { get; set; }
    public int TunnelProgress { get; set; }
    public int TunnelDigsToday { get; set; }
    public bool MealClaimedToday { get; set; }
    public int LastJailDay { get; set; }

    public bool FriendMet { get; set; }
    public bool DealerMet { get; set; }
    public bool NoteExplained { get; set; }
    public bool HideHintShown { get; set; }
    public bool PickpocketHintShown { get; set; }
    public bool StealHintShown { get; set; }
    public bool BreakInHintShown { get; set; }
    public bool DealerHintShown { get; set; }
    public bool InvestigationHintShown { get; set; }
    public bool PickpocketTutorialSeen { get; set; }
    public bool IntroShown { get; set; }

    /// <summary>Dealer visit days already announced by the friend, so he does not repeat himself.</summary>
    public int LastHintedDealerDay { get; set; } = -1;

    public bool SeenCourtToday { get; set; }

    public void Normalize()
    {
        this.Heat = Math.Clamp(this.Heat, 0, 100);
        this.DaysUntilSearch = Math.Clamp(this.DaysUntilSearch, 0, 14);
        this.JailDaysLeft = Math.Clamp(this.JailDaysLeft, 0, 28);
        this.TunnelProgress = Math.Clamp(this.TunnelProgress, 0, 3);
        this.PendingPayout = Math.Max(0, this.PendingPayout);

        this.Stash ??= new List<StashedItem>();
        this.Seized ??= new List<StashedItem>();
        this.MorningNotices ??= new List<string>();
        this.SpotLastStolenDay ??= new Dictionary<string, int>();

        this.Stash.RemoveAll(item => item is null || string.IsNullOrWhiteSpace(item.LootId));
        this.Seized.RemoveAll(item => item is null || string.IsNullOrWhiteSpace(item.LootId));
        foreach (StashedItem item in this.Stash.Concat(this.Seized))
        {
            LootDefinition? loot = LootCatalog.Find(item.LootId);
            if (loot is not null)
            {
                item.Name = loot.Name;
                item.Value = loot.Price;
            }
        }
    }

    public int StashValue()
    {
        return this.Stash.Sum(item => item.Value);
    }

    public int SeizedValue()
    {
        return this.Seized.Sum(item => item.Value);
    }
}
