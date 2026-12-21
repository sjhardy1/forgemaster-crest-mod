using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using TeamCherry.Localization;

namespace ForgemasterCrest;

/// <summary>
/// Three more memory lockets for merchants to sell, so unlocking the crest's slots doesn't use
/// up the ones meant for the game's own crests.
/// </summary>
internal static class Lockets
{
    internal const string LocketName = "Crest Socket Unlocker";

    /// <summary>The Twelfth Architect's, which is also left beside him once he's gone: see <see cref="ArchitectLocket"/>.</summary>
    internal const string ArchitectId = "Locket Twelfth Architect";

    private sealed class Offer(string stockName, string id, string descriptionKey, ConfigEntry<int> price)
    {
        internal readonly string StockName = stockName;

        /// <summary>Remembers in save files that it was bought, so don't change it after release.</summary>
        internal readonly string Id = id;

        internal readonly string DescriptionKey = descriptionKey;
        internal readonly ConfigEntry<int> Price = price;
        internal ShopItem? Item;
        internal ShopItem[]? VanillaStock;
        internal ShopItem[]? Stock;
    }

    private static readonly Offer[] Offers =
    [
        new("Forgedaughter Stock", "Locket Forge Daughter", "LOCKET_FORGE_DAUGHTER_DESC", Settings.ForgeDaughterPrice),
        new("Architect Stock", ArchitectId, "LOCKET_TWELFTH_ARCHITECT_DESC", Settings.TwelfthArchitectPrice),
        new("City Merchant Stock", "Locket Jubilana", "LOCKET_JUBILANA_DESC", Settings.JubilanaPrice),
    ];

    /// <summary>The save file's own record of one-off things, filed under a room that doesn't exist.</summary>
    private const string SaveScene = "ForgemasterCrest";

    internal static bool IsLocket(ShopItem item) => Find(item) != null;

    internal static bool IsBought(ShopItem item) => Find(item) is { } offer && IsBought(offer.Id);

    /// <summary>Whether the locket with this id has been bought, or picked up instead.</summary>
    internal static bool IsBought(string id) => SceneData.instance.PersistentBools.GetValueOrDefault(SaveScene, id);

    internal static void MarkBought(ShopItem item)
    {
        if (Find(item) is { } offer)
            MarkBought(offer.Id);
    }

    internal static void MarkBought(string id) =>
        SceneData.instance.PersistentBools.SetValue(new PersistentItemData<bool>
        {
            SceneName = SaveScene,
            ID = id,
            Value = true,
        });

    internal static ShopItem[] AddTo(string stockName, ShopItem[] stock)
    {
        Offer? offer = Array.Find(Offers, offer => offer.StockName == stockName);
        if (offer == null || stock == null)
            return stock!;

        if (offer.Item)
            offer.Item!.cost = offer.Price.Value;

        // The shop compares arrays to tell if its stock changed, so always give it the same one.
        if (offer.Stock != null && offer.VanillaStock == stock && offer.Item)
            return offer.Stock;

        CollectableItem? locket = CollectableItemManager.GetItemByName(LocketName);
        if (!locket)
        {
            ForgemasterCrestPlugin.Log.LogWarning($"Couldn't find {LocketName}, so {stockName} won't have one.");
            return stock;
        }

        if (!offer.Item)
            offer.Item = CreateItem(offer, locket!);

        // The last item is always the shard pouch or rosary string that never sells out.
        List<ShopItem> extended = [.. stock];
        extended.Insert(Math.Max(0, extended.Count - 1), offer.Item!);
        offer.VanillaStock = stock;
        offer.Stock = [.. extended];
        return offer.Stock;
    }

    private static ShopItem CreateItem(Offer offer, CollectableItem locket)
    {
        ShopItem item = ShopItem.CreateTemp(offer.Id);
        item.name = offer.Id;
        item.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
        item.displayName = new LocalisedString("UI", "INV_NAME_CREST_SOCKET");
        item.description = new LocalisedString($"Mods.{ForgemasterCrestPlugin.Id}", offer.DescriptionKey);
        item.currencyType = CurrencyType.Money;
        item.cost = offer.Price.Value;
        item.savedItem = locket;
        return item;
    }

    private static Offer? Find(ShopItem item) => Array.Find(Offers, offer => ReferenceEquals(offer.Item, item));
}
