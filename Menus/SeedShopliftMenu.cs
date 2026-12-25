using DontComitCrimes.Framework;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;

namespace DontComitCrimes.Menus;

/// <summary>Timing game for sliding seed packets off Pierre's shelf without rattling the rack.</summary>
internal sealed class SeedShopliftMenu : BaseModMenu
{
    private const int Rounds = 2;
    private readonly LootDefinition Loot;
    private readonly Action<bool, float> OnDone;

    private int Round;
    private float Cursor = 0.1f;
    private float Direction = 1f;
    private float ZoneCenter;
    private float ZoneHalfWidth;
    private float QualitySum;
    private readonly Random Rand;
    private bool Finished;

    public SeedShopliftMenu(LootDefinition loot, Action<bool, float> onDone)
        : base(640, 340)
    {
        this.Loot = loot;
        this.OnDone = onDone;
        this.Rand = new Random(unchecked((int)(Game1.uniqueIDForThisGame + (ulong)Game1.Date.TotalDays * 67 + 4127)));
        this.SetupRound();
        this.Buttons.Add(new ButtonEntry
        {
            Bounds = new Rectangle(this.xPositionOnScreen + (this.width - 260) / 2, this.yPositionOnScreen + this.height - 108, 260, 64),
            Label = "Slide It  [Space]",
            OnClick = this.TrySlide
        });
    }

    private void SetupRound()
    {
        this.Cursor = 0.05f;
        this.Direction = this.Round % 2 == 0 ? 1f : -1f;
        this.ZoneHalfWidth = 0.13f - this.Round * 0.025f;
        this.ZoneCenter = 0.28f + (float)this.Rand.NextDouble() * 0.44f;
    }

    private float Speed => 0.70f + this.Round * 0.25f;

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

    private void TrySlide()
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

        Game1.playSound("dwop");
        this.SetupRound();
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key is Keys.Space or Keys.Enter)
        {
            this.TrySlide();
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
        Centered(b, "Shoplift Seeds", x + this.width / 2, y + 36, Game1.dialogueFont, Ink);
        Centered(b, $"{this.Loot.Name}  -  {this.Loot.Price}g", x + this.width / 2, y + 82, Game1.smallFont, MutedInk);
        Centered(b, $"Slide {Math.Min(this.Round + 1, Rounds)} of {Rounds}: keep the packet inside the green", x + this.width / 2, y + 108, Game1.smallFont, Ink);

        Rectangle bar = new(x + 90, y + 152, this.width - 180, 42);
        b.Draw(Game1.staminaRect, bar, new Color(46, 35, 28));
        Rectangle inner = new(bar.X + 4, bar.Y + 4, bar.Width - 8, bar.Height - 8);
        b.Draw(Game1.staminaRect, inner, new Color(214, 190, 146));
        int zoneX = inner.X + (int)((this.ZoneCenter - this.ZoneHalfWidth) * inner.Width);
        int zoneW = Math.Max(6, (int)(this.ZoneHalfWidth * 2f * inner.Width));
        Rectangle zone = new(zoneX, inner.Y, zoneW, inner.Height);
        b.Draw(Game1.staminaRect, zone, new Color(91, 160, 84));
        b.Draw(Game1.staminaRect, new Rectangle(zone.X, zone.Y, zone.Width, 2), new Color(150, 214, 120));
        int cursorX = inner.X + (int)(this.Cursor * inner.Width);
        b.Draw(Game1.staminaRect, new Rectangle(cursorX - 3, bar.Y - 9, 6, bar.Height + 18), new Color(42, 26, 26));
        b.Draw(Game1.staminaRect, new Rectangle(cursorX - 1, bar.Y - 7, 2, bar.Height + 14), new Color(255, 240, 190));

        for (int i = 0; i < Rounds; i++)
            b.Draw(Game1.staminaRect, new Rectangle(x + this.width / 2 - 24 + i * 28, y + 212, 18, 18), i < this.Round ? new Color(84, 150, 78) : new Color(130, 104, 78));

        Text(b, "Rattle the rack and Pierre looks up. Keep your hands light.", new Vector2(x + 60, y + 242), Game1.smallFont, MutedInk);
        this.DrawButtons(b);
        this.drawMouse(b);
    }
}
