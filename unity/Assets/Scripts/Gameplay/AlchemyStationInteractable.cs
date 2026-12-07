using AlchemyForest.Core;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class AlchemyStationInteractable : MonoBehaviour, IInteractable
    {
        public ProcessStationType StationType;
        public string StationLabel = "Station";
        public Transform CameraFocusPoint;

        private string _cachedPrompt;
        private string _cachedLabel;

        public string InteractionPrompt
        {
            get
            {
                if (_cachedPrompt == null || !string.Equals(_cachedLabel, StationLabel, System.StringComparison.Ordinal))
                {
                    _cachedLabel = StationLabel;
                    _cachedPrompt = "[E] Use " + StationLabel;
                }
                return _cachedPrompt;
            }
        }
        public Transform FocusAnchor => CameraFocusPoint;

        public void Interact(PlayerAlchemistController player)
        {
            if (player == null || player.Hub == null)
            {
                return;
            }
            player.FocusOn(CameraFocusPoint, transform.position + Vector3.up * 0.7f);
            player.Hub.RequestOpenStation(StationType, transform);
        }
    }
}
