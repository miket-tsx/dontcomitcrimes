using DontComitCrimes.Framework;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Objects;

namespace DontComitCrimes.Menus;

/// <summary>Hide carried loot under the floorboard or take hidden items back out.</summary>
internal sealed class StashMenu : BaseModMenu
{
    private const int VisibleRows = 7;
    private const int RowHeight = 40;
    private readonly CrimeManager Manager;
    private int StashScroll;
    private int CarryScroll;

    public StashMenu(CrimeManager manager)
        : base(860, 580)
    {
        this.Manager = manager;
        this.AddButton(new Rectangle(this.xPositionOnScreen + 70, this.yPositionOnScreen + this.height - 92, 210, 56), "Hide All Carried", this.HideAll);
        this.AddButton(new Rectangle(this.xPositionOnScreen + 300, this.yPositionOnScreen + this.height - 92, 210, 56), "Take All Hidden", this.TakeAll);
        this.AddButton(new Rectangle(this.xPositionOnScreen + this.width - 250, this.yPositionOnScreen + this.height - 92, 180, 56), "Done", () => this.exitThisMenu());
    }

    private List<Item> CarriedStolen()
    {
        return Game1.player.Items.Where(item => item is not null && item.modData.ContainsKey(LootCatalog.StealFlag)).ToList();
    }

    private Rectangle StashColumn => new(this.xPositionOnScreen + 62, this.yPositionOnScreen + 158, 350, VisibleRows * RowHeight + 8);
    private Rectangle CarryColumn => new(this.xPositionOnScreen + 448, this.yPositionOnScreen + 158, 350, VisibleRows * RowHeight + 8);

    private void HideAll()
    {
        int hidden = 0;
        foreach (Item item in this.CarriedStolen())
        {
            if (this.Manager.StashFromCarried(item) > 0)
                hidden++;
        }

        Game1.playSound(hidden > 0 ? "stoneStep" : "cancel");
        if (hidden == 0)
            this.Manager.Notify("You have no stolen goods on you.");
    }

    private void TakeAll()
    {
        int taken = 0;
        foreach (StashedItem entry in this.Manager.State.Stash.ToList())
        {
            if (this.Manager.TakeFromStash(entry))
                taken++;
            else
                break;
        }

        Game1.playSound(taken > 0 ? "backpack" : "cancel");
        if (taken == 0 && this.Manager.State.Stash.Count > 0)
            this.Manager.Notify("Your backpack is full.");
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.ButtonAt(x, y) is not null)
        {
            base.receiveLeftClick(x, y, playSound);
            return;
        }

        if (this.StashColumn.Contains(x, y))
        {
            int row = (y - this.StashColumn.Y - 4) / RowHeight;
            int index = this.StashScroll + row;
            if (row >= 0 && index >= 0 && index < this.Manager.State.Stash.Count)
            {
                StashedItem entry = this.Manager.State.Stash[index];
                if (this.Manager.TakeFromStash(entry))
                {
                    Game1.playSound("pickUpItem");
                    this.StashScroll = Math.Clamp(this.StashScroll, 0, Math.Max(0, this.Manager.State.Stash.Count - VisibleRows));
                }
                else
                {
                    this.Manager.Notify("Your backpack is full.");
                }
            }
            return;
        }

        if (this.CarryColumn.Contains(x, y))
        {
            int row = (y - this.CarryColumn.Y - 4) / RowHeight;
            List<Item> carried = this.CarriedStolen();
            int index = this.CarryScroll + row;
            if (row >= 0 && index >= 0 && index < carried.Count)
            {
                if (this.Manager.StashFromCarried(carried[index]) > 0)
                {
                    Game1.playSound("stoneStep");
                    this.CarryScroll = Math.Clamp(this.CarryScroll, 0, Math.Max(0, this.CarriedStolen().Count - VisibleRows));
                }
            }
        }
    }

    public override void receiveScrollWheelAction(int direction)
    {
        base.receiveScrollWheelAction(direction);
        int delta = direction > 0 ? -1 : 1;
        int mouseX = Game1.getMouseX();
        int mouseY = Game1.getMouseY();
        if (mouseX < this.xPositionOnScreen + this.width / 2)
            this.StashScroll = Math.Clamp(this.StashScroll + delta, 0, Math.Max(0, this.Manager.State.Stash.Count - VisibleRows));
        else
            this.CarryScroll = Math.Clamp(this.CarryScroll + delta, 0, Math.Max(0, this.CarriedStolen().Count - VisibleRows));
    }

    public override void draw(SpriteBatch b)
    {
        this.Dim(b);
        int x = this.xPositionOnScreen;
        int y = this.yPositionOnScreen;
        this.Panel(b, x, y, this.width, this.height);
        Centered(b, "The Loose Floorboard", x + this.width / 2, y + 36, Game1.dialogueFont, Ink);
        Centered(b, "Only your farm can keep a secret.", x + this.width / 2, y + 80, Game1.smallFont, MutedInk);

        string search = this.Manager.State.InvestigationActive
            ? "Police are searching town. They come to the farm soon."
            : this.Manager.State.CourtPending
                ? $"Court date: in {Math.Max(0, this.Manager.State.CourtDay - Game1.Date.TotalDays)} day(s)."
                : "No active police search right now.";
        Centered(b, search, x + this.width / 2, y + 108, Game1.smallFont, this.Manager.State.InvestigationActive ? BadInk : MutedInk);

        Text(b, "Hidden on your farm", new Vector2(this.StashColumn.X, y + 134), Game1.smallFont, Ink);
        RightAligned(b, $"{this.Manager.State.Stash.Count} item(s)  -  {this.Manager.State.StashValue()}g", this.StashColumn.Right, y + 134, Game1.smallFont, MutedInk);
        Text(b, "Stolen goods on you", new Vector2(this.CarryColumn.X, y + 134), Game1.smallFont, Ink);
        List<Item> carried = this.CarriedStolen();
        RightAligned(b, $"{carried.Count} item(s)", this.CarryColumn.Right, y + 134, Game1.smallFont, MutedInk);

        Texture2D items = this.Manager.GetItemTexture();
        this.DrawList(b, this.StashColumn, this.Manager.State.Stash, this.StashScroll, items, true);
        this.DrawCarried(b, this.CarryColumn, carried, this.CarryScroll, items);

        Text(b, "Click a hidden item to take it. Click something in your pack to hide it. Scroll for more.", new Vector2(x + 62, y + this.height - 122), Game1.smallFont, MutedInk);
        this.DrawButtons(b);
        this.drawMouse(b);
    }

    private void DrawList(SpriteBatch b, Rectangle column, List<StashedItem> entries, int scroll, Texture2D items, bool isStash)
    {
        b.Draw(Game1.staminaRect, column, new Color(196, 166, 118) * 0.55f);
        for (int row = 0; row < VisibleRows; row++)
        {
            int index = scroll + row;
            Rectangle rowRect = new(column.X + 4, column.Y + 4 + row * RowHeight, column.Width - 8, RowHeight - 4);
            if (index >= entries.Count)
                continue;

            StashedItem entry = entries[index];
            bool hover = rowRect.Contains(Game1.getMouseX(), Game1.getMouseY());
            if (hover)
                b.Draw(Game1.staminaRect, rowRect, new Color(255, 244, 200) * 0.65f);
            LootDefinition? loot = LootCatalog.Find(entry.LootId);
            DrawItemIcon(b, items, loot?.SpriteIndex ?? 0, rowRect.X + 8, rowRect.Y + 4, 28);
            Text(b, entry.Name, new Vector2(rowRect.X + 44, rowRect.Y + 5), Game1.smallFont, Ink);
            RightAligned(b, $"{entry.Value}g", rowRect.Right - 8, rowRect.Y + 5, Game1.smallFont, MutedInk);
        }

        if (entries.Count == 0)
            Centered(b, isStash ? "Nothing hidden. For now." : "Nothing stolen on you.", column.Center.X, column.Y + 70, Game1.smallFont, MutedInk);

        this.DrawScrollHints(b, column, scroll, entries.Count);
    }

    private void DrawCarried(SpriteBatch b, Rectangle column, List<Item> carried, int scroll, Texture2D items)
    {
        b.Draw(Game1.staminaRect, column, new Color(196, 166, 118) * 0.55f);
        for (int row = 0; row < VisibleRows; row++)
        {
            int index = scroll + row;
            Rectangle rowRect = new(column.X + 4, column.Y + 4 + row * RowHeight, column.Width - 8, RowHeight - 4);
            if (index >= carried.Count)
                continue;

            Item item = carried[index];
            string lootId = item.modData.TryGetValue(LootCatalog.LootIdFlag, out string value) ? value : "";
            LootDefinition? loot = LootCatalog.Find(lootId);
            bool hover = rowRect.Contains(Game1.getMouseX(), Game1.getMouseY());
            if (hover)
                b.Draw(Game1.staminaRect, rowRect, new Color(255, 244, 200) * 0.65f);
            DrawItemIcon(b, items, loot?.SpriteIndex ?? 0, rowRect.X + 8, rowRect.Y + 4, 28);
            Text(b, loot?.Name ?? item.DisplayName, new Vector2(rowRect.X + 44, rowRect.Y + 5), Game1.smallFont, Ink);
            RightAligned(b, $"{loot?.Price ?? 0}g", rowRect.Right - 8, rowRect.Y + 5, Game1.smallFont, MutedInk);
        }

        if (carried.Count == 0)
            Centered(b, "Empty pockets. Suspiciously clean.", column.Center.X, column.Y + 70, Game1.smallFont, MutedInk);
        this.DrawScrollHints(b, column, scroll, carried.Count);
    }

    private void DrawScrollHints(SpriteBatch b, Rectangle column, int scroll, int count)
    {
        if (scroll > 0)
            Centered(b, "^ more ^", column.Center.X, column.Y - 18, Game1.tinyFont, MutedInk);
        if (scroll + VisibleRows < count)
            Centered(b, "v more v", column.Center.X, column.Bottom + 2, Game1.tinyFont, MutedInk);
    }
}
