using System;
using System.Collections.Generic;
using TeamCherry.Localization;

namespace ForgemasterCrest;

/// <summary>
/// Three more memory lockets for merchants to sell, so unlocking the crest's slots doesn't use
/// up the ones meant for the game's own crests.
/// </summary>
internal static class Lockets
{
    private const string LocketName = "Crest Socket Unlocker";

    private sealed class Offer(string stockName, string id, string descriptionKey, int cost)
    {
        internal readonly string StockName = stockName;

        /// <summary>Remembers in save files that it was bought, so don't change it after release.</summary>
        internal readonly string Id = id;

        internal readonly string DescriptionKey = descriptionKey;
        internal readonly int Cost = cost;
        internal ShopItem? Item;
        internal ShopItem[]? VanillaStock;
        internal ShopItem[]? Stock;
    }

    private static readonly Offer[] Offers =
    [
        new("Forgedaughter Stock", "Locket Forge Daughter", "LOCKET_FORGE_DAUGHTER_DESC", 240),
        new("Architect Stock", "Locket Twelfth Architect", "LOCKET_TWELFTH_ARCHITECT_DESC", 500),
        new("City Merchant Stock", "Locket Jubilana", "LOCKET_JUBILANA_DESC", 550),
    ];

    /// <summary>The save file's own record of one-off things, filed under a room that doesn't exist.</summary>
    private const string SaveScene = "ForgemasterCrest";

    internal static bool IsLocket(ShopItem item) => Find(item) != null;

    internal static bool IsBought(ShopItem item) =>
        Find(item) is { } offer && SceneData.instance.PersistentBools.GetValueOrDefault(SaveScene, offer.Id);

    internal static void MarkBought(ShopItem item)
    {
        if (Find(item) is not { } offer)
            return;
        SceneData.instance.PersistentBools.SetValue(new PersistentItemData<bool>
        {
            SceneName = SaveScene,
            ID = offer.Id,
            Value = true,
        });
    }

    internal static ShopItem[] AddTo(string stockName, ShopItem[] stock)
    {
        Offer? offer = Array.Find(Offers, offer => offer.StockName == stockName);
        if (offer == null || stock == null)
            return stock!;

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
        item.cost = offer.Cost;
        item.savedItem = locket;
        return item;
    }

    private static Offer? Find(ShopItem item) => Array.Find(Offers, offer => ReferenceEquals(offer.Item, item));
}
