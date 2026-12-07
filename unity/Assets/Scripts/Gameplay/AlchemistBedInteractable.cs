using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class AlchemistBedInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => "[E] Rest Until Dawn (Full Heal & Refresh Forest)";
        public Transform FocusAnchor => null;

        public void Interact(PlayerAlchemistController player)
        {
            if (player == null || player.Hub == null) return;

            if (player.Status != null)
            {
                player.Status.RecoverFromKnockoutAtBed();
            }

            DayNightCycleController dayNight = FindFirstObjectByType<DayNightCycleController>();
            if (dayNight != null)
            {
                dayNight.AdvanceToDawn();
            }

            player.Hub.CycleContract();
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.RestChime, 0.03f);
            GameFeelManager.Instance?.PopScale(player.transform, 1.12f, 0.16f);

            int dayNum = dayNight != null ? dayNight.DayNumber : 2;
            player.Hub.PostToast("Rested until Dawn (Day " + dayNum + ") — HP full & herbs regrown!");
            player.Hub.NotifyInventoryChanged();

            AlchemySaveSystem save = FindFirstObjectByType<AlchemySaveSystem>();
            if (save != null) save.SaveNow();
        }
    }
}
