using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;

namespace DontComitCrimes.Menus;

/// <summary>Three-round timing game: stop the bobbing hand inside the green zone to lift a wallet.</summary>
internal sealed class PickpocketMenu : BaseModMenu
{
    private const int Rounds = 3;
    private readonly string NpcName;
    private readonly string DisplayName;
    private readonly Action<bool, float> OnDone;

    private int Round;
    private float Cursor = 0.5f;
    private float Direction = 1f;
    private float ZoneCenter;
    private float ZoneHalfWidth;
    private float QualitySum;
    private readonly Random Rand;
    private bool Finished;

    private Rectangle BarBounds;
    private ButtonEntry? StopButton;

    public PickpocketMenu(string npcName, string displayName, Action<bool, float> onDone)
        : base(640, 360)
    {
        this.NpcName = npcName;
        this.DisplayName = displayName;
        this.OnDone = onDone;
        this.Rand = new Random(unchecked((int)(Game1.uniqueIDForThisGame + (ulong)Game1.Date.TotalDays * 53 + (ulong)npcName.GetHashCode())));
        this.SetupRound();

        this.StopButton = new ButtonEntry
        {
            Bounds = new Rectangle(this.xPositionOnScreen + (this.width - 240) / 2, this.yPositionOnScreen + this.height - 104, 240, 64),
            Label = "Lift It  [Space]",
            OnClick = this.TryLift
        };
        this.Buttons.Add(this.StopButton);
    }

    private void SetupRound()
    {
        this.Cursor = 0.08f;
        this.Direction = this.Round % 2 == 0 ? 1f : -1f;
        this.ZoneHalfWidth = 0.12f - this.Round * 0.022f;
        this.ZoneCenter = 0.25f + (float)this.Rand.NextDouble() * 0.5f;
        if (this.ZoneCenter < this.ZoneHalfWidth + 0.05f)
            this.ZoneCenter = this.ZoneHalfWidth + 0.05f;
    }

    private float Speed => 0.62f + this.Round * 0.20f;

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

    private void TryLift()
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

        float roundQuality = 1f - distance / this.ZoneHalfWidth;
        this.QualitySum += Math.Clamp(roundQuality, 0f, 1f);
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
            this.TryLift();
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
        Centered(b, "Lift a Wallet", x + this.width / 2, y + 36, Game1.dialogueFont, Ink);
        Centered(b, $"Mark: {this.DisplayName}", x + this.width / 2, y + 82, Game1.smallFont, MutedInk);
        Centered(b, $"Round {Math.Min(this.Round + 1, Rounds)} of {Rounds}  -  stop the hand in the green", x + this.width / 2, y + 108, Game1.smallFont, Ink);

        this.BarBounds = new Rectangle(x + 90, y + 156, this.width - 180, 42);
        b.Draw(Game1.staminaRect, this.BarBounds, new Color(46, 35, 28));
        Rectangle inner = new(this.BarBounds.X + 4, this.BarBounds.Y + 4, this.BarBounds.Width - 8, this.BarBounds.Height - 8);
        b.Draw(Game1.staminaRect, inner, new Color(214, 190, 146));
        int zoneX = inner.X + (int)((this.ZoneCenter - this.ZoneHalfWidth) * inner.Width);
        int zoneW = Math.Max(6, (int)(this.ZoneHalfWidth * 2f * inner.Width));
        Rectangle zone = new(zoneX, inner.Y, zoneW, inner.Height);
        b.Draw(Game1.staminaRect, zone, new Color(91, 160, 84));
        b.Draw(Game1.staminaRect, new Rectangle(zone.X, zone.Y, zone.Width, 2), new Color(150, 214, 120));
        int cursorX = inner.X + (int)(this.Cursor * inner.Width);
        int cursorHeight = this.BarBounds.Height + 18;
        b.Draw(Game1.staminaRect, new Rectangle(cursorX - 3, this.BarBounds.Y - 9, 6, cursorHeight), new Color(42, 26, 26));
        b.Draw(Game1.staminaRect, new Rectangle(cursorX - 1, this.BarBounds.Y - 7, 2, cursorHeight - 4), new Color(255, 240, 190));

        for (int i = 0; i < Rounds; i++)
        {
            Color dot = i < this.Round ? new Color(84, 150, 78) : new Color(130, 104, 78);
            b.Draw(Game1.staminaRect, new Rectangle(x + this.width / 2 - 38 + i * 28, y + 218, 18, 18), dot);
        }

        Text(b, "A steady hand takes three clean lifts. One slip and the mark turns around.", new Vector2(x + 60, y + 252), Game1.smallFont, MutedInk);
        bool anyHover = this.DrawButtons(b);
        if (!anyHover)
            this.DrawDefaultMouse(b);
    }

    private void DrawDefaultMouse(SpriteBatch b)
    {
        this.drawMouse(b);
    }
}
