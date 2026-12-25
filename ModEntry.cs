using DontComitCrimes.Framework;
using StardewModdingAPI;

namespace DontComitCrimes;

/// <summary>Mod entry point. Keeps only SMAPI wiring here; everything else lives in managers and menus.</summary>
public sealed class ModEntry : Mod
{
    private ModConfig Config = null!;
    private CrimeManager Crime = null!;

    public override void Entry(IModHelper helper)
    {
        this.Config = helper.ReadConfig<ModConfig>();
        this.Config.Normalize();

        this.Crime = new CrimeManager(helper, this.Monitor, this.Config);
        AssetManager assets = new AssetManager(helper, this.Monitor);
        assets.Register();
        this.Crime.Subscribe();

        helper.ConsoleCommands.Add(
            "dcc_status",
            "Print your current Don't Commit Crimes status, stash, and investigation state to the SMAPI console.",
            this.PrintStatus
        );
    }

    private void PrintStatus(string command, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("Load a save first.", LogLevel.Info);
            return;
        }

        CrimeState s = this.Crime.State;
        this.Monitor.Log(
            $"Heat {s.Heat}/100 | Stash {s.Stash.Count} item(s), {s.StashValue()}g | Seized {s.Seized.Count} item(s), {s.SeizedValue()}g | " +
            $"Investigation {(s.InvestigationActive ? $"active, search in {s.DaysUntilSearch} day(s)" : "inactive")} | Court pending {s.CourtPending} (day {s.CourtDay}) | " +
            $"Jail {s.InJail} ({s.JailDaysLeft} day(s) left, tunnel {s.TunnelProgress}/3) | Pending payout {s.PendingPayout}g | " +
            $"Heists {s.SuccessfulHeists}, priors {s.Priors}, escapes {s.Escapes}",
            LogLevel.Info
        );
    }
}
