using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class CauldronInteractable : MonoBehaviour, IInteractable
    {
        public Transform CameraFocusPoint;

        public string InteractionPrompt => "[E] Brew at Cauldron";
        public Transform FocusAnchor => CameraFocusPoint;

        public void Interact(PlayerAlchemistController player)
        {
            if (player == null || player.Hub == null)
            {
                return;
            }
            player.FocusOn(CameraFocusPoint, transform.position + Vector3.up * 0.75f);
            player.Hub.RequestOpenCauldron(transform);
        }
    }
}
