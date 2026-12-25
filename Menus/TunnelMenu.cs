using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;

namespace DontComitCrimes.Menus;

/// <summary>Two steady scrapes with the bent spoon. Miss the green and the guard hears the clatter.</summary>
internal sealed class TunnelMenu : BaseModMenu
{
    private const int Rounds = 2;
    private readonly int Progress;
    private readonly Action<bool, float> OnDone;

    private int Round;
    private float Cursor = 0.07f;
    private float Direction = 1f;
    private float ZoneCenter;
    private float ZoneHalfWidth;
    private float QualitySum;
    private readonly Random Rand;
    private bool Finished;
    private Rectangle BarBounds;

    public TunnelMenu(int progress, Action<bool, float> onDone)
        : base(640, 370)
    {
        this.Progress = Math.Clamp(progress, 0, 2);
        this.OnDone = onDone;
        this.Rand = new Random(unchecked((int)(Game1.uniqueIDForThisGame + (ulong)Game1.Date.TotalDays * 83 + (ulong)progress * 17)));
        this.SetupRound();
        this.Buttons.Add(new ButtonEntry
        {
            Bounds = new Rectangle(this.xPositionOnScreen + (this.width - 250) / 2, this.yPositionOnScreen + this.height - 104, 250, 62),
            Label = "Scrape  [Space]",
            OnClick = this.TryScrape
        });
    }

    private void SetupRound()
    {
        this.Cursor = 0.04f;
        this.Direction = this.Round % 2 == 0 ? 1f : -1f;
        this.ZoneHalfWidth = Math.Max(0.055f, 0.125f - this.Progress * 0.018f - this.Round * 0.022f);
        this.ZoneCenter = 0.25f + (float)this.Rand.NextDouble() * 0.5f;
    }

    private float Speed => 0.62f + this.Progress * 0.10f + this.Round * 0.16f;

    public override void update(GameTime time)
    {
        base.update(time);
        if (this.Finished)
            return;
        float dt = (float)time.ElapsedGameTime.TotalSeconds;
        this.Cursor += this.Direction * this.Speed * dt;
        if (this.Cursor >= 1f)
        {
            this.Cursor = 1f;
            this.Direction = -1f;
        }
        else if (this.Cursor <= 0f)
        {
            this.Cursor = 0f;
            this.Direction = 1f;
        }
    }

    private void TryScrape()
    {
        if (this.Finished)
            return;

        float distance = Math.Abs(this.Cursor - this.ZoneCenter);
        if (distance > this.ZoneHalfWidth)
        {
            this.Finished = true;
            this.exitThisMenu(false);
            this.OnDone(false, 0f);
            return;
        }

        this.QualitySum += Math.Clamp(1f - distance / this.ZoneHalfWidth, 0f, 1f);
        this.Round++;
        if (this.Round >= Rounds)
        {
            this.Finished = true;
            float quality = this.QualitySum / Rounds;
            this.exitThisMenu(false);
            this.OnDone(true, quality);
            return;
        }

        Game1.playSound("stoneScrape");
        this.SetupRound();
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key is Keys.Space or Keys.Enter)
        {
            this.TryScrape();
            return;
        }

        if (key == Keys.Escape)
        {
            this.Finished = true;
            this.exitThisMenu();
        }
    }

    public override void draw(SpriteBatch b)
    {
        this.Dim(b);
        int x = this.xPositionOnScreen;
        int y = this.yPositionOnScreen;
        this.Panel(b, x, y, this.width, this.height);
        Centered(b, "Dig with a Spoon", x + this.width / 2, y + 34, Game1.dialogueFont, Ink);
        Centered(b, $"Tunnel progress: {this.Progress}/3  -  scrape {Math.Min(this.Round + 1, Rounds)} of {Rounds}", x + this.width / 2, y + 80, Game1.smallFont, MutedInk);
        Centered(b, "Keep the spoon in the green. A loud clang brings the guard.", x + this.width / 2, y + 106, Game1.smallFont, Ink);

        this.BarBounds = new Rectangle(x + 90, y + 154, this.width - 180, 42);
        b.Draw(Game1.staminaRect, this.BarBounds, new Color(46, 35, 28));
        Rectangle inner = new(this.BarBounds.X + 4, this.BarBounds.Y + 4, this.BarBounds.Width - 8, this.BarBounds.Height - 8);
        b.Draw(Game1.staminaRect, inner, new Color(196, 174, 134));
        int zoneX = inner.X + (int)((this.ZoneCenter - this.ZoneHalfWidth) * inner.Width);
        int zoneW = Math.Max(6, (int)(this.ZoneHalfWidth * 2f * inner.Width));
        Rectangle zone = new(zoneX, inner.Y, zoneW, inner.Height);
        b.Draw(Game1.staminaRect, zone, new Color(91, 160, 84));
        b.Draw(Game1.staminaRect, new Rectangle(zone.X, zone.Y, zone.Width, 2), new Color(150, 214, 120));
        int cursorX = inner.X + (int)(this.Cursor * inner.Width);
        b.Draw(Game1.staminaRect, new Rectangle(cursorX - 3, this.BarBounds.Y - 9, 6, this.BarBounds.Height + 18), new Color(42, 26, 26));
        b.Draw(Game1.staminaRect, new Rectangle(cursorX - 1, this.BarBounds.Y - 7, 2, this.BarBounds.Height + 14), new Color(255, 240, 190));

        for (int i = 0; i < 3; i++)
        {
            Color pip = i < this.Progress ? new Color(84, 150, 78) : i == this.Progress ? new Color(204, 160, 72) : new Color(130, 104, 78);
            b.Draw(Game1.staminaRect, new Rectangle(x + this.width / 2 - 40 + i * 30, y + 218, 20, 20), pip);
        }

        Text(b, "Each scrape takes about an hour. The guard changes shifts and does not look closely.", new Vector2(x + 48, y + 252), Game1.smallFont, MutedInk);
        this.DrawButtons(b);
        this.drawMouse(b);
    }
}
