using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace DontComitCrimes.Menus;

/// <summary>Shared SDV-style menu plumbing: centering, panels, buttons, hover, and portraits.</summary>
internal abstract class BaseModMenu : IClickableMenu
{
    protected static readonly Color Ink = new(74, 45, 24);
    protected static readonly Color MutedInk = new(122, 84, 52);
    protected static readonly Color GoodInk = new(47, 106, 58);
    protected static readonly Color BadInk = new(150, 45, 45);

    protected sealed class ButtonEntry
    {
        public Rectangle Bounds { get; init; }
        public string Label { get; init; } = "";
        public Action OnClick { get; init; } = () => { };
        public bool Enabled { get; set; } = true;
        public string? Tooltip { get; set; }
    }

    protected readonly List<ButtonEntry> Buttons = new();

    protected BaseModMenu(int width, int height, bool showCloseButton = false)
        : base((Game1.uiViewport.Width - width) / 2, (Game1.uiViewport.Height - height) / 2, width, height, showCloseButton)
    {
        this.Reposition();
    }

    protected virtual int PreferredWidth => 760;
    protected virtual int PreferredHeight => 520;

    protected void Reposition()
    {
        this.xPositionOnScreen = (Game1.uiViewport.Width - this.width) / 2;
        this.yPositionOnScreen = (Game1.uiViewport.Height - this.height) / 2;
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        base.gameWindowSizeChanged(oldBounds, newBounds);
        this.Reposition();
    }

    protected void Dim(SpriteBatch b)
    {
        b.Draw(Game1.staminaRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.55f);
    }

    protected void Panel(SpriteBatch b, int x, int y, int width, int height)
    {
        Game1.drawDialogueBox(x, y, width, height, false, true);
    }

    protected static void Text(SpriteBatch b, string text, Vector2 position, SpriteFont? font = null, Color? color = null)
    {
        b.DrawString(font ?? Game1.smallFont, text, position, color ?? Ink);
    }

    protected static void TextShadow(SpriteBatch b, string text, Vector2 position, SpriteFont? font = null, Color? color = null)
    {
        Utility.drawTextWithShadow(b, text, font ?? Game1.smallFont, position, color ?? Ink);
    }

    protected static void Centered(SpriteBatch b, string text, int centerX, int y, SpriteFont? font = null, Color? color = null)
    {
        SpriteFont f = font ?? Game1.smallFont;
        Vector2 size = f.MeasureString(text);
        b.DrawString(f, text, new Vector2(centerX - size.X / 2f, y), color ?? Ink);
    }

    protected static void RightAligned(SpriteBatch b, string text, int rightX, int y, SpriteFont? font = null, Color? color = null)
    {
        SpriteFont f = font ?? Game1.smallFont;
        Vector2 size = f.MeasureString(text);
        b.DrawString(f, text, new Vector2(rightX - size.X, y), color ?? Ink);
    }

    /// <summary>Draw wrapped text and return the Y coordinate after the last line.</summary>
    protected static int Paragraph(SpriteBatch b, string text, Rectangle bounds, Color? color = null, SpriteFont? font = null, int lineSpacing = 4)
    {
        SpriteFont f = font ?? Game1.smallFont;
        string[] paragraphs = text.Split('\n');
        int y = bounds.Y;
        foreach (string paragraph in paragraphs)
        {
            if (string.IsNullOrWhiteSpace(paragraph))
            {
                y += (int)f.MeasureString("A").Y + lineSpacing;
                continue;
            }

            string line = "";
            foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string candidate = line.Length == 0 ? word : line + " " + word;
                if (f.MeasureString(candidate).X > bounds.Width && line.Length > 0)
                {
                    b.DrawString(f, line, new Vector2(bounds.X, y), color ?? Ink);
                    y += (int)f.MeasureString("A").Y + lineSpacing;
                    line = word;
                }
                else
                {
                    line = candidate;
                }
            }

            if (line.Length > 0)
            {
                b.DrawString(f, line, new Vector2(bounds.X, y), color ?? Ink);
                y += (int)f.MeasureString("A").Y + lineSpacing;
            }
        }

        return y;
    }

    protected void AddButton(Rectangle bounds, string label, Action onClick, bool enabled = true, string? tooltip = null)
    {
        this.Buttons.Add(new ButtonEntry { Bounds = bounds, Label = label, OnClick = onClick, Enabled = enabled, Tooltip = tooltip });
    }

    protected ButtonEntry? ButtonAt(int x, int y)
    {
        return this.Buttons.LastOrDefault(button => button.Bounds.Contains(x, y));
    }

    protected bool DrawButtons(SpriteBatch b)
    {
        int mouseX = Game1.getMouseX();
        int mouseY = Game1.getMouseY();
        ButtonEntry? hovered = null;
        foreach (ButtonEntry button in this.Buttons)
        {
            bool over = button.Bounds.Contains(mouseX, mouseY);
            if (over)
                hovered = button;
            Color tint = !button.Enabled ? Color.Gray * 0.75f : over ? new Color(255, 238, 178) : Color.White;
            IClickableMenu.drawTextureBox(b, button.Bounds.X, button.Bounds.Y, button.Bounds.Width, button.Bounds.Height, tint);
            Color textColor = !button.Enabled ? new Color(96, 90, 84) : Ink;
            SpriteFont font = Game1.smallFont;
            float scale = 1f;
            Vector2 size = font.MeasureString(button.Label);
            if (size.X > button.Bounds.Width - 24)
            {
                scale = (button.Bounds.Width - 24) / size.X;
                size *= scale;
            }

            b.DrawString(font, button.Label, new Vector2(button.Bounds.Center.X - size.X / 2f, button.Bounds.Center.Y - size.Y / 2f - 1), textColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0.9f);
        }

        if (hovered is not null && hovered.Enabled && !string.IsNullOrWhiteSpace(hovered.Tooltip))
            IClickableMenu.drawHoverText(b, hovered.Tooltip, Game1.smallFont, overrideX: Math.Min(Game1.getMouseX() + 24, Game1.uiViewport.Width - 360), overrideY: Math.Max(Game1.getMouseY() - 40, 8));

        return hovered is not null;
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        ButtonEntry? button = this.ButtonAt(x, y);
        if (button is null || !button.Enabled)
            return;

        Game1.playSound("smallSelect");
        button.OnClick();
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Escape && this.shouldDrawCloseButton())
            this.exitThisMenu();
    }

    /// <summary>Draw one 32x32 portrait cell from the portrait sheet at an arbitrary size.</summary>
    protected static void DrawPortrait(SpriteBatch b, Texture2D sheet, int cell, int x, int y, int size = 64, Color? tint = null)
    {
        Rectangle source = new((cell % 4) * 32, (cell / 4) * 32, 32, 32);
        b.Draw(sheet, new Rectangle(x, y, size, size), source, tint ?? Color.White);
    }

    /// <summary>Draw a custom item icon from the 8x8 item sheet at an arbitrary size.</summary>
    protected static void DrawItemIcon(SpriteBatch b, Texture2D sheet, int spriteIndex, int x, int y, int size = 32)
    {
        Rectangle source = new((spriteIndex % 8) * 16, (spriteIndex / 8) * 16, 16, 16);
        b.Draw(sheet, new Rectangle(x, y, size, size), source, Color.White);
    }
}
