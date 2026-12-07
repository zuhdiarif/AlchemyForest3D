using System;
using System.Collections.Generic;

namespace AlchemyForest.Core
{
    public sealed class DiscoveryEntry
    {
        public string SignatureHash;
        public string DisplayName;
        public EssenceType PrimaryEssence;
        public List<string> ProcessLog = new List<string>();
        public int BrewCount;
        public string BaseLiquidId;
        public List<string> ReagentIds = new List<string>();
        public HeatLevel Heat = HeatLevel.Boil;
        public StirMode Stir = StirMode.None;
        public DeliveryForm DeliveryForm = DeliveryForm.Drink;
        public bool IsFavorite;
    }

    public sealed class DiscoveryJournalModel
    {
        private readonly Dictionary<string, DiscoveryEntry> _entries = new Dictionary<string, DiscoveryEntry>(StringComparer.Ordinal);

        public IReadOnlyDictionary<string, DiscoveryEntry> Entries => _entries;
        public string PinnedRecipeSignature { get; set; }

        public HashSet<string> DiscoveredSignatureSet()
        {
            return new HashSet<string>(_entries.Keys, StringComparer.Ordinal);
        }

        public DiscoveryEntry GetEntry(string signatureHash)
        {
            if (string.IsNullOrEmpty(signatureHash))
            {
                return null;
            }
            return _entries.TryGetValue(signatureHash, out DiscoveryEntry entry) ? entry : null;
        }

        public bool ToggleFavorite(string signatureHash)
        {
            if (string.IsNullOrEmpty(signatureHash) || !_entries.TryGetValue(signatureHash, out DiscoveryEntry entry))
            {
                return false;
            }
            entry.IsFavorite = !entry.IsFavorite;
            return entry.IsFavorite;
        }

        public bool RecordBrew(BrewedPotionResult result)
        {
            return RecordBrew(result, null);
        }

        public bool RecordBrew(BrewedPotionResult result, CauldronSession session)
        {
            if (result == null || string.IsNullOrEmpty(result.SignatureHash))
            {
                return false;
            }
            if (_entries.TryGetValue(result.SignatureHash, out DiscoveryEntry existing))
            {
                existing.BrewCount++;
                if (existing.ReagentIds == null)
                {
                    existing.ReagentIds = new List<string>();
                }
                if (session != null)
                {
                    bool hadComposition = !string.IsNullOrEmpty(existing.BaseLiquidId) || existing.ReagentIds.Count > 0;
                    if (string.IsNullOrEmpty(existing.BaseLiquidId) && session.BaseLiquid != null && !string.IsNullOrEmpty(session.BaseLiquid.Id))
                    {
                        existing.BaseLiquidId = session.BaseLiquid.Id;
                    }
                    if (existing.ReagentIds.Count == 0 && session.Reagents != null)
                    {
                        for (int i = 0; i < session.Reagents.Count; i++)
                        {
                            SubstanceProfile r = session.Reagents[i];
                            if (r != null && !string.IsNullOrEmpty(r.Id))
                            {
                                existing.ReagentIds.Add(r.Id);
                            }
                        }
                    }
                    if (!hadComposition)
                    {
                        existing.Heat = session.Heat;
                        existing.Stir = session.Stir;
                    }
                }
                existing.DeliveryForm = result.DeliveryForm;
                return false;
            }

            string baseLiquidId = string.Empty;
            List<string> reagentIds = new List<string>();
            HeatLevel heat = HeatLevel.Boil;
            StirMode stir = StirMode.None;
            if (session != null)
            {
                if (session.BaseLiquid != null && !string.IsNullOrEmpty(session.BaseLiquid.Id))
                {
                    baseLiquidId = session.BaseLiquid.Id;
                }
                if (session.Reagents != null)
                {
                    for (int i = 0; i < session.Reagents.Count; i++)
                    {
                        SubstanceProfile r = session.Reagents[i];
                        if (r != null && !string.IsNullOrEmpty(r.Id))
                        {
                            reagentIds.Add(r.Id);
                        }
                    }
                }
                heat = session.Heat;
                stir = session.Stir;
            }

            List<EssenceChannelValue> sorted = result.FinalSpectrum != null ? result.FinalSpectrum.GetSortedChannels() : null;
            _entries[result.SignatureHash] = new DiscoveryEntry
            {
                SignatureHash = result.SignatureHash,
                DisplayName = result.DisplayName,
                PrimaryEssence = sorted != null && sorted.Count > 0 ? sorted[0].Essence : EssenceType.Aether,
                ProcessLog = result.StepSummary != null ? new List<string>(result.StepSummary) : new List<string>(),
                BrewCount = 1,
                BaseLiquidId = baseLiquidId,
                ReagentIds = reagentIds,
                Heat = heat,
                Stir = stir,
                DeliveryForm = result.DeliveryForm,
                IsFavorite = false
            };
            return true;
        }

        public void RestoreEntry(
            string signatureHash,
            string displayName,
            EssenceType primaryEssence,
            List<string> processLog,
            int brewCount,
            string baseLiquidId = "",
            List<string> reagentIds = null,
            HeatLevel heat = HeatLevel.Boil,
            StirMode stir = StirMode.None,
            DeliveryForm deliveryForm = DeliveryForm.Drink,
            bool isFavorite = false
        )
        {
            if (string.IsNullOrEmpty(signatureHash)) return;
            _entries[signatureHash] = new DiscoveryEntry
            {
                SignatureHash = signatureHash,
                DisplayName = displayName ?? signatureHash,
                PrimaryEssence = primaryEssence,
                ProcessLog = processLog != null ? new List<string>(processLog) : new List<string>(),
                BrewCount = Math.Max(1, brewCount),
                BaseLiquidId = baseLiquidId ?? string.Empty,
                ReagentIds = reagentIds != null ? new List<string>(reagentIds) : new List<string>(),
                Heat = heat,
                Stir = stir,
                DeliveryForm = deliveryForm,
                IsFavorite = isFavorite
            };
        }

        public void Clear()
        {
            _entries.Clear();
            PinnedRecipeSignature = string.Empty;
        }
    }
}
