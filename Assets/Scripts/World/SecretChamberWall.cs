using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Secret dungeon wall hiding a subterranean hidden chamber!
    /// Smoothly fades open when Max walks or rolls inside, playing DoorUnlock chime & revealing hidden treasures.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class SecretChamberWall : MonoBehaviour
    {
        public SpriteRenderer wallRenderer;
        public string discoveryMessage = "HIDDEN CHAMBER DISCOVERED!";

        private bool _playerInside;
        private bool _discovered;

        private void Awake()
        {
            if (wallRenderer == null) wallRenderer = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            if (wallRenderer == null) return;
            float targetAlpha = _playerInside ? 0.14f : (_discovered ? 0.32f : 1f);
            var c = wallRenderer.color;
            c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 7f);
            wallRenderer.color = c;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || other.GetComponentInParent<MaxPlayerController>() == null) return;
            _playerInside = true;
            if (!_discovered)
            {
                _discovered = true;
                SoundManager.Instance?.PlaySfx(SfxType.DoorUnlock);
                GameManager.Instance?.AddScore(200);
                GameManager.Instance?.ShowBanner(discoveryMessage);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other == null || other.GetComponentInParent<MaxPlayerController>() == null) return;
            _playerInside = false;
        }
    }
}
