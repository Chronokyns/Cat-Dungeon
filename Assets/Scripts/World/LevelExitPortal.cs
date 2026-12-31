using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Glowing ancient portal leading either to the next dungeon stage or back Home!
    /// Plays PortalActivate SFX and triggers smooth level transitions.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LevelExitPortal : MonoBehaviour
    {
        public bool isFinalHomePortal;

        private bool _triggered;
        private Vector3 _baseScale;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            float pulse = 1f + Mathf.Sin(Time.time * 3.5f) * 0.04f;
            transform.localScale = _baseScale * pulse;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered || other == null) return;
            var player = other.GetComponentInParent<MaxPlayerController>();
            if (player == null) return;

            _triggered = true;
            SoundManager.Instance?.PlaySfx(SfxType.PortalActivate);

            if (isFinalHomePortal)
            {
                GameManager.Instance?.TriggerVictory();
            }
            else
            {
                GameManager.Instance?.LoadNextLevelOrVictory();
            }
        }
    }
}
