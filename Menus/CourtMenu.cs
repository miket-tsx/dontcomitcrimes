using DontComitCrimes.Framework;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace DontComitCrimes.Menus;

/// <summary>Choose a lawyer, then watch the judge bang the gavel. Better lawyers cost more and win more often.</summary>
internal sealed class CourtMenu : BaseModMenu
{
    private readonly CrimeManager Manager;
    private readonly Texture2D Portraits;
    private CourtVerdict? Verdict;

    public CourtMenu(CrimeManager manager)
        : base(1000, 690)
    {
        this.Manager = manager;
        this.Portraits = manager.GetPortraitTexture();
    }

    private Rectangle CardBounds(int index)
    {
        int gap = 14;
        int cardWidth = 212;
        int cardHeight = 320;
        int startX = this.xPositionOnScreen + (this.width - (cardWidth * 4 + gap * 3)) / 2;
        int y = this.yPositionOnScreen + 232;
        return new Rectangle(startX + index * (cardWidth + gap), y, cardWidth, cardHeight);
    }

    private void Hire(int index)
    {
        LawyerDefinition lawyer = LootCatalog.Lawyers[index];
        if (Game1.player.Money < lawyer.Fee)
            return;

        this.Verdict = this.Manager.ResolveCourt(index);
        this.Buttons.Clear();
        this.AddButton(new Rectangle(this.xPositionOnScreen + this.width / 2 - 140, this.yPositionOnScreen + this.height - 94, 280, 60), "Accept the Ruling", () => this.exitThisMenu());
        Game1.playSound(this.Verdict.Won ? "reward" : "thudStep");
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.Verdict is null)
        {
            for (int i = 0; i < LootCatalog.Lawyers.Count; i++)
            {
                if (this.CardBounds(i).Contains(x, y))
                {
                    if (Game1.player.Money >= LootCatalog.Lawyers[i].Fee)
                    {
                        Game1.playSound("smallSelect");
                        this.Hire(i);
                    }
                    else
                    {
                        Game1.playSound("cancel");
                        this.Manager.Notify("You cannot afford that lawyer.");
                    }
                    return;
                }
            }

            return;
        }

        base.receiveLeftClick(x, y, playSound);
    }

    public override void receiveKeyPress(Keys key)
    {
        if (this.Verdict is not null && key is Keys.Escape or Keys.Enter or Keys.Space)
            this.exitThisMenu();
    }

    public override void draw(SpriteBatch b)
    {
        this.Dim(b);
        int x = this.xPositionOnScreen;
        int y = this.yPositionOnScreen;
        this.Panel(b, x, y, this.width, this.height);
        if (this.Verdict is null)
            this.DrawLawyerChoice(b, x, y);
        else
            this.DrawVerdict(b, x, y);
        this.drawMouse(b);
    }

    private void DrawLawyerChoice(SpriteBatch b, int x, int y)
    {
        Centered(b, "Pelican Town Courthouse", x + this.width / 2, y + 30, Game1.dialogueFont, Ink);
        Centered(b, $"The People vs. {Game1.player.Name}", x + this.width / 2, y + 72, Game1.smallFont, MutedInk);

        CrimeState s = this.Manager.State;
        int boxX = x + 70;
        int boxY = y + 102;
        int boxW = this.width - 140;
        int boxH = 102;
        b.Draw(Game1.staminaRect, new Rectangle(boxX, boxY, boxW, boxH), new Color(196, 166, 118) * 0.45f);
        DrawPortrait(b, this.Portraits, 4, boxX + 14, boxY + 14, 70);
        Text(b, "The prosecutor reads the charges: theft, burglary, and one very missing pool table.", new Vector2(boxX + 100, boxY + 12), Game1.smallFont, Ink);
        Text(b, $"Evidence seized: {s.SeizedValue()}g   |   Prior convictions: {s.Priors}   |   Your gold: {Game1.player.Money}g", new Vector2(boxX + 100, boxY + 42), Game1.smallFont, MutedInk);
        Text(b, "Pick a lawyer. You pay the fee up front, win or lose. The judge is already reaching for his gavel.", new Vector2(boxX + 100, boxY + 68), Game1.smallFont, BadInk);

        for (int i = 0; i < LootCatalog.Lawyers.Count; i++)
        {
            LawyerDefinition lawyer = LootCatalog.Lawyers[i];
            Rectangle card = this.CardBounds(i);
            bool affordable = Game1.player.Money >= lawyer.Fee;
            bool hover = card.Contains(Game1.getMouseX(), Game1.getMouseY());
            Color tint = !affordable ? Color.Gray * 0.7f : hover ? new Color(255, 240, 186) : Color.White;
            IClickableMenu.drawTextureBox(b, card.X, card.Y, card.Width, card.Height, tint);
            int cx = card.Center.X;
            DrawPortrait(b, this.Portraits, lawyer.PortraitIndex, cx - 38, card.Y + 18, 76, affordable ? Color.White : Color.Gray);
            Centered(b, lawyer.Name, cx, card.Y + 102, Game1.smallFont, affordable ? Ink : new Color(90, 84, 78));
            Centered(b, lawyer.Fee == 0 ? "Free" : $"{lawyer.Fee}g", cx, card.Y + 130, Game1.smallFont, affordable ? GoodInk : BadInk);
            double shownChance = Math.Clamp(lawyer.WinChance + (this.Manager.State.Priors == 0 ? 0.05 : 0) - Math.Min(0.10, this.Manager.State.Priors * 0.02), 0.10, 0.94);
            Centered(b, $"Win chance: {(int)Math.Round(shownChance * 100)}%", cx, card.Y + 158, Game1.smallFont, Ink);
            b.Draw(Game1.staminaRect, new Rectangle(card.X + 34, card.Y + 190, card.Width - 68, 2), new Color(130, 102, 72));
            Paragraph(b, lawyer.Blurb, new Rectangle(card.X + 20, card.Y + 204, card.Width - 40, 72), MutedInk);
            Centered(b, affordable ? (hover ? "HIRE" : "Choose") : "Cannot afford", cx, card.Bottom - 34, Game1.smallFont, affordable ? Ink : BadInk);
        }
    }

    private void DrawVerdict(SpriteBatch b, int x, int y)
    {
        CourtVerdict v = this.Verdict!;
        Centered(b, "Pelican Town Courthouse", x + this.width / 2, y + 30, Game1.dialogueFont, Ink);
        Color headlineColor = v.Won ? GoodInk : BadInk;

        DrawPortrait(b, this.Portraits, 4, x + 80, y + 96, 96);
        b.DrawString(Game1.dialogueFont, v.Headline, new Vector2(x + 210, y + 92), headlineColor);
        Text(b, $"Your lawyer: {v.LawyerName}   |   Win chance: {(int)Math.Round(v.Chance * 100)}%", new Vector2(x + 212, y + 144), Game1.smallFont, MutedInk);
        Text(b, $"Lawyer fee paid: {v.FeePaid}g   |   Fine: {v.Fine}g   |   Jail: {v.JailDays} day(s)", new Vector2(x + 212, y + 170), Game1.smallFont, Ink);

        Rectangle body = new(x + 72, y + 220, this.width - 144, 300);
        b.Draw(Game1.staminaRect, body, new Color(196, 166, 118) * 0.45f);
        DrawPortrait(b, this.Portraits, v.Won ? 3 : 4, body.Right - 84, body.Y + 16, 64);
        Paragraph(b, v.Detail, new Rectangle(body.X + 18, body.Y + 18, body.Width - 128, body.Height - 32), Ink);

        string aftermath;
        CrimeState s = this.Manager.State;
        if (v.Won)
            aftermath = "You walk out into the sunlight. Your seized goods are back in your farm stash, and the town will talk about this for a week.";
        else if (s.InJail)
            aftermath = "The bailiff is waiting. You will wake up in the town jail. Try not to make friends with the porridge. The bent spoon from your meal tray might be more useful than it looks.";
        else
            aftermath = "The gavel echoes. Your gold is lighter and your record is longer. At least you get to sleep at home tonight.";
        Paragraph(b, aftermath, new Rectangle(x + 72, y + 536, this.width - 144, 60), MutedInk);

        this.DrawButtons(b);
    }
}
