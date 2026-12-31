using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Non-intrusive one-time control hint trigger placed in Area 1 (The Forgotten Entrance)
    /// so players naturally learn Move, Jump, Attack, Dash, and Roll while playing.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class TutorialHintTrigger : MonoBehaviour
    {
        public string hintId;
        public string hintMessage;

        private bool _shown;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_shown || other == null || other.GetComponentInParent<MaxPlayerController>() == null) return;
            string id = string.IsNullOrEmpty(hintId) ? $"hint_{gameObject.name}" : hintId;
            if (GameManager.Instance != null && GameManager.Instance.HasSeenDialogue(id))
            {
                _shown = true;
                return;
            }

            _shown = true;
            GameManager.Instance?.MarkDialogueSeen(id);
            GameManager.Instance?.ShowBanner(hintMessage);
        }
    }
}
