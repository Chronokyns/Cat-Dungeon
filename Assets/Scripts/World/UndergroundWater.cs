using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Shimmering underground dungeon water pool beneath stone bridges & chasms.
    /// Gently animates and acts as a fair water hazard (1 damage + bounce out) since cats hate getting wet!
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class UndergroundWater : MonoBehaviour
    {
        public float waveSpeed = 2.4f;
        public float waveHeight = 0.05f;
        public bool damagesPlayer = true;

        private Vector3 _basePos;

        private void Start()
        {
            _basePos = transform.position;
        }

        private void Update()
        {
            float dy = Mathf.Sin(Time.time * waveSpeed) * waveHeight;
            transform.position = _basePos + new Vector3(0f, dy, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!damagesPlayer || other == null) return;
            var player = other.GetComponentInParent<MaxPlayerController>();
            if (player != null)
            {
                player.TakeDamage(1, transform.position);
                player.BounceUp(13.5f); // Max leaps right out of the cold water!
            }
        }
    }
}
