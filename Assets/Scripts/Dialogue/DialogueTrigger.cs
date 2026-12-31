using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PawsAndPanic
{
    /// <summary>
    /// One-shot trigger that starts a Max or mini-boss conversation either at stage start
    /// or when Max walks into an encounter area.
    /// Persists as seen across deaths/restarts via GameManager so intro dialogue only plays ONCE!
    /// </summary>
    public class DialogueTrigger : MonoBehaviour
    {
        public string dialogueId;
        public bool triggerOnStart;
        public bool closeUpFocus;
        public float startDelay = 0.45f;
        public DialogueLine[] lines;

        private bool _triggered;

        private string EffectiveId => string.IsNullOrEmpty(dialogueId)
            ? $"{SceneManager.GetActiveScene().name}_{gameObject.name}"
            : dialogueId;

        private void Start()
        {
            if (GameManager.Instance != null && GameManager.Instance.HasSeenDialogue(EffectiveId))
            {
                _triggered = true;
                return;
            }

            if (triggerOnStart && !_triggered)
            {
                StartCoroutine(TriggerAfterDelay());
            }
        }

        private IEnumerator TriggerAfterDelay()
        {
            yield return new WaitForSeconds(startDelay);
            FireDialogue();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered || triggerOnStart || other == null) return;
            if (other.GetComponentInParent<MaxPlayerController>() == null) return;
            FireDialogue();
        }

        private void FireDialogue()
        {
            if (_triggered || lines == null || lines.Length == 0) return;
            if (DialogueManager.Instance == null) return;

            string id = EffectiveId;
            if (GameManager.Instance != null && GameManager.Instance.HasSeenDialogue(id))
            {
                _triggered = true;
                return;
            }

            _triggered = true;
            GameManager.Instance?.MarkDialogueSeen(id);
            DialogueManager.Instance.StartDialogue(lines, null, closeUpFocus);
        }
    }
}
