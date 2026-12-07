using System;
using AlchemyForest.Core;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class AlchemyQuestController : MonoBehaviour
    {
        public int CurrentChapterIndex { get; private set; }
        public int CurrentProgress { get; private set; }
        public bool IsMasterVictory { get; private set; }

        public event Action OnQuestChanged;
        public event Action OnVictoryUnlocked;

        private GameStateHub _hub;

        private void Awake()
        {
            _hub = GetComponent<GameStateHub>();
            if (_hub == null) _hub = FindFirstObjectByType<GameStateHub>();
        }

        private void OnEnable()
        {
            if (_hub != null)
            {
                _hub.OnPotionDrunk += HandlePotionDrunk;
                _hub.OnEnemyDefeated += HandleEnemyDefeated;
                _hub.OnContractFulfilled += HandleContractFulfilled;
            }
        }

        private void OnDisable()
        {
            if (_hub != null)
            {
                _hub.OnPotionDrunk -= HandlePotionDrunk;
                _hub.OnEnemyDefeated -= HandleEnemyDefeated;
                _hub.OnContractFulfilled -= HandleContractFulfilled;
            }
        }

        private void HandlePotionDrunk(BrewedPotionResult potion)
        {
            RecordPotionDrunk(potion);
        }

        private void HandleEnemyDefeated(CreatureSpecies species, string dropResourceId)
        {
            RecordEnemyDefeated(species);
        }

        private void HandleContractFulfilled(int bonusGold, bool isFirst)
        {
            RecordContractFulfilled(_hub != null ? _hub.Inventory.ContractsCompleted : 1);
        }

        public void RecordPotionDrunk(BrewedPotionResult potion)
        {
            if (CurrentChapterIndex != 0 || potion == null) return;
            CurrentProgress = 1;
            CompleteCurrentChapter();
        }

        public void RecordEnemyDefeated(CreatureSpecies species)
        {
            if (CurrentChapterIndex == 1 && (species == CreatureSpecies.SporeSlime || species == CreatureSpecies.ShadowWolf || species == CreatureSpecies.MireBeetle))
            {
                CurrentProgress = Mathf.Min(2, CurrentProgress + 1);
                OnQuestChanged?.Invoke();
                if (CurrentProgress >= 2)
                {
                    CompleteCurrentChapter();
                }
            }
            else if (CurrentChapterIndex == 2 && species == CreatureSpecies.StoneGolem)
            {
                CurrentProgress = 1;
                CompleteCurrentChapter();
            }
        }

        public void RecordContractFulfilled(int totalContractsCompleted)
        {
            if (CurrentChapterIndex != 3 || totalContractsCompleted <= 0) return;
            CurrentProgress = 1;
            CompleteCurrentChapter();
        }

        public void SetQuestState(int chapterIndex, int progress, bool endlessUnlocked)
        {
            CurrentChapterIndex = Mathf.Clamp(chapterIndex, 0, 4);
            CurrentProgress = Mathf.Max(0, progress);
            IsMasterVictory = endlessUnlocked || CurrentChapterIndex >= 4;
            OnQuestChanged?.Invoke();
        }

        public void ContinueEndlessMode()
        {
            if (CurrentChapterIndex < 4)
            {
                CurrentChapterIndex = 4;
                CurrentProgress = 0;
            }
            IsMasterVictory = true;
            OnQuestChanged?.Invoke();
        }

        public int GetRequiredCount()
        {
            switch (CurrentChapterIndex)
            {
                case 0: return 1;
                case 1: return 2;
                case 2: return 1;
                case 3: return 1;
                default: return 1;
            }
        }

        public string GetChapterTitle()
        {
            switch (CurrentChapterIndex)
            {
                case 0: return "Ch 1: Apothecary Awakening";
                case 1: return "Ch 2: Woodland Purge";
                case 2: return "Ch 3: Quarry Shatter";
                case 3: return "Ch 4: Grand Contract";
                default: return "Master Alchemist Freeplay";
            }
        }

        public string GetObjectiveText()
        {
            switch (CurrentChapterIndex)
            {
                case 0: return "Brew at Cauldron [E] & Drink 1 Potion [F]";
                case 1: return "Brew Strength/Attack Tonic, then Defeat 2 Beasts";
                case 2: return "Prepare Buff/Blast Flask & Shatter Stone Golem";
                case 3: return "Seal 1 Contract at the Merchant Caravan";
                default: return "Master endless forest brews, upgrades & night herbs";
            }
        }

        public string GetProgressBadge()
        {
            if (CurrentChapterIndex >= 4) return "MASTER";
            return string.Format("CH {0}/4  {1}/{2}", CurrentChapterIndex + 1, CurrentProgress, GetRequiredCount());
        }

        public Vector3 GetRecommendedTargetWorldPos()
        {
            switch (CurrentChapterIndex)
            {
                case 0: return new Vector3(0.0f, 0.28f, 3.40f);
                case 1: return new Vector3(15.50f, 0.0f, -13.50f);
                case 2: return new Vector3(21.50f, 0.0f, 18.00f);
                case 3: return new Vector3(-11.00f, 0.0f, -2.00f);
                default: return new Vector3(0.0f, 0.28f, 3.40f);
            }
        }

        public string GetRecommendedTargetLabel()
        {
            switch (CurrentChapterIndex)
            {
                case 0: return "CAULDRON";
                case 1: return "MIRE";
                case 2: return "MINE";
                case 3: return "SHOP";
                default: return "HOME";
            }
        }

        private void CompleteCurrentChapter()
        {
            int finished = CurrentChapterIndex;
            GrantChapterReward(finished);
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.QuestComplete, 0.04f);

            if (finished >= 3)
            {
                CurrentChapterIndex = 4;
                CurrentProgress = 0;
                IsMasterVictory = true;
                OnQuestChanged?.Invoke();
                OnVictoryUnlocked?.Invoke();
                return;
            }

            CurrentChapterIndex = finished + 1;
            CurrentProgress = 0;
            OnQuestChanged?.Invoke();
        }

        private void GrantChapterReward(int completedChapter)
        {
            if (_hub == null) return;

            switch (completedChapter)
            {
                case 0:
                    _hub.Inventory.AddGold(45);
                    _hub.Inventory.EmptyVials += 2;
                    AddStarterSubstance("Emberleaf", 1);
                    _hub.PostToast("Chapter 1 Complete! +45g, +2 Vials, +Emberleaf");
                    break;
                case 1:
                    _hub.Inventory.AddGold(70);
                    AddStarterSubstance("RoughDiamond", 1);
                    AddStarterSubstance("PureWater", 2);
                    _hub.PostToast("Chapter 2 Complete! +70g, +Rough Diamond, +2 Water");
                    break;
                case 2:
                    _hub.Inventory.AddGold(110);
                    if (_hub.Inventory.PickaxeTier < 2)
                    {
                        _hub.Inventory.PickaxeTier = 2;
                    }
                    AddStarterSubstance("Emberleaf", 2);
                    _hub.PostToast("Chapter 3 Complete! +110g & Quarry Pickaxe Tier 2!");
                    break;
                case 3:
                    _hub.Inventory.AddGold(150);
                    _hub.PostToast("Grand Contract Fulfilled! +150g — Master Alchemist!");
                    break;
            }
            _hub.NotifyInventoryChanged();
        }

        private void AddStarterSubstance(string id, int count)
        {
            if (_hub == null) return;
            for (int i = 0; i < count; i++)
            {
                SubstanceProfile sub = _hub.CreateSubstanceById(id);
                if (sub != null)
                {
                    _hub.Inventory.AddReagent(sub);
                }
            }
        }
    }
}
