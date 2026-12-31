using System.Collections;
using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Ancient dungeon platform that shakes when Max lands on it, crumbles away, and respawns.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CrumblingPlatform : MonoBehaviour
    {
        public float shakeDuration = 0.65f;
        public float respawnDelay = 3.2f;

        private Collider2D _col;
        private SpriteRenderer _sr;
        private Vector3 _originPos;
        private bool _triggered;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            _sr = GetComponentInChildren<SpriteRenderer>();
            _originPos = transform.position;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (_triggered) return;
            var player = collision.collider.GetComponentInParent<MaxPlayerController>();
            if (player != null && player.transform.position.y > transform.position.y)
            {
                StartCoroutine(CrumbleRoutine());
            }
        }

        private IEnumerator CrumbleRoutine()
        {
            _triggered = true;
            float elapsed = 0f;
            while (elapsed < shakeDuration)
            {
                elapsed += Time.deltaTime;
                transform.position = _originPos + (Vector3)(Random.insideUnitCircle * 0.08f);
                yield return null;
            }

            transform.position = _originPos;
            _col.enabled = false;
            if (_sr != null) _sr.enabled = false;

            yield return new WaitForSeconds(respawnDelay);

            _col.enabled = true;
            if (_sr != null) _sr.enabled = true;
            _triggered = false;
        }
    }
}
