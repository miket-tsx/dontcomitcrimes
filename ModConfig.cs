using StardewModdingAPI;
using StardewModdingAPI.Utilities;

namespace DontComitCrimes;

/// <summary>The player-editable settings saved in config.json.</summary>
internal sealed class ModConfig
{
    public KeybindList PickpocketKey { get; set; } = KeybindList.Parse("R");
    public KeybindList StealKey { get; set; } = KeybindList.Parse("V");
    public KeybindList BreakInKey { get; set; } = KeybindList.Parse("B");
    public KeybindList StashKey { get; set; } = KeybindList.Parse("H");
    public KeybindList TalkKey { get; set; } = KeybindList.Parse("T");
    public KeybindList LedgerKey { get; set; } = KeybindList.Parse("K");

    /// <summary>How many tiles away an awake NPC can notice a crime.</summary>
    public int WitnessRadius { get; set; } = 8;

    /// <summary>Enable the short pickpocket timing game. When false, pickpocketing is an instant roll.</summary>
    public bool PickpocketMinigame { get; set; } = true;

    /// <summary>Show a small glint over steal spots that are still available today.</summary>
    public bool ShowSpotMarkers { get; set; } = true;

    /// <summary>Display short tutorial HUD messages the first time a system matters.</summary>
    public bool TutorialMessages { get; set; } = true;

    /// <summary>Number of nights between dealer visits. Vanilla is every third night.</summary>
    public int DealerVisitInterval { get; set; } = 3;

    /// <summary>Chance (0-1) a hidden stash is discovered on the police search day.</summary>
    public float SearchDiscoveryChance { get; set; } = 1f;

    /// <summary>Repair settings that are missing or out of range in an old config file.</summary>
    public void Normalize()
    {
        this.WitnessRadius = Math.Clamp(this.WitnessRadius, 3, 14);
        this.DealerVisitInterval = Math.Clamp(this.DealerVisitInterval, 1, 14);
        this.SearchDiscoveryChance = Math.Clamp(this.SearchDiscoveryChance, 0f, 1f);
        this.PickpocketKey ??= KeybindList.Parse("R");
        this.StealKey ??= KeybindList.Parse("V");
        this.BreakInKey ??= KeybindList.Parse("B");
        this.StashKey ??= KeybindList.Parse("H");
        this.TalkKey ??= KeybindList.Parse("T");
        this.LedgerKey ??= KeybindList.Parse("K");
    }
}
