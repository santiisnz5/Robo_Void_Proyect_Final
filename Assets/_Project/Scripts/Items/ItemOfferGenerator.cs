using UnityEngine;
namespace RobotSurvivor.Prototype
{
    public static class ItemOfferGenerator
    {
        // Item weights sum to the configured rarity weight. Later draws are conditional
        // on the remaining items, so there is no rejection loop or duplicate card.
        public static void Fill(GameCatalog catalog, int[] result, UserPreferences unlocks = null)
        {
            System.Span<float> weights = stackalloc float[catalog.items.Length];
            System.Span<int> available = stackalloc int[4];
            available.Clear();
            for (int i = 0; i < catalog.items.Length; i++)
            {
                var item = catalog.items[i];
                bool unlocked = unlocks == null || unlocks.IsUnlocked(UnlockCategory.Item, (int)item.effect);
                weights[i] = unlocked ? 1 : 0;
                if (unlocked) available[(int)item.rarity]++;
            }
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0) continue;
                int rarity = (int)catalog.items[i].rarity;
                weights[i] = Mathf.Max(0, catalog.rarityWeights[rarity]) / available[rarity];
            }

            for (int slot = 0; slot < result.Length; slot++)
            {
                float total = 0;
                for (int item = 0; item < weights.Length; item++) total += weights[item];
                if (total <= 0) { result[slot] = -1; continue; }
                float draw = Random.value * total; int last = -1;
                for (int item = 0; item < weights.Length; item++)
                {
                    float weight = weights[item]; if (weight <= 0) continue;
                    last = item; draw -= weight;
                    if (draw <= 0) break;
                }
                result[slot] = last;
                weights[last] = 0;
            }
        }
    }
}
