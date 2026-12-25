using DontComitCrimes.Framework;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace DontComitCrimes.Menus;

/// <summary>A portrait panel with wrapped text and up to three choices. Used for the raccoon friend and other short talks.</summary>
internal sealed class MessageMenu : BaseModMenu
{
    private readonly string Title;
    private readonly string Body;
    private readonly string[] ChoiceLabels;
    private readonly Action<int>? OnChoice;
    private readonly int PortraitCell;

    public MessageMenu(string title, string body, string[]? buttons = null, Action<int>? onChoice = null, int portraitCell = -1)
        : base(720, 480)
    {
        this.Title = title;
        this.Body = body;
        this.ChoiceLabels = buttons is { Length: > 0 } ? buttons : new[] { "Close" };
        this.OnChoice = onChoice;
        this.PortraitCell = portraitCell;

        int count = this.ChoiceLabels.Length;
        int buttonWidth = Math.Min(220, (this.width - 100 - (count - 1) * 16) / count);
        int totalWidth = count * buttonWidth + (count - 1) * 16;
        int startX = this.xPositionOnScreen + (this.width - totalWidth) / 2;
        int buttonY = this.yPositionOnScreen + this.height - 98;
        for (int i = 0; i < count; i++)
        {
            int choice = i;
            this.AddButton(new Rectangle(startX + i * (buttonWidth + 16), buttonY, buttonWidth, 56), this.ChoiceLabels[i], () => this.Choose(choice));
        }
    }

    private void Choose(int index)
    {
        this.exitThisMenu(false);
        this.OnChoice?.Invoke(index);
    }

    public override void draw(SpriteBatch b)
    {
        this.Dim(b);
        int x = this.xPositionOnScreen;
        int y = this.yPositionOnScreen;
        this.Panel(b, x, y, this.width, this.height);

        int titleY = y + 38;
        if (this.PortraitCell >= 0)
        {
            Texture2D sheet = Game1.content.Load<Texture2D>(LootCatalog.PortraitAsset);
            DrawPortrait(b, sheet, this.PortraitCell, x + 64, y + 36, 80);
            Centered(b, this.Title, x + this.width / 2 + 30, y + 48, Game1.dialogueFont, Ink);
            titleY = y + 124;
        }
        else
        {
            Centered(b, this.Title, x + this.width / 2, y + 42, Game1.dialogueFont, Ink);
            titleY = y + 94;
        }

        int bodyX = x + 72;
        if (this.PortraitCell >= 0)
        {
            Paragraph(b, this.Body, new Rectangle(bodyX, y + 134, this.width - 144, 220), Ink);
        }
        else
        {
            Paragraph(b, this.Body, new Rectangle(bodyX, titleY, this.width - 144, 240), Ink);
        }

        this.DrawButtons(b);
        this.drawMouse(b);
    }
}
