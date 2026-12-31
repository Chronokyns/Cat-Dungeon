using System.Collections;
using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Glowing dungeon spring mushroom that launches Max high into the air!
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class SpringMushroom : MonoBehaviour
    {
        public float launchForce = 18.5f;

        private Vector3 _baseScale;
        private bool _animating;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryBounce(other);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryBounce(collision.collider);
        }

        private void TryBounce(Collider2D other)
        {
            if (other == null) return;
            var player = other.GetComponentInParent<MaxPlayerController>();
            if (player == null) return;

            player.BounceUp(launchForce);
            SoundManager.Instance?.PlaySfx(SfxType.SpringBounce);
            if (!_animating) StartCoroutine(BounceSquashRoutine());
        }

        private IEnumerator BounceSquashRoutine()
        {
            _animating = true;
            transform.localScale = new Vector3(_baseScale.x * 1.3f, _baseScale.y * 0.65f, _baseScale.z);
            yield return new WaitForSeconds(0.08f);
            transform.localScale = new Vector3(_baseScale.x * 0.85f, _baseScale.y * 1.25f, _baseScale.z);
            yield return new WaitForSeconds(0.1f);
            transform.localScale = _baseScale;
            _animating = false;
        }
    }
}
