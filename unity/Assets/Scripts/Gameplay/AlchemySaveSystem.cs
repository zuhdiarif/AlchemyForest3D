using System;
using System.Collections.Generic;
using System.IO;
using AlchemyForest.Core;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    [Serializable]
    public sealed class SavedSpectrumDto
    {
        public float[] Channels = new float[EssenceSpectrum.ChannelCount];
    }

    [Serializable]
    public sealed class SavedReagentDto
    {
        public string Id;
        public string DisplayName;
        public SavedSpectrumDto ActiveSpectrum = new SavedSpectrumDto();
        public SavedSpectrumDto HiddenSpectrum = new SavedSpectrumDto();
        public float Coherence;
        public float Entropy;
        public float PhaseAngle;
        public int PreferredForm;
        public bool PhaseLocked;
        public List<string> Tags = new List<string>();
        public List<string> ProcessHistory = new List<string>();
    }

    [Serializable]
    public sealed class SavedEffectDto
    {
        public string EffectId;
        public string DisplayName;
        public float Potency;
        public float DurationSeconds;
        public bool IsBackfire;
    }

    [Serializable]
    public sealed class SavedPotionDto
    {
        public string SignatureHash;
        public string DisplayName;
        public SavedSpectrumDto FinalSpectrum = new SavedSpectrumDto();
        public float Coherence;
        public float Entropy;
        public float DominantHue01;
        public int DeliveryForm;
        public int DominantPhaseRelation;
        public int RingStyle;
        public int Motif;
        public int PetalSymmetry;
        public float PrimaryHue01;
        public float SecondaryHue01;
        public float BurstEnergy;
        public List<SavedEffectDto> Effects = new List<SavedEffectDto>();
        public List<string> Tags = new List<string>();
        public List<string> StepSummary = new List<string>();
    }

    [Serializable]
    public sealed class SavedJournalEntryDto
    {
        public string SignatureHash;
        public string DisplayName;
        public int PrimaryEssence;
        public List<string> ProcessLog = new List<string>();
        public int BrewCount;
        public string BaseLiquidId;
        public List<string> ReagentIds = new List<string>();
        public int Heat = (int)HeatLevel.Boil;
        public int Stir = (int)StirMode.None;
        public int DeliveryForm = (int)AlchemyForest.Core.DeliveryForm.Drink;
        public bool IsFavorite;
    }

    [Serializable]
    public sealed class AlchemySaveData
    {
        public int Version = 2;
        public int DayNumber = 1;
        public float TimeOfDay01 = 0.36f;
        public int Gold = 80;
        public int PickaxeTier = 1;
        public int EmptyVials = 8;
        public int ContractsCompleted;
        public int ActiveContractIndex;
        public int QuestChapterIndex;
        public int QuestProgress;
        public bool EndlessUnlocked;
        public string PinnedRecipeSignature;
        public float PlayerPosX;
        public float PlayerPosY;
        public float PlayerPosZ;
        public float PlayerYaw;
        public float PlayerHealth = 100.0f;
        public bool HasSavedPlayerState;
        public int SelectedHotbarSlot;
        public bool DailyContractCompletedToday;
        public int DailyContractSeedDay = 1;
        public List<string> OwnedUpgrades = new List<string>();
        public List<string> AppraisedHashes = new List<string>();
        public List<SavedReagentDto> Reagents = new List<SavedReagentDto>();
        public List<SavedPotionDto> BrewedPotions = new List<SavedPotionDto>();
        public List<SavedJournalEntryDto> JournalEntries = new List<SavedJournalEntryDto>();
    }

    public sealed class AlchemySaveSystem : MonoBehaviour
    {
        private GameStateHub _hub;
        private AlchemyQuestController _questCtrl;
        private DayNightCycleController _dayNight;

        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, "alchemy_forest_save.json");

        private void Awake()
        {
            _hub = GetComponent<GameStateHub>();
            if (_hub == null) _hub = FindFirstObjectByType<GameStateHub>();
            _questCtrl = GetComponent<AlchemyQuestController>();
            if (_questCtrl == null) _questCtrl = FindFirstObjectByType<AlchemyQuestController>();
            _dayNight = GetComponent<DayNightCycleController>();
            if (_dayNight == null) _dayNight = FindFirstObjectByType<DayNightCycleController>();
        }

        private void OnEnable()
        {
            if (_hub != null)
            {
                _hub.OnBrewVisualRequested += HandleAutoSaveBrew;
                _hub.OnContractFulfilled += HandleAutoSaveContract;
                _hub.OnShellStateChanged += HandleAutoSaveShell;
            }
            if (_questCtrl != null)
            {
                _questCtrl.OnQuestChanged += HandleAutoSaveQuest;
            }
        }

        private void OnDisable()
        {
            if (_hub != null)
            {
                _hub.OnBrewVisualRequested -= HandleAutoSaveBrew;
                _hub.OnContractFulfilled -= HandleAutoSaveContract;
                _hub.OnShellStateChanged -= HandleAutoSaveShell;
            }
            if (_questCtrl != null)
            {
                _questCtrl.OnQuestChanged -= HandleAutoSaveQuest;
            }
        }

        private void HandleAutoSaveBrew(BrewedPotionResult _) => SaveIfPlayingRuntime();
        private void HandleAutoSaveContract(int _, bool __) => SaveIfPlayingRuntime();
        private void HandleAutoSaveQuest() => SaveIfPlayingRuntime();

        private void HandleAutoSaveShell(GameShellState state)
        {
            if (state == GameShellState.Paused)
            {
                SaveIfPlayingRuntime();
            }
        }

        private void SaveIfPlayingRuntime()
        {
            if (Application.isPlaying && _hub != null && _hub.ShellState != GameShellState.Title)
            {
                SaveNow();
            }
        }

        public static bool HasSaveFile()
        {
            return File.Exists(SaveFilePath);
        }

        public static bool TryPeekSaveSummary(out int savedDay, out int savedGold)
        {
            savedDay = 1;
            savedGold = 80;
            if (!HasSaveFile()) return false;
            try
            {
                string raw = File.ReadAllText(SaveFilePath);
                AlchemySaveData dto = JsonUtility.FromJson<AlchemySaveData>(raw);
                if (dto == null) return false;
                savedDay = Mathf.Max(1, dto.DayNumber);
                savedGold = dto.Gold;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void DeleteSave()
        {
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                }
            }
            catch
            {
            }
        }

        public bool SaveCurrentState()
        {
            return SaveNow();
        }

        public bool SaveNow()
        {
            try
            {
                string json = SerializeToJson();
                string dir = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(SaveFilePath, json);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool LoadFromDisk()
        {
            if (!HasSaveFile()) return false;
            try
            {
                string json = File.ReadAllText(SaveFilePath);
                return DeserializeFromJson(json);
            }
            catch
            {
                return false;
            }
        }

        public string SerializeToJson()
        {
            AlchemySaveData data = BuildSaveData();
            return JsonUtility.ToJson(data, true);
        }

        public AlchemySaveData BuildSaveData()
        {
            if (_hub == null) _hub = GetComponent<GameStateHub>();
            if (_hub == null) _hub = FindFirstObjectByType<GameStateHub>();
            if (_questCtrl == null) _questCtrl = GetComponent<AlchemyQuestController>();
            if (_questCtrl == null) _questCtrl = FindFirstObjectByType<AlchemyQuestController>();
            if (_dayNight == null) _dayNight = GetComponent<DayNightCycleController>();
            if (_dayNight == null) _dayNight = FindFirstObjectByType<DayNightCycleController>();

            AlchemySaveData data = new AlchemySaveData();
            if (_dayNight != null)
            {
                data.DayNumber = _dayNight.DayNumber;
                data.TimeOfDay01 = _dayNight.TimeOfDay01;
            }
            if (_questCtrl != null)
            {
                data.QuestChapterIndex = _questCtrl.CurrentChapterIndex;
                data.QuestProgress = _questCtrl.CurrentProgress;
                data.EndlessUnlocked = _questCtrl.IsMasterVictory;
            }
            if (_hub != null)
            {
                PlayerInventoryModel inv = _hub.Inventory;
                data.Gold = inv.Gold;
                data.PickaxeTier = inv.PickaxeTier;
                data.EmptyVials = inv.EmptyVials;
                data.ContractsCompleted = inv.ContractsCompleted;
                data.ActiveContractIndex = _hub.ActiveContractIndex;
                data.PinnedRecipeSignature = _hub.PinnedRecipeSignature ?? string.Empty;
                data.DailyContractCompletedToday = _hub.DailyContractCompletedToday;
                data.DailyContractSeedDay = Math.Max(1, _hub.DailyContractSeedDay);

                foreach (string u in inv.OwnedUpgrades) data.OwnedUpgrades.Add(u);
                foreach (string ah in inv.AppraisedHashes) data.AppraisedHashes.Add(ah);

                for (int i = 0; i < inv.Reagents.Count; i++)
                {
                    SubstanceProfile sub = inv.Reagents[i];
                    if (sub == null) continue;
                    SavedReagentDto rDto = new SavedReagentDto
                    {
                        Id = sub.Id,
                        DisplayName = sub.DisplayName,
                        ActiveSpectrum = PackSpectrum(sub.ActiveSpectrum),
                        HiddenSpectrum = PackSpectrum(sub.HiddenSpectrum),
                        Coherence = sub.Coherence,
                        Entropy = sub.Entropy,
                        PhaseAngle = sub.PhaseAngle,
                        PreferredForm = (int)sub.PreferredForm,
                        PhaseLocked = sub.PhaseLocked
                    };
                    if (sub.Tags != null)
                    {
                        foreach (string tag in sub.Tags) rDto.Tags.Add(tag);
                    }
                    if (sub.ProcessHistory != null)
                    {
                        rDto.ProcessHistory.AddRange(sub.ProcessHistory);
                    }
                    data.Reagents.Add(rDto);
                }

                for (int i = 0; i < inv.BrewedPotions.Count; i++)
                {
                    BrewedPotionResult p = inv.BrewedPotions[i];
                    if (p == null) continue;
                    SavedPotionDto pDto = new SavedPotionDto
                    {
                        SignatureHash = p.SignatureHash,
                        DisplayName = p.DisplayName,
                        FinalSpectrum = PackSpectrum(p.FinalSpectrum),
                        Coherence = p.Coherence,
                        Entropy = p.Entropy,
                        DominantHue01 = p.DominantHue01,
                        DeliveryForm = (int)p.DeliveryForm,
                        DominantPhaseRelation = (int)p.DominantPhaseRelation,
                        RingStyle = p.VfxProfile != null ? (int)p.VfxProfile.RingStyle : 0,
                        Motif = p.VfxProfile != null ? (int)p.VfxProfile.Motif : 0,
                        PetalSymmetry = p.VfxProfile != null ? p.VfxProfile.PetalSymmetry : 6,
                        PrimaryHue01 = p.VfxProfile != null ? p.VfxProfile.PrimaryHue01 : p.DominantHue01,
                        SecondaryHue01 = p.VfxProfile != null ? p.VfxProfile.SecondaryHue01 : p.DominantHue01,
                        BurstEnergy = p.VfxProfile != null ? p.VfxProfile.BurstEnergy : 1.0f
                    };
                    if (p.Effects != null)
                    {
                        for (int e = 0; e < p.Effects.Count; e++)
                        {
                            PotionEffectEntry eff = p.Effects[e];
                            if (eff == null) continue;
                            pDto.Effects.Add(new SavedEffectDto
                            {
                                EffectId = eff.EffectId,
                                DisplayName = eff.DisplayName,
                                Potency = eff.Potency,
                                DurationSeconds = eff.DurationSeconds,
                                IsBackfire = eff.IsBackfire
                            });
                        }
                    }
                    if (p.Tags != null)
                    {
                        foreach (string tag in p.Tags) pDto.Tags.Add(tag);
                    }
                    if (p.StepSummary != null)
                    {
                        pDto.StepSummary.AddRange(p.StepSummary);
                    }
                    data.BrewedPotions.Add(pDto);
                }

                foreach (KeyValuePair<string, DiscoveryEntry> kvp in inv.Journal.Entries)
                {
                    DiscoveryEntry je = kvp.Value;
                    if (je == null) continue;
                    SavedJournalEntryDto jDto = new SavedJournalEntryDto
                    {
                        SignatureHash = je.SignatureHash,
                        DisplayName = je.DisplayName,
                        PrimaryEssence = (int)je.PrimaryEssence,
                        BrewCount = je.BrewCount,
                        BaseLiquidId = je.BaseLiquidId ?? string.Empty,
                        Heat = (int)je.Heat,
                        Stir = (int)je.Stir,
                        DeliveryForm = (int)je.DeliveryForm,
                        IsFavorite = je.IsFavorite
                    };
                    if (je.ProcessLog != null) jDto.ProcessLog.AddRange(je.ProcessLog);
                    if (je.ReagentIds != null) jDto.ReagentIds.AddRange(je.ReagentIds);
                    data.JournalEntries.Add(jDto);
                }
            }

            PlayerAlchemistController player = FindFirstObjectByType<PlayerAlchemistController>();
            if (player != null)
            {
                Vector3 pos = player.transform.position;
                data.PlayerPosX = pos.x;
                data.PlayerPosY = pos.y;
                data.PlayerPosZ = pos.z;
                data.PlayerYaw = player.transform.eulerAngles.y;
                data.SelectedHotbarSlot = player.SelectedHotbarIndex;
                PlayerStatusController status = player.Status != null ? player.Status : player.GetComponent<PlayerStatusController>();
                if (status != null)
                {
                    data.PlayerHealth = status.Health;
                }
                data.HasSavedPlayerState = true;
            }

            return data;
        }

        public bool DeserializeFromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;
            AlchemySaveData data = JsonUtility.FromJson<AlchemySaveData>(json);
            return ApplySaveData(data);
        }

        public bool ApplySaveData(AlchemySaveData data)
        {
            if (data == null) return false;

            if (_hub == null) _hub = GetComponent<GameStateHub>();
            if (_hub == null) _hub = FindFirstObjectByType<GameStateHub>();
            if (_questCtrl == null) _questCtrl = GetComponent<AlchemyQuestController>();
            if (_questCtrl == null) _questCtrl = FindFirstObjectByType<AlchemyQuestController>();
            if (_dayNight == null) _dayNight = GetComponent<DayNightCycleController>();
            if (_dayNight == null) _dayNight = FindFirstObjectByType<DayNightCycleController>();

            if (_hub != null)
            {
                PlayerInventoryModel inv = _hub.Inventory;
                inv.Gold = Mathf.Max(0, data.Gold);
                inv.PickaxeTier = Mathf.Max(1, data.PickaxeTier);
                inv.EmptyVials = Mathf.Max(0, data.EmptyVials);
                inv.ContractsCompleted = Mathf.Max(0, data.ContractsCompleted);
                _hub.ActiveContractIndex = Mathf.Max(0, data.ActiveContractIndex);
                _hub.DailyContractSeedDay = Math.Max(1, data.DailyContractSeedDay);
                _hub.DailyContractCompletedToday = data.DailyContractCompletedToday;

                inv.OwnedUpgrades.Clear();
                if (data.OwnedUpgrades != null)
                {
                    for (int i = 0; i < data.OwnedUpgrades.Count; i++) inv.AddUpgrade(data.OwnedUpgrades[i]);
                }

                inv.AppraisedHashes.Clear();
                if (data.AppraisedHashes != null)
                {
                    for (int i = 0; i < data.AppraisedHashes.Count; i++)
                    {
                        if (!string.IsNullOrEmpty(data.AppraisedHashes[i])) inv.AppraisedHashes.Add(data.AppraisedHashes[i]);
                    }
                }

                inv.Reagents.Clear();
                if (data.Reagents != null)
                {
                    for (int i = 0; i < data.Reagents.Count; i++)
                    {
                        SavedReagentDto rDto = data.Reagents[i];
                        if (rDto == null) continue;
                        SubstanceProfile sub = new SubstanceProfile
                        {
                            Id = rDto.Id ?? string.Empty,
                            DisplayName = rDto.DisplayName ?? string.Empty,
                            ActiveSpectrum = UnpackSpectrum(rDto.ActiveSpectrum),
                            HiddenSpectrum = UnpackSpectrum(rDto.HiddenSpectrum),
                            Coherence = rDto.Coherence,
                            Entropy = rDto.Entropy,
                            PhaseAngle = rDto.PhaseAngle,
                            PreferredForm = (DeliveryForm)rDto.PreferredForm,
                            PhaseLocked = rDto.PhaseLocked
                        };
                        if (rDto.Tags != null)
                        {
                            for (int t = 0; t < rDto.Tags.Count; t++) sub.Tags.Add(rDto.Tags[t]);
                        }
                        if (rDto.ProcessHistory != null)
                        {
                            sub.ProcessHistory.AddRange(rDto.ProcessHistory);
                        }
                        inv.Reagents.Add(sub);
                    }
                    inv.SanitizeCorruptedSolventTags();
                }

                inv.BrewedPotions.Clear();
                if (data.BrewedPotions != null)
                {
                    for (int i = 0; i < data.BrewedPotions.Count; i++)
                    {
                        SavedPotionDto pDto = data.BrewedPotions[i];
                        if (pDto == null) continue;
                        BrewedPotionResult p = new BrewedPotionResult
                        {
                            SignatureHash = pDto.SignatureHash ?? string.Empty,
                            DisplayName = pDto.DisplayName ?? string.Empty,
                            FinalSpectrum = UnpackSpectrum(pDto.FinalSpectrum),
                            Coherence = pDto.Coherence,
                            Entropy = pDto.Entropy,
                            DominantHue01 = pDto.DominantHue01,
                            DeliveryForm = (DeliveryForm)pDto.DeliveryForm,
                            DominantPhaseRelation = (PhaseRelation)pDto.DominantPhaseRelation,
                            VfxProfile = new AlchemyVfxProfile
                            {
                                RingStyle = (ArcaneRingStyle)pDto.RingStyle,
                                Motif = (ElementalMotif)pDto.Motif,
                                PetalSymmetry = pDto.PetalSymmetry,
                                PrimaryHue01 = pDto.PrimaryHue01,
                                SecondaryHue01 = pDto.SecondaryHue01,
                                BurstEnergy = pDto.BurstEnergy
                            }
                        };
                        if (pDto.Effects != null)
                        {
                            for (int e = 0; e < pDto.Effects.Count; e++)
                            {
                                SavedEffectDto eDto = pDto.Effects[e];
                                if (eDto == null) continue;
                                p.Effects.Add(new PotionEffectEntry
                                {
                                    EffectId = eDto.EffectId,
                                    DisplayName = eDto.DisplayName,
                                    Potency = eDto.Potency,
                                    DurationSeconds = eDto.DurationSeconds,
                                    IsBackfire = eDto.IsBackfire
                                });
                            }
                        }
                        if (pDto.Tags != null)
                        {
                            for (int t = 0; t < pDto.Tags.Count; t++) p.Tags.Add(pDto.Tags[t]);
                        }
                        if (pDto.StepSummary != null)
                        {
                            p.StepSummary.AddRange(pDto.StepSummary);
                        }
                        inv.BrewedPotions.Add(p);
                    }
                }

                inv.Journal.Clear();
                if (data.JournalEntries != null)
                {
                    for (int j = 0; j < data.JournalEntries.Count; j++)
                    {
                        SavedJournalEntryDto jDto = data.JournalEntries[j];
                        if (jDto == null) continue;
                        EssenceType primaryEss = jDto.PrimaryEssence >= 0 && jDto.PrimaryEssence < EssenceSpectrum.ChannelCount
                            ? (EssenceType)jDto.PrimaryEssence
                            : EssenceType.Aether;
                        HeatLevel heat = jDto.Heat >= 0 && jDto.Heat <= 2 ? (HeatLevel)jDto.Heat : HeatLevel.Boil;
                        StirMode stir = jDto.Stir >= 0 && jDto.Stir <= 2 ? (StirMode)jDto.Stir : StirMode.None;
                        DeliveryForm form = jDto.DeliveryForm >= 0 && jDto.DeliveryForm <= 5 ? (DeliveryForm)jDto.DeliveryForm : DeliveryForm.Drink;

                        inv.Journal.RestoreEntry(
                            jDto.SignatureHash,
                            jDto.DisplayName,
                            primaryEss,
                            jDto.ProcessLog,
                            jDto.BrewCount,
                            jDto.BaseLiquidId,
                            jDto.ReagentIds,
                            heat,
                            stir,
                            form,
                            jDto.IsFavorite
                        );
                    }
                }

                _hub.SetPinnedRecipe(data.PinnedRecipeSignature ?? string.Empty);
                _hub.NotifyContractChanged();
                _hub.NotifyInventoryChanged();
            }

            if (_questCtrl != null)
            {
                _questCtrl.SetQuestState(data.QuestChapterIndex, data.QuestProgress, data.EndlessUnlocked);
            }
            if (_dayNight != null)
            {
                _dayNight.SetTimeState(data.DayNumber, data.TimeOfDay01);
            }

            if (data.HasSavedPlayerState)
            {
                PlayerAlchemistController player = FindFirstObjectByType<PlayerAlchemistController>();
                if (player != null)
                {
                    float px = float.IsNaN(data.PlayerPosX) || float.IsInfinity(data.PlayerPosX) ? 0.0f : data.PlayerPosX;
                    float py = float.IsNaN(data.PlayerPosY) || float.IsInfinity(data.PlayerPosY) ? 0.05f : data.PlayerPosY;
                    float pz = float.IsNaN(data.PlayerPosZ) || float.IsInfinity(data.PlayerPosZ) ? -3.5f : data.PlayerPosZ;
                    float yaw = float.IsNaN(data.PlayerYaw) || float.IsInfinity(data.PlayerYaw) ? 0.0f : data.PlayerYaw;

                    Vector2 planar = new Vector2(px, pz);
                    const float maxRadius = 43.0f;
                    if (planar.sqrMagnitude > maxRadius * maxRadius)
                    {
                        planar = planar.normalized * maxRadius;
                        px = planar.x;
                        pz = planar.y;
                    }
                    py = Mathf.Clamp(py, 0.05f, 15.0f);

                    Vector3 targetPos = new Vector3(px, py, pz);
                    CharacterController cc = player.GetComponent<CharacterController>();
                    bool prevCcEnabled = cc != null && cc.enabled;
                    if (cc != null) cc.enabled = false;
                    player.transform.position = targetPos;
                    player.transform.rotation = Quaternion.Euler(0.0f, yaw, 0.0f);
                    if (cc != null) cc.enabled = prevCcEnabled;
                    Physics.SyncTransforms();

                    PlayerStatusController status = player.Status != null ? player.Status : player.GetComponent<PlayerStatusController>();
                    if (status != null)
                    {
                        float maxHp = status.MaxHealth > 0.0f ? status.MaxHealth : 100.0f;
                        float restoredHp = !float.IsNaN(data.PlayerHealth) && !float.IsInfinity(data.PlayerHealth) && data.PlayerHealth > 0.0f
                            ? data.PlayerHealth
                            : maxHp;
                        status.SetHealth(restoredHp);
                    }

                    int maxSlot = _hub != null ? Math.Max(0, _hub.Inventory.MaxBeltSlots - 1) : 7;
                    player.SelectHotbarIndex(Mathf.Clamp(data.SelectedHotbarSlot, 0, maxSlot));
                }
            }

            return true;
        }

        private static SavedSpectrumDto PackSpectrum(EssenceSpectrum spec)
        {
            SavedSpectrumDto dto = new SavedSpectrumDto();
            if (spec == null) return dto;
            for (int i = 0; i < EssenceSpectrum.ChannelCount; i++)
            {
                dto.Channels[i] = spec.Get((EssenceType)i);
            }
            return dto;
        }

        private static EssenceSpectrum UnpackSpectrum(SavedSpectrumDto dto)
        {
            return dto != null && dto.Channels != null ? new EssenceSpectrum(dto.Channels) : new EssenceSpectrum();
        }
    }
}
