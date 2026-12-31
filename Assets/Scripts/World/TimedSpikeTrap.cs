using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Rhythmic dungeon floor spike trap that retracts, warns briefly, and extends cleanly.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class TimedSpikeTrap : MonoBehaviour
    {
        public float hiddenDuration = 1.6f;
        public float warningDuration = 0.45f;
        public float activeDuration = 1.35f;
        public float phaseOffset;
        public SpriteRenderer spikeRenderer;

        private Collider2D _col;
        private Vector3 _upPos;
        private Vector3 _downPos;
        private float _timer;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            if (spikeRenderer == null) spikeRenderer = GetComponent<SpriteRenderer>();
            _upPos = transform.position;
            _downPos = _upPos - new Vector3(0f, 0.36f, 0f);
            _timer = phaseOffset;
        }

        private void Update()
        {
            float cycle = hiddenDuration + warningDuration + activeDuration;
            _timer = (_timer + Time.deltaTime) % cycle;

            if (_timer < hiddenDuration)
            {
                transform.position = Vector3.Lerp(transform.position, _downPos, Time.deltaTime * 14f);
                if (_col != null) _col.enabled = false;
                if (spikeRenderer != null) spikeRenderer.color = new Color(0.75f, 0.78f, 0.86f, 0.85f);
            }
            else if (_timer < hiddenDuration + warningDuration)
            {
                // Visual telegraph right before popping out!
                float jitter = Mathf.Sin(Time.time * 55f) * 0.04f;
                transform.position = _downPos + new Vector3(jitter, 0.12f, 0f);
                if (_col != null) _col.enabled = false;
                if (spikeRenderer != null) spikeRenderer.color = new Color(1f, 0.72f, 0.65f, 1f);
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, _upPos, Time.deltaTime * 22f);
                if (_col != null) _col.enabled = true;
                if (spikeRenderer != null) spikeRenderer.color = Color.white;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryHurt(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryHurt(other);
        }

        private void TryHurt(Collider2D other)
        {
            if (other == null) return;
            var player = other.GetComponentInParent<MaxPlayerController>();
            if (player != null && !player.IsInvulnerable)
            {
                player.TakeDamage(1, transform.position);
            }
        }
    }
}
