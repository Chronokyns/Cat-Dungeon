using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Dungeon floor spikes or lava trap that damages Max on contact.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class HazardSpike : MonoBehaviour
    {
        public int damage = 1;

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryHurt(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryHurt(other);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryHurt(collision.collider);
        }

        private void TryHurt(Collider2D other)
        {
            if (other == null) return;
            var player = other.GetComponentInParent<MaxPlayerController>();
            if (player != null && !player.IsInvulnerable)
            {
                player.TakeDamage(damage, transform.position);
            }
        }
    }
}
