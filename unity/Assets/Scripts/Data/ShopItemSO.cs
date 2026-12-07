using UnityEngine;

namespace AlchemyForest.Data
{
    public enum ShopItemCategory
    {
        Tool = 0,
        Vial = 1,
        Solvent = 2,
        StationUpgrade = 3,
        Catalyst = 4
    }

    [CreateAssetMenu(menuName = "AlchemyForest/Data/Shop Item", fileName = "ShopItem_New")]
    public sealed class ShopItemSO : ScriptableObject
    {
        public string ItemId;
        public string DisplayName;
        public ShopItemCategory Category;
        public int PriceGold = 50;
        public int Tier = 1;
        [TextArea] public string Description;
    }
}
