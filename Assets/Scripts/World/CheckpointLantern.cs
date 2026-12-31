using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Cat-eared dungeon checkpoint lantern that lights up warm gold when Max passes by.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CheckpointLantern : MonoBehaviour
    {
        public SpriteRenderer lanternRenderer;
        public Sprite unlitSprite;
        public Sprite litSprite;

        private bool _activated;

        private void Awake()
        {
            if (lanternRenderer == null) lanternRenderer = GetComponentInChildren<SpriteRenderer>();
            if (lanternRenderer != null && unlitSprite != null) lanternRenderer.sprite = unlitSprite;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_activated || other == null) return;
            var player = other.GetComponentInParent<MaxPlayerController>();
            if (player == null) return;

            _activated = true;
            if (lanternRenderer != null && litSprite != null)
            {
                lanternRenderer.sprite = litSprite;
            }
            GameManager.Instance?.SetCheckpoint(transform.position + Vector3.up * 0.5f);
            SoundManager.Instance?.PlaySfx(SfxType.Checkpoint);
        }
    }
}
