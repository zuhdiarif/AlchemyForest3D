using System.Collections.Generic;
using UnityEngine;

namespace AlchemyForest.Data
{
    [CreateAssetMenu(menuName = "AlchemyForest/Data/Alchemy Database", fileName = "AlchemyDatabase")]
    public sealed class AlchemyDatabaseSO : ScriptableObject
    {
        public List<IngredientDefinitionSO> Ingredients = new List<IngredientDefinitionSO>();
        public List<CompoundEffectRuleSO> ExtraCompoundRules = new List<CompoundEffectRuleSO>();
        public List<MerchantContractSO> StarterContracts = new List<MerchantContractSO>();
        public List<ShopItemSO> ShopItems = new List<ShopItemSO>();
    }
}
