using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Displays an optional contextual interaction prompt on the HUD when Max approaches
    /// a chest, portal, shrine, or dungeon feature.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class InteractionPromptZone : MonoBehaviour
    {
        public string promptText = "INTERACT";

        private bool _active;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || other.GetComponentInParent<MaxPlayerController>() == null) return;
            _active = true;
            GameManager.Instance?.SetInteractionPrompt(promptText);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!_active || other == null || other.GetComponentInParent<MaxPlayerController>() == null) return;
            _active = false;
            GameManager.Instance?.ClearInteractionPrompt(promptText);
        }

        private void OnDisable()
        {
            if (_active)
            {
                _active = false;
                GameManager.Instance?.ClearInteractionPrompt(promptText);
            }
        }
    }
}
