using UnityEngine;

namespace PawsAndPanic
{
    public enum CollectibleType
    {
        FishTreat,
        HeartPotion
    }

    /// <summary>
    /// Floating collectible (Golden Fish Treat or Ruby Heart) with gentle bobbing animation.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CollectibleItem : MonoBehaviour
    {
        public CollectibleType itemType = CollectibleType.FishTreat;
        public float bobAmplitude = 0.14f;
        public float bobSpeed = 3.2f;

        private Vector3 _basePos;
        private float _phase;
        private bool _collected;

        private void Start()
        {
            _basePos = transform.position;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            float y = Mathf.Sin(Time.time * bobSpeed + _phase) * bobAmplitude;
            transform.position = _basePos + new Vector3(0f, y, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected || other == null) return;
            var player = other.GetComponentInParent<MaxPlayerController>();
            if (player == null) return;

            _collected = true;
            if (itemType == CollectibleType.FishTreat)
            {
                GameManager.Instance?.AddFishTreat(1);
                SoundManager.Instance?.PlaySfx(SfxType.FishPickup);
            }
            else
            {
                GameManager.Instance?.HealPlayer(1);
                GameManager.Instance?.AddScore(100);
                SoundManager.Instance?.PlaySfx(SfxType.HeartPickup);
            }

            Destroy(gameObject);
        }
    }
}
