using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PawsAndPanic
{
    /// <summary>
    /// Hollow Knight Crystal Peak-inspired vertical pulsing pink crystal energy beam!
    /// Cycles cleanly: Off -> Shimmer Warning Telegraph -> Active Beam -> Off.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CrystalLaserBeam : MonoBehaviour
    {
        public float offDuration = 1.85f;
        public float telegraphDuration = 0.65f;
        public float activeDuration = 1.35f;
        public float phaseOffset;
        public SpriteRenderer beamRenderer;
        public Light2D beamLight;

        private Collider2D _col;
        private Vector3 _baseScale;
        private float _timer;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            if (beamRenderer == null) beamRenderer = GetComponent<SpriteRenderer>();
            _baseScale = transform.localScale;
            _timer = phaseOffset;
        }

        private void Update()
        {
            float cycle = offDuration + telegraphDuration + activeDuration;
            _timer = (_timer + Time.deltaTime) % cycle;

            if (_timer < offDuration)
            {
                if (_col != null) _col.enabled = false;
                if (beamRenderer != null) beamRenderer.color = new Color(1f, 0.72f, 0.96f, 0f);
                if (beamLight != null) beamLight.intensity = 0.2f;
            }
            else if (_timer < offDuration + telegraphDuration)
            {
                if (_col != null) _col.enabled = false;
                float pulse = 0.35f + 0.30f * Mathf.Sin(Time.time * 36f);
                transform.localScale = new Vector3(_baseScale.x * 0.22f, _baseScale.y, _baseScale.z);
                if (beamRenderer != null) beamRenderer.color = new Color(1f, 0.75f, 0.98f, pulse);
                if (beamLight != null) beamLight.intensity = 0.9f;
            }
            else
            {
                if (_col != null) _col.enabled = true;
                float shimmer = 0.92f + 0.14f * Mathf.Sin(Time.time * 42f);
                transform.localScale = new Vector3(_baseScale.x * shimmer, _baseScale.y, _baseScale.z);
                if (beamRenderer != null) beamRenderer.color = Color.white;
                if (beamLight != null) beamLight.intensity = 2.1f;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryDamage(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryDamage(other);
        }

        private void TryDamage(Collider2D other)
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
