using System;
using System.Collections.Generic;

namespace AlchemyForest.Core
{
    public sealed class ReagentStackGroup
    {
        public SubstanceProfile Representative;
        public int FirstIndex;
        public readonly List<int> Indices = new List<int>();
        public int Count => Indices.Count;
    }

    public sealed class PlayerInventoryModel
    {
        public const int BaseBeltCapacity = 6;
        public const int ExpandedBeltCapacity = 8;

        public int Gold = 80;
        public int PickaxeTier = 1;
        public int EmptyVials = 8;
        public int ContractsCompleted;
        public readonly List<SubstanceProfile> Reagents = new List<SubstanceProfile>();
        public readonly List<BrewedPotionResult> BrewedPotions = new List<BrewedPotionResult>();
        public readonly HashSet<string> OwnedUpgrades = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public readonly HashSet<string> AppraisedHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public readonly DiscoveryJournalModel Journal = new DiscoveryJournalModel();

        public int MaxBeltSlots => HasUpgrade("Bandolier8") ? ExpandedBeltCapacity : BaseBeltCapacity;

        public void AddReagent(SubstanceProfile profile)
        {
            if (profile != null)
            {
                Reagents.Add(profile.Clone());
            }
        }

        public bool RemoveReagentAt(int index)
        {
            if (index < 0 || index >= Reagents.Count)
            {
                return false;
            }
            Reagents.RemoveAt(index);
            return true;
        }

        public bool RemoveReagentsByIndices(IEnumerable<int> indices)
        {
            if (indices == null) return false;
            List<int> sorted = new List<int>();
            HashSet<int> seen = new HashSet<int>();
            foreach (int idx in indices)
            {
                if (idx >= 0 && idx < Reagents.Count && seen.Add(idx))
                {
                    sorted.Add(idx);
                }
            }
            if (sorted.Count == 0) return false;
            sorted.Sort((a, b) => b.CompareTo(a));
            foreach (int idx in sorted)
            {
                Reagents.RemoveAt(idx);
            }
            return true;
        }

        public int RemoveReagentsByGroup(ReagentStackGroup grp, int count)
        {
            if (grp == null || grp.Indices == null || grp.Indices.Count == 0 || count <= 0)
            {
                return 0;
            }
            List<int> valid = new List<int>();
            HashSet<int> seen = new HashSet<int>();
            for (int i = 0; i < grp.Indices.Count; i++)
            {
                int idx = grp.Indices[i];
                if (idx >= 0 && idx < Reagents.Count && seen.Add(idx))
                {
                    valid.Add(idx);
                }
            }
            if (valid.Count == 0)
            {
                return 0;
            }
            valid.Sort((a, b) => b.CompareTo(a));
            int toRemove = Math.Min(count, valid.Count);
            for (int i = 0; i < toRemove; i++)
            {
                Reagents.RemoveAt(valid[i]);
            }
            return toRemove;
        }

        public static int GetReagentSellPrice(SubstanceProfile profile)
        {
            if (profile == null)
            {
                return 0;
            }
            string id = profile.Id ?? string.Empty;
            HashSet<string> tags = profile.Tags;

            int basePrice = 6;
            if (string.Equals(id, "RoughDiamond", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "MoonQuartz", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "Moondew", StringComparison.OrdinalIgnoreCase)
                || (tags != null && (tags.Contains("RoughDiamond") || tags.Contains("HarmonicPrism") || tags.Contains("Moondew"))))
            {
                basePrice = 16;
            }
            else if (tags != null && (tags.Contains("MonsterLoot") || tags.Contains("Ore")))
            {
                basePrice = 10;
            }

            int processSteps = profile.ProcessHistory != null ? profile.ProcessHistory.Count : 0;
            int processBonus = Math.Min(8, processSteps * 4);
            float coh01 = SubstanceProfile.Clamp(profile.Coherence, 0.0f, 100.0f) / 100.0f;
            int purityBonus = (int)Math.Round(coh01 * 4.0f);

            return Math.Max(4, basePrice + processBonus + purityBonus);
        }

        public List<int> GetSolventIndices()
        {
            List<int> list = new List<int>();
            for (int i = 0; i < Reagents.Count; i++)
            {
                SubstanceProfile r = Reagents[i];
                if (r != null && r.Tags != null && r.Tags.Contains("Solvent"))
                {
                    list.Add(i);
                }
            }
            return list;
        }

        public int CountById(string id)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            int count = 0;
            for (int i = 0; i < Reagents.Count; i++)
            {
                if (string.Equals(Reagents[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    count++;
                }
            }
            return count;
        }

        public bool TryConsumeEmptyVial()
        {
            if (EmptyVials <= 0)
            {
                return false;
            }
            EmptyVials--;
            return true;
        }

        public void AddPotion(BrewedPotionResult potion)
        {
            AddPotion(potion, null);
        }

        public void AddPotion(BrewedPotionResult potion, CauldronSession session)
        {
            if (potion != null)
            {
                BrewedPotions.Add(potion);
                Journal.RecordBrew(potion, session);
            }
        }

        public bool SwapPotions(int indexA, int indexB)
        {
            if (indexA < 0 || indexA >= BrewedPotions.Count || indexB < 0 || indexB >= BrewedPotions.Count || indexA == indexB)
            {
                return false;
            }
            BrewedPotionResult temp = BrewedPotions[indexA];
            BrewedPotions[indexA] = BrewedPotions[indexB];
            BrewedPotions[indexB] = temp;
            return true;
        }

        public bool DiscardPotionAt(int index)
        {
            if (index < 0 || index >= BrewedPotions.Count)
            {
                return false;
            }
            BrewedPotions.RemoveAt(index);
            return true;
        }

        public BrewedPotionResult ConsumePotionAt(int index)
        {
            if (index < 0 || index >= BrewedPotions.Count)
            {
                return null;
            }
            BrewedPotionResult item = BrewedPotions[index];
            BrewedPotions.RemoveAt(index);
            return item;
        }

        public void AddGold(int amount)
        {
            if (amount > 0)
            {
                Gold += amount;
            }
        }

        public bool TrySpendGold(int amount)
        {
            if (amount < 0 || Gold < amount)
            {
                return false;
            }
            Gold -= amount;
            return true;
        }

        public bool HasUpgrade(string upgradeId)
        {
            return !string.IsNullOrEmpty(upgradeId) && OwnedUpgrades.Contains(upgradeId);
        }

        public void AddUpgrade(string upgradeId)
        {
            if (!string.IsNullOrEmpty(upgradeId))
            {
                OwnedUpgrades.Add(upgradeId);
            }
        }

        public static bool IsIntrinsicSolventId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            return string.Equals(id, "PureWater", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "MuddyWater", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "WolfBlood", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "ForestOil", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "Spirit", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "Moondew", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "pure_water", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "muddy_water", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "wolf_blood", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "spring_water", StringComparison.OrdinalIgnoreCase);
        }

        public void SanitizeCorruptedSolventTags()
        {
            for (int i = 0; i < Reagents.Count; i++)
            {
                SubstanceProfile sub = Reagents[i];
                if (sub == null || sub.Tags == null || !sub.Tags.Contains("Solvent")) continue;
                if (IsIntrinsicSolventId(sub.Id)) continue;
                if (sub.ProcessHistory != null && sub.ProcessHistory.Exists(h => !string.IsNullOrEmpty(h) && h.StartsWith("Ablution(", StringComparison.Ordinal)))
                {
                    sub.Tags.Remove("Solvent");
                }
            }
        }

        public List<ReagentStackGroup> BuildStackedGroups(bool? requireSolvent = null, bool? requireProcessed = null, ICollection<int> excludedIndices = null)
        {
            List<ReagentStackGroup> groups = new List<ReagentStackGroup>();
            Dictionary<string, ReagentStackGroup> lookup = new Dictionary<string, ReagentStackGroup>(StringComparer.Ordinal);
            for (int i = 0; i < Reagents.Count; i++)
            {
                if (excludedIndices != null && excludedIndices.Contains(i)) continue;
                SubstanceProfile sub = Reagents[i];
                if (sub == null) continue;
                bool isProc = sub.ProcessHistory != null && sub.ProcessHistory.Count > 0;
                bool isSol = sub.Tags != null && sub.Tags.Contains("Solvent");
                if (requireSolvent.HasValue && isSol != requireSolvent.Value) continue;
                if (requireProcessed.HasValue && isProc != requireProcessed.Value) continue;

                string hist = isProc ? string.Join(">", sub.ProcessHistory) : string.Empty;
                int cohKey = (isSol && !isProc) ? 0 : (isProc ? (int)(Math.Round(sub.Coherence / 5.0) * 5) : (int)Math.Round(sub.Coherence));
                int entKey = (isSol && !isProc) ? 0 : (isProc ? (int)(Math.Round(sub.Entropy / 5.0) * 5) : (int)Math.Round(sub.Entropy));
                int phKey = (isSol && !isProc) ? 0 : (isProc ? (int)(Math.Round(sub.PhaseAngle / 15.0) * 15) : (int)Math.Round(sub.PhaseAngle));
                string key = string.Format(
                    "{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                    sub.Id ?? string.Empty,
                    sub.DisplayName ?? string.Empty,
                    (int)sub.PreferredForm,
                    cohKey,
                    entKey,
                    phKey,
                    hist
                );
                if (!lookup.TryGetValue(key, out ReagentStackGroup grp))
                {
                    grp = new ReagentStackGroup
                    {
                        Representative = sub,
                        FirstIndex = i
                    };
                    lookup[key] = grp;
                    groups.Add(grp);
                }
                grp.Indices.Add(i);
            }
            return groups;
        }
    }
}
