using DontComitCrimes.Framework;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Objects;

namespace DontComitCrimes.Menus;

/// <summary>Trade hidden or carried stolen goods for money that arrives while the player sleeps.</summary>
internal sealed class DealerMenu : BaseModMenu
{
    private readonly CrimeManager Manager;
    private readonly Texture2D Portraits;
    private readonly Texture2D Items;
    private readonly ButtonEntry StashButton;
    private readonly ButtonEntry CarryButton;
    private string ResultText = "";
    private bool Sold;

    public DealerMenu(CrimeManager manager)
        : base(860, 610)
    {
        this.Manager = manager;
        this.Portraits = manager.GetPortraitTexture();
        this.Items = manager.GetItemTexture();

        this.StashButton = new ButtonEntry
        {
            Bounds = new Rectangle(this.xPositionOnScreen + 70, this.yPositionOnScreen + this.height - 100, 250, 60),
            Label = "Sell Hidden Stash",
            OnClick = this.SellStash
        };
        this.CarryButton = new ButtonEntry
        {
            Bounds = new Rectangle(this.xPositionOnScreen + 336, this.yPositionOnScreen + this.height - 100, 250, 60),
            Label = "Sell What You Carry",
            OnClick = this.SellCarried
        };
        this.Buttons.Add(this.StashButton);
        this.Buttons.Add(this.CarryButton);
        this.Buttons.Add(new ButtonEntry
        {
            Bounds = new Rectangle(this.xPositionOnScreen + this.width - 230, this.yPositionOnScreen + this.height - 100, 160, 60),
            Label = "Leave",
            OnClick = () => this.exitThisMenu()
        });
        this.RefreshButtons();
    }

    private int CarriedValue()
    {
        return Game1.player.Items.Where(item => item is not null && item.modData.ContainsKey(LootCatalog.StealFlag))
            .Sum(item => item.modData.TryGetValue(LootCatalog.LootIdFlag, out string id) ? LootCatalog.Find(id)?.Price ?? 0 : 0);
    }

    private int CarriedCount()
    {
        return Game1.player.Items.Count(item => item is not null && item.modData.ContainsKey(LootCatalog.StealFlag));
    }

    private int Offer(int value)
    {
        return Math.Max(1, (int)Math.Round(value * this.Manager.DealerRate()));
    }

    private void RefreshButtons()
    {
        if (this.Sold)
        {
            this.StashButton.Enabled = false;
            this.CarryButton.Enabled = false;
            return;
        }

        this.StashButton.Enabled = this.Manager.State.Stash.Count > 0;
        this.CarryButton.Enabled = this.Manager.State.StashValue() >= 0 && this.CarriedCount() > 0;
        this.StashButton.Tooltip = this.StashButton.Enabled ? "Sell everything hidden under your floorboard." : "Your stash is empty.";
        this.CarryButton.Tooltip = this.CarryButton.Enabled ? "Sell the stolen goods in your backpack right now." : "You are not carrying anything stolen.";
    }

    private void SellStash()
    {
        int offer = this.Manager.SellGoods(true);
        if (offer <= 0)
            return;
        this.Sold = true;
        this.ResultText = $"Deal. {offer}g will be under your door before dawn. Now get out of my bush.";
        this.RefreshButtons();
        Game1.playSound("coin");
    }

    private void SellCarried()
    {
        int offer = this.Manager.SellGoods(false);
        if (offer <= 0)
            return;
        this.Sold = true;
        this.ResultText = $"Deal. {offer}g will be under your door before dawn. Now get out of my bush.";
        this.RefreshButtons();
        Game1.playSound("coin");
    }

    public override void draw(SpriteBatch b)
    {
        this.Dim(b);
        int x = this.xPositionOnScreen;
        int y = this.yPositionOnScreen;
        this.Panel(b, x, y, this.width, this.height);
        DrawPortrait(b, this.Portraits, 6, x + 58, y + 34, 76);
        Text(b, "THE DEALER", new Vector2(x + 150, y + 42), Game1.dialogueFont, Ink);
        Text(b, $"\"I pay {(int)Math.Round(this.Manager.DealerRate() * 100)}% of what it's worth. No questions. No receipts.\"", new Vector2(x + 152, y + 84), Game1.smallFont, MutedInk);

        int leftX = x + 64;
        int rightX = x + 450;
        int listY = y + 136;
        int rowH = 34;

        Text(b, "Hidden on the farm", new Vector2(leftX, listY - 28), Game1.smallFont, Ink);
        RightAligned(b, $"{this.Manager.State.StashValue()}g -> {this.Offer(this.Manager.State.StashValue())}g", leftX + 350, listY - 28, Game1.smallFont, MutedInk);
        b.Draw(Game1.staminaRect, new Rectangle(leftX, listY, 350, 250), new Color(196, 166, 118) * 0.45f);
        if (this.Manager.State.Stash.Count == 0)
            Centered(b, "Empty. You wasted a trip.", leftX + 175, listY + 100, Game1.smallFont, MutedInk);
        for (int i = 0; i < Math.Min(7, this.Manager.State.Stash.Count); i++)
        {
            StashedItem item = this.Manager.State.Stash[i];
            LootDefinition? loot = LootCatalog.Find(item.LootId);
            int rowY = listY + 8 + i * rowH;
            DrawItemIcon(b, this.Items, loot?.SpriteIndex ?? 0, leftX + 8, rowY, 26);
            Text(b, item.Name, new Vector2(leftX + 42, rowY + 3), Game1.smallFont, Ink);
            RightAligned(b, $"{item.Value}g", leftX + 342, rowY + 3, Game1.smallFont, MutedInk);
        }

        Text(b, "Stolen goods on you", new Vector2(rightX, listY - 28), Game1.smallFont, Ink);
        RightAligned(b, $"{this.CarriedValue()}g -> {this.Offer(this.CarriedValue())}g", rightX + 350, listY - 28, Game1.smallFont, MutedInk);
        b.Draw(Game1.staminaRect, new Rectangle(rightX, listY, 350, 250), new Color(196, 166, 118) * 0.45f);
        List<Item> carried = Game1.player.Items.Where(item => item is not null && item.modData.ContainsKey(LootCatalog.StealFlag)).ToList();
        if (carried.Count == 0)
            Centered(b, "Nothing on you.", rightX + 175, listY + 100, Game1.smallFont, MutedInk);
        for (int i = 0; i < Math.Min(7, carried.Count); i++)
        {
            Item item = carried[i];
            string lootId = item.modData.TryGetValue(LootCatalog.LootIdFlag, out string value) ? value : "";
            LootDefinition? loot = LootCatalog.Find(lootId);
            int rowY = listY + 8 + i * rowH;
            DrawItemIcon(b, this.Items, loot?.SpriteIndex ?? 0, rightX + 8, rowY, 26);
            Text(b, loot?.Name ?? item.DisplayName, new Vector2(rightX + 42, rowY + 3), Game1.smallFont, Ink);
            RightAligned(b, $"{loot?.Price ?? 0}g", rightX + 342, rowY + 3, Game1.smallFont, MutedInk);
        }

        string footer = this.Sold
            ? this.ResultText
            : "Money is delivered while you sleep. The dealer takes the goods tonight.";
        Paragraph(b, footer, new Rectangle(x + 64, y + 410, this.width - 128, 70), this.Sold ? GoodInk : MutedInk);
        this.DrawButtons(b);
        this.drawMouse(b);
    }
}
