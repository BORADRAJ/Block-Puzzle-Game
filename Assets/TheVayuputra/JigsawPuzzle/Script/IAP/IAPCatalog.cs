using UnityEngine.Purchasing;

namespace JigsawPuzzleGame.IAP
{
    /// <summary>What one purchase delivers. Granted once per Google Play transaction, after verification.</summary>
    public readonly struct IAPReward
    {
        public readonly int Coins;
        public readonly int Hints;
        public readonly bool RemoveAds;

        public IAPReward(int coins, int hints, bool removeAds)
        {
            Coins = coins;
            Hints = hints;
            RemoveAds = removeAds;
        }
    }

    public sealed class IAPProduct
    {
        public readonly string Id;
        public readonly ProductType Type;
        public readonly IAPReward Reward;

        public IAPProduct(string id, ProductType type, IAPReward reward)
        {
            Id = id;
            Type = type;
            Reward = reward;
        }
    }

    /// <summary>
    /// The one product list. Every Id must exist with exactly the same Id (and type) as an active one-time product in
    /// Google Play Console; prices always come from Google Play, never from here. See Docs/GooglePlayBilling.md.
    /// </summary>
    public static class IAPCatalog
    {
        // The seven Google Play products, with their exact Play Console ids.
        public const string Coins500 = "com.playcity.picture.puzzle.solitaire.jigsaw_coins_500";
        public const string Coins1200 = "com.playcity.picture.puzzle.solitaire.jigsaw_coins_1200";
        public const string Coins2500 = "com.playcity.picture.puzzle.solitaire.jigsaw_coins_2500";
        public const string Coins6000 = "com.playcity.picture.puzzle.solitaire.jigsaw_coins_6000";
        public const string Coins15000 = "com.playcity.picture.puzzle.solitaire.jigsaw_coins_15000";
        public const string Coins30000 = "com.playcity.picture.puzzle.solitaire.jigsaw_coins_30000";
        public const string RemoveAds = "com.playcity.picture.puzzle.solitaire.jigsaw_remove_ads";

        /// <summary>Remove Ads' id before the Play Console ids were set; a copy marked owned under it stays ad-free.</summary>
        public const string LegacyRemoveAds = "remove_ads";

        // Further shop product, not in the supplied Play Console list. It stays registered; until a product with
        // this id is active in Play Console, Google Play does not return it and its button shows "—".
        public const string StarterBundle = "starter_bundle";
        // The Hint Pack / Hint Bundle rows are free rewarded videos (RewardedHintButton), not products.

        // Coin packs also give the 2 Hints shown in their two bonus slots in the Shop.
        private const int CoinPackHints = 2;

        public static readonly IAPProduct[] All =
        {
            new IAPProduct(Coins500, ProductType.Consumable, new IAPReward(500, CoinPackHints, false)),
            new IAPProduct(Coins1200, ProductType.Consumable, new IAPReward(1200, CoinPackHints, false)),
            new IAPProduct(Coins2500, ProductType.Consumable, new IAPReward(2500, CoinPackHints, false)),
            new IAPProduct(Coins6000, ProductType.Consumable, new IAPReward(6000, CoinPackHints, false)),
            new IAPProduct(Coins15000, ProductType.Consumable, new IAPReward(15000, CoinPackHints, false)),
            new IAPProduct(Coins30000, ProductType.Consumable, new IAPReward(30000, CoinPackHints, false)),
            new IAPProduct(RemoveAds, ProductType.NonConsumable, new IAPReward(0, 0, true)),
            new IAPProduct(StarterBundle, ProductType.NonConsumable, new IAPReward(6000, 10, true)),
        };

        public static IAPProduct Find(string id)
        {
            foreach (IAPProduct p in All)
                if (p.Id == id)
                    return p;
            return null;
        }
    }
}
