using DontComitCrimes.Framework;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Locations;
using StardewValley.GameData.Objects;
using xTile;

namespace DontComitCrimes;

/// <summary>Loads the mod's textures, maps, custom items, and custom locations into the game content pipeline.</summary>
internal sealed class AssetManager
{
    private readonly IModHelper Helper;
    private readonly IMonitor Monitor;

    public AssetManager(IModHelper helper, IMonitor monitor)
    {
        this.Helper = helper;
        this.Monitor = monitor;
    }

    public void Register()
    {
        this.Helper.Events.Content.AssetRequested += this.OnAssetRequested;
    }

    /// <summary>Reload the generated object data after a translation or content reload.</summary>
    public void InvalidateItems()
    {
        this.Helper.GameContent.InvalidateCache("Data/Objects");
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.Name.IsEquivalentTo("Data/Objects"))
        {
            e.Edit(asset =>
            {
                IDictionary<string, ObjectData> data = asset.AsDictionary<string, ObjectData>().Data;
                foreach (LootDefinition loot in LootCatalog.AllLoot)
                {
                    string id = LootCatalog.ItemIdPrefix + loot.Id;
                    bool keepsake = loot.Kind == LootKind.Keepsake;
                    data[id] = new ObjectData
                    {
                        Name = id,
                        DisplayName = loot.Name,
                        Description = loot.Description,
                        Type = keepsake ? "Junk" : "Junk",
                        Category = keepsake ? -20 : -20,
                        Price = loot.Price,
                        Texture = LootCatalog.TextureAsset,
                        SpriteIndex = loot.SpriteIndex,
                        CanBeGivenAsGift = false,
                        CanBeTrashed = !keepsake,
                        ExcludeFromShippingCollection = true,
                        ExcludeFromRandomSale = true,
                        ContextTags = new List<string> { "dc_stolen_goods", keepsake ? "dc_keepsake" : "dc_loot" }
                    };
                }
            }, AssetEditPriority.Late);
            return;
        }

        if (e.Name.IsEquivalentTo("Data/Locations"))
        {
            e.Edit(asset =>
            {
                IDictionary<string, LocationData> data = asset.AsDictionary<string, LocationData>().Data;
                data[LootCatalog.JailLocation] = new LocationData
                {
                    DisplayName = "Town Jail",
                    DefaultArrivalTile = new Point(LootCatalog.JailArrivalX, LootCatalog.JailArrivalY),
                    CreateOnLoad = new CreateLocationData
                    {
                        MapPath = LootCatalog.JailMapAsset,
                        AlwaysActive = false
                    }
                };
                data[LootCatalog.BushLocation] = new LocationData
                {
                    DisplayName = "Hollow Bush",
                    DefaultArrivalTile = new Point(6, 6),
                    CreateOnLoad = new CreateLocationData
                    {
                        MapPath = LootCatalog.BushMapAsset,
                        AlwaysActive = false
                    }
                };
            }, AssetEditPriority.Late);
            return;
        }

        if (e.Name.IsEquivalentTo(LootCatalog.TextureAsset))
        {
            e.LoadFromModFile<Texture2D>("assets/items.png", AssetLoadPriority.Exclusive);
            return;
        }

        if (e.Name.IsEquivalentTo(LootCatalog.PortraitAsset))
        {
            e.LoadFromModFile<Texture2D>("assets/portraits.png", AssetLoadPriority.Exclusive);
            return;
        }

        if (e.Name.IsEquivalentTo(LootCatalog.DealerCharacterAsset))
        {
            e.LoadFromModFile<Texture2D>("assets/dealer.png", AssetLoadPriority.Exclusive);
            return;
        }

        if (e.Name.IsEquivalentTo(LootCatalog.JailMapAsset))
        {
            e.LoadFromModFile<Map>("assets/maps/dontcomitcrimes_Jail.tmx", AssetLoadPriority.Exclusive);
            return;
        }

        if (e.Name.IsEquivalentTo(LootCatalog.BushMapAsset))
        {
            e.LoadFromModFile<Map>("assets/maps/dontcomitcrimes_BushHideout.tmx", AssetLoadPriority.Exclusive);
            return;
        }
    }
}
