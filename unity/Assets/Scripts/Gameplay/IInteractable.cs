using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        Transform FocusAnchor { get; }
        void Interact(PlayerAlchemistController player);
    }
}
