using DontComitCrimes.Framework;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace DontComitCrimes.Menus;

/// <summary>A small status sheet: heat, stash, investigation, dealer, and record.</summary>
internal sealed class LedgerMenu : BaseModMenu
{
    private readonly CrimeManager Manager;
    private readonly Texture2D Items;

    public LedgerMenu(CrimeManager manager)
        : base(760, 560)
    {
        this.Manager = manager;
        this.Items = manager.GetItemTexture();
        this.AddButton(new Rectangle(this.xPositionOnScreen + this.width / 2 - 100, this.yPositionOnScreen + this.height - 90, 200, 56), "Close", () => this.exitThisMenu());
    }

    public override void draw(SpriteBatch b)
    {
        this.Dim(b);
        int x = this.xPositionOnScreen;
        int y = this.yPositionOnScreen;
        this.Panel(b, x, y, this.width, this.height);
        DrawItemIcon(b, this.Items, 21, x + 58, y + 34, 40);
        Centered(b, "The Black Ledger", x + this.width / 2, y + 34, Game1.dialogueFont, Ink);

        CrimeState s = this.Manager.State;
        int left = x + 70;
        int right = x + 420;
        int row = y + 108;
        int gap = 38;

        Text(b, "Town heat", new Vector2(left, row), Game1.smallFont, Ink);
        Rectangle bar = new(left + 130, row + 4, 150, 20);
        b.Draw(Game1.staminaRect, bar, new Color(60, 44, 34));
        int fill = (int)(bar.Width * s.Heat / 100f);
        Color heatColor = s.Heat < 35 ? new Color(94, 154, 88) : s.Heat < 70 ? new Color(214, 158, 62) : new Color(186, 64, 58);
        b.Draw(Game1.staminaRect, new Rectangle(bar.X + 2, bar.Y + 2, Math.Max(0, fill - 4), bar.Height - 4), heatColor);
        Text(b, $"{s.Heat}/100", new Vector2(bar.Right + 10, row), Game1.smallFont, MutedInk);

        Text(b, "Stash value", new Vector2(left, row + gap), Game1.smallFont, Ink);
        Text(b, $"{s.StashValue()}g  ({s.Stash.Count} hidden)", new Vector2(left + 130, row + gap), Game1.smallFont, MutedInk);
        Text(b, "On you", new Vector2(left, row + gap * 2), Game1.smallFont, Ink);
        Text(b, $"{s.TotalStolenValue}g stolen in total", new Vector2(left + 130, row + gap * 2), Game1.smallFont, MutedInk);
        Text(b, "Laundered", new Vector2(left, row + gap * 3), Game1.smallFont, Ink);
        Text(b, $"{s.TotalLaunderedValue}g through the bush", new Vector2(left + 130, row + gap * 3), Game1.smallFont, MutedInk);
        Text(b, "Police", new Vector2(left, row + gap * 4), Game1.smallFont, Ink);
        string police = s.InJail
            ? $"You are in jail ({s.JailDaysLeft} day(s) left)"
            : s.CourtPending
                ? $"Court date in {Math.Max(0, s.CourtDay - Game1.Date.TotalDays)} day(s)"
                : s.InvestigationActive
                    ? $"Searching town. Farm search in {Math.Max(0, s.DaysUntilSearch)} day(s)"
                    : "No active case";
        Text(b, police, new Vector2(left + 130, row + gap * 4), Game1.smallFont, s.InvestigationActive || s.CourtPending || s.InJail ? BadInk : MutedInk);

        Text(b, "Dealer", new Vector2(right, row), Game1.smallFont, Ink);
        int days = this.Manager.DaysUntilDealer();
        string dealer = days == 0 ? "Tonight, at the bush by the graveyard" : $"In {days} night(s). Ask Bandit for details.";
        Paragraph(b, dealer, new Rectangle(right + 100, row, 190, 60), MutedInk);

        Text(b, "Record", new Vector2(right, row + gap * 2), Game1.smallFont, Ink);
        Paragraph(b, $"{s.SuccessfulHeists} successful heists\n{s.Confiscations} confiscation(s)\n{s.Priors} conviction(s), {s.Escapes} escape(s)", new Rectangle(right + 100, row + gap * 2, 200, 100), MutedInk);

        Rectangle info = new(x + 64, y + 344, this.width - 128, 112);
        b.Draw(Game1.staminaRect, info, new Color(190, 160, 112) * 0.4f);
        string summary = "Hide stolen goods on your farm. The police search town first, then the farm. If they find your stash, it is court time: better lawyers cost more and win more often.";
        if (s.PendingPayout > 0)
            summary = $"The dealer left {s.PendingPayout}g under your door. It will be paid at the start of the next day.\n\n" + summary;
        Paragraph(b, summary, new Rectangle(info.X + 16, info.Y + 12, info.Width - 32, info.Height - 20), MutedInk);

        this.DrawButtons(b);
        this.drawMouse(b);
    }
}
