using AlchemyForest.Core;
using UnityEngine;

namespace AlchemyForest.Data
{
    [CreateAssetMenu(menuName = "AlchemyForest/Data/Merchant Contract", fileName = "Contract_New")]
    public sealed class MerchantContractSO : ScriptableObject
    {
        public string ContractId;
        public string Title;
        [TextArea] public string RequestDescription;
        public EssenceType RequiredEssence = EssenceType.Terra;
        public float MinEssenceAmount = 20.0f;
        public bool EnforceDeliveryForm;
        public DeliveryForm RequiredForm = DeliveryForm.Drink;
        public float MinCoherence = 40.0f;
        public EssenceType ForbiddenEssence = EssenceType.Ignis;
        public float ForbiddenMaxAmount = 9999.0f;
        public int RewardBonusGold = 45;

        public MerchantContractCriteria ToCriteria()
        {
            return new MerchantContractCriteria
            {
                ContractId = string.IsNullOrEmpty(ContractId) ? name : ContractId,
                Title = string.IsNullOrEmpty(Title) ? name : Title,
                RequiredEssence = RequiredEssence,
                MinEssenceAmount = MinEssenceAmount,
                EnforceDeliveryForm = EnforceDeliveryForm,
                RequiredForm = RequiredForm,
                MinCoherence = MinCoherence,
                ForbiddenEssence = ForbiddenEssence,
                ForbiddenMaxAmount = ForbiddenMaxAmount,
                RewardBonusGold = RewardBonusGold
            };
        }
    }
}
