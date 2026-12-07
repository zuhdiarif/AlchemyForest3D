using System;
using System.Collections.Generic;
using AlchemyForest.Core;
using AlchemyForest.Data;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public enum GameShellState
    {
        Title = 0,
        Playing = 1,
        Paused = 2
    }

    public sealed class GameStateHub : MonoBehaviour
    {
        public AlchemyDatabaseSO Database;
        public GameObject ThrownPotionTemplate;
        public Transform CauldronTransform;

        public readonly PlayerInventoryModel Inventory = new PlayerInventoryModel();
        public readonly AlchemicalOperatorRegistry Operators = new AlchemicalOperatorRegistry();
        public readonly HarmonicBrewResolver BrewResolver = new HarmonicBrewResolver();

        public int ActiveContractIndex;
        public bool IsModalUiOpen;
        public bool IsCutsceneActive;
        public GameShellState ShellState = GameShellState.Title;
        public bool PendingReturnToCauldron;
        public bool PendingReturnToStation;
        public ProcessStationType PendingReturnStationType;

        public bool PreserveFocusOnClose { get; private set; }
        public bool IsPlaying => ShellState == GameShellState.Playing && !IsModalUiOpen && !IsCutsceneActive;
        public bool IsNonClosableShellModalOpen => _openModals.Contains("Rescue") || _openModals.Contains("Victory");
        public string PinnedRecipeSignature => Inventory.Journal.PinnedRecipeSignature;
        public int DailyContractSeedDay { get; set; } = 1;
        public bool DailyContractCompletedToday { get; set; }

        public event Action OnInventoryChanged;
        public event Action<string> OnToastMessage;
        public event Action<ProcessStationType, Transform> OnOpenStation;
        public event Action<Transform> OnOpenCauldron;
        public event Action<Transform> OnOpenMerchant;
        public event Action OnToggleGrimoire;
        public event Action OnToggleInventory;
        public event Action OnCloseAllPanels;
        public event Action OnHideWorkstationsPreservingState;
        public event Action OnRestoreCauldronAfterBook;
        public event Action<ProcessStationType> OnRestoreStationAfterBook;
        public event Action<BrewedPotionResult> OnBrewVisualRequested;
        public event Action<BrewedPotionResult, bool> OnBrewCutsceneRequested;
        public event Action<BrewedPotionResult> OnDiscoveryMilestone;
        public event Action<GameShellState> OnShellStateChanged;
        public event Action OnTogglePause;
        public event Action<Color, Color, float> OnLiveCauldronPreview;
        public event Action<CreatureSpecies, string> OnEnemyDefeated;
        public event Action<BrewedPotionResult> OnPotionDrunk;
        public event Action<string> OnItemGathered;
        public event Action<int, bool> OnContractFulfilled;
        public event Action<StarterRecipeEntry> OnQuickLoadRecipeRequested;
        public event Action OnPinnedRecipeChanged;
        public event Action OnContractChanged;
        public event Action<DiscoveryEntry> OnLoadDiscoveryRecipeRequested;

        private readonly Dictionary<string, IngredientDefinitionSO> _ingredientLookup = new Dictionary<string, IngredientDefinitionSO>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _openModals = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private void Awake()
        {
            BuildIngredientLookup();
            SeedStarterInventory();
        }

        private void BuildIngredientLookup()
        {
            _ingredientLookup.Clear();
            if (Database == null || Database.Ingredients == null)
            {
                return;
            }
            foreach (IngredientDefinitionSO item in Database.Ingredients)
            {
                if (item != null)
                {
                    string key = string.IsNullOrEmpty(item.Id) ? item.name : item.Id;
                    _ingredientLookup[key] = item;
                }
            }
        }

        private void SeedStarterInventory()
        {
            if (Inventory.Reagents.Count > 0)
            {
                return;
            }
            string[] starters = { "Emberleaf", "Mooncap", "Dewberry", "IronOre", "RoughDiamond", "PureWater", "PureWater", "MuddyWater", "WolfBlood" };
            foreach (string id in starters)
            {
                SubstanceProfile sub = CreateSubstanceById(id);
                if (sub != null)
                {
                    Inventory.AddReagent(sub);
                }
            }
        }

        public void SetShellState(GameShellState next)
        {
            ShellState = next;
            Time.timeScale = next == GameShellState.Paused ? 0.0f : 1.0f;
            OnShellStateChanged?.Invoke(next);
        }

        public SubstanceProfile CreateSubstanceById(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (_ingredientLookup.Count == 0)
            {
                BuildIngredientLookup();
            }
            if (_ingredientLookup.TryGetValue(id, out IngredientDefinitionSO so))
            {
                return so.CreateRuntimeInstance();
            }
            return null;
        }

        public List<IngredientDefinitionSO> GetAllSolvents()
        {
            List<IngredientDefinitionSO> solvents = new List<IngredientDefinitionSO>();
            if (Database != null && Database.Ingredients != null)
            {
                foreach (IngredientDefinitionSO item in Database.Ingredients)
                {
                    if (item != null && item.IsSolvent)
                    {
                        solvents.Add(item);
                    }
                }
            }
            return solvents;
        }

        public List<CompoundRuleDefinition> GetExtraRules()
        {
            List<CompoundRuleDefinition> list = new List<CompoundRuleDefinition>();
            if (Database != null && Database.ExtraCompoundRules != null)
            {
                foreach (CompoundEffectRuleSO rule in Database.ExtraCompoundRules)
                {
                    if (rule != null)
                    {
                        list.Add(rule.ToRuleDefinition());
                    }
                }
            }
            return list;
        }

        public MerchantContractCriteria GetActiveContractCriteria()
        {
            if (Database == null || Database.StarterContracts == null || Database.StarterContracts.Count == 0)
            {
                return null;
            }
            int idx = Mathf.Abs(ActiveContractIndex) % Database.StarterContracts.Count;
            MerchantContractSO so = Database.StarterContracts[idx];
            return so != null ? so.ToCriteria() : null;
        }

        public MerchantContractSO GetActiveContractAsset()
        {
            if (Database == null || Database.StarterContracts == null || Database.StarterContracts.Count == 0)
            {
                return null;
            }
            int idx = Mathf.Abs(ActiveContractIndex) % Database.StarterContracts.Count;
            return Database.StarterContracts[idx];
        }

        public void CycleContract()
        {
            if (Database == null || Database.StarterContracts == null || Database.StarterContracts.Count == 0)
            {
                return;
            }
            ActiveContractIndex = (ActiveContractIndex + 1) % Database.StarterContracts.Count;
            OnContractChanged?.Invoke();
            NotifyInventoryChanged();
        }

        public void AdvanceDailyContract(int dayNumber)
        {
            DailyContractSeedDay = Math.Max(1, dayNumber);
            DailyContractCompletedToday = false;
            if (Database != null && Database.StarterContracts != null && Database.StarterContracts.Count > 0)
            {
                ActiveContractIndex = (DailyContractSeedDay - 1) % Database.StarterContracts.Count;
            }
            OnContractChanged?.Invoke();
            NotifyInventoryChanged();
        }

        public bool TryPaidRefreshContract(int costGold = 15)
        {
            if (Database == null || Database.StarterContracts == null || Database.StarterContracts.Count <= 1)
            {
                return false;
            }
            if (!Inventory.TrySpendGold(costGold))
            {
                PostToast("Need " + costGold + "g to post a new guild request.");
                return false;
            }
            ActiveContractIndex = (ActiveContractIndex + 1) % Database.StarterContracts.Count;
            DailyContractCompletedToday = false;
            OnInventoryChanged?.Invoke();
            OnContractChanged?.Invoke();
            PostToast("Guild request refreshed (-" + costGold + "g).");
            return true;
        }

        public void TogglePinRecipe(string signatureHash)
        {
            if (string.IsNullOrEmpty(signatureHash) || string.Equals(Inventory.Journal.PinnedRecipeSignature, signatureHash, StringComparison.Ordinal))
            {
                SetPinnedRecipe(string.Empty);
                return;
            }
            SetPinnedRecipe(signatureHash);
        }

        public void SetPinnedRecipe(string signatureHash)
        {
            Inventory.Journal.PinnedRecipeSignature = signatureHash ?? string.Empty;
            OnPinnedRecipeChanged?.Invoke();
        }

        public DiscoveryEntry GetPinnedRecipeEntry()
        {
            return Inventory.Journal.GetEntry(Inventory.Journal.PinnedRecipeSignature);
        }

        public void RequestLoadDiscoveryRecipe(DiscoveryEntry entry)
        {
            if (entry != null)
            {
                OnLoadDiscoveryRecipeRequested?.Invoke(entry);
            }
        }

        public void NotifyContractChanged()
        {
            OnContractChanged?.Invoke();
        }

        public void NotifyPinnedRecipeChanged()
        {
            OnPinnedRecipeChanged?.Invoke();
        }

        public void NotifyInventoryChanged()
        {
            OnInventoryChanged?.Invoke();
        }

        public void PostToast(string message)
        {
            OnToastMessage?.Invoke(message);
        }

        public void RequestOpenStation(ProcessStationType stationType, Transform focusTarget)
        {
            OnOpenStation?.Invoke(stationType, focusTarget);
        }

        public void RequestOpenCauldron(Transform focusTarget)
        {
            OnOpenCauldron?.Invoke(focusTarget);
        }

        public void RequestOpenMerchant(Transform focusTarget)
        {
            OnOpenMerchant?.Invoke(focusTarget);
        }

        public void RequestToggleGrimoire()
        {
            OnToggleGrimoire?.Invoke();
        }

        public void RequestToggleInventory()
        {
            OnToggleInventory?.Invoke();
        }

        public bool IsModalOpen(string modalId)
        {
            return !string.IsNullOrEmpty(modalId) && _openModals.Contains(modalId);
        }

        public void SetModalOpen(string modalId, bool open)
        {
            if (!string.IsNullOrEmpty(modalId))
            {
                if (open)
                {
                    _openModals.Add(modalId);
                }
                else
                {
                    _openModals.Remove(modalId);
                }
            }
            IsModalUiOpen = _openModals.Count > 0;
        }

        public void ClearPendingReturnToBrewing()
        {
            PendingReturnToCauldron = false;
            PendingReturnToStation = false;
        }

        public void RequestHideWorkstationsPreservingState()
        {
            OnHideWorkstationsPreservingState?.Invoke();
        }

        public bool RequestRestoreAfterBookIfPending()
        {
            if (PendingReturnToCauldron)
            {
                PendingReturnToCauldron = false;
                PendingReturnToStation = false;
                OnRestoreCauldronAfterBook?.Invoke();
                return true;
            }
            if (PendingReturnToStation)
            {
                PendingReturnToStation = false;
                ProcessStationType stationType = PendingReturnStationType;
                OnRestoreStationAfterBook?.Invoke(stationType);
                return true;
            }
            return false;
        }

        public void RequestCloseAllPanels()
        {
            ClearPendingReturnToBrewing();
            OnCloseAllPanels?.Invoke();
        }

        public void RequestClosePanelsPreservingFocus()
        {
            ClearPendingReturnToBrewing();
            PreserveFocusOnClose = true;
            try
            {
                OnCloseAllPanels?.Invoke();
            }
            finally
            {
                PreserveFocusOnClose = false;
            }
        }

        public void RequestTogglePause()
        {
            OnTogglePause?.Invoke();
        }

        public void RequestBrewVisual(BrewedPotionResult result, bool isNewDiscovery = false)
        {
            OnBrewVisualRequested?.Invoke(result);
            OnBrewCutsceneRequested?.Invoke(result, isNewDiscovery);
            if (isNewDiscovery)
            {
                OnDiscoveryMilestone?.Invoke(result);
            }
        }

        public void NotifyEnemyDefeated(CreatureSpecies species, string dropResourceId)
        {
            OnEnemyDefeated?.Invoke(species, dropResourceId);
        }

        public void NotifyPotionDrunk(BrewedPotionResult potion)
        {
            OnPotionDrunk?.Invoke(potion);
        }

        public void NotifyItemGathered(string resourceId)
        {
            OnItemGathered?.Invoke(resourceId);
        }

        public void NotifyContractFulfilled(int bonusGold, bool isFirstContract)
        {
            DailyContractCompletedToday = true;
            OnContractFulfilled?.Invoke(bonusGold, isFirstContract);
            OnContractChanged?.Invoke();
        }

        public void RequestQuickLoadRecipe(StarterRecipeEntry recipe)
        {
            if (recipe != null)
            {
                OnQuickLoadRecipeRequested?.Invoke(recipe);
            }
        }

        public void BroadcastLiveCauldronPreview(Color primary, Color secondary, float wobbleAmplitude)
        {
            OnLiveCauldronPreview?.Invoke(primary, secondary, wobbleAmplitude);
        }
    }
}
