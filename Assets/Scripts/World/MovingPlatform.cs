using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Smoothly oscillating moving stone/wood platform that carries Max horizontally & vertically.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class MovingPlatform : MonoBehaviour
    {
        public Vector2 moveOffset = new Vector2(4f, 0f);
        public float speed = 2.2f;

        private Vector3 _startPos;
        private Vector3 _lastPos;
        private float _phase;
        private Transform _rider;

        private void Start()
        {
            _startPos = transform.position;
            _lastPos = _startPos;
        }

        private void FixedUpdate()
        {
            _phase += Time.fixedDeltaTime * speed;
            float t = (Mathf.Sin(_phase) + 1f) * 0.5f;
            Vector3 nextPos = _startPos + (Vector3)(moveOffset * t);
            Vector3 delta = nextPos - _lastPos;

            transform.position = nextPos;
            if (_rider != null)
            {
                _rider.position += delta;
            }
            _lastPos = nextPos;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            var player = collision.collider.GetComponentInParent<MaxPlayerController>();
            if (player != null && player.transform.position.y > transform.position.y)
            {
                _rider = player.transform;
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            var player = collision.collider.GetComponentInParent<MaxPlayerController>();
            if (player != null && _rider == player.transform)
            {
                _rider = null;
            }
        }
    }
}
