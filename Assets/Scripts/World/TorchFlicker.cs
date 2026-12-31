using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Subtle flickering warmth for decorative dungeon wall torches and glow halos.
    /// </summary>
    public class TorchFlicker : MonoBehaviour
    {
        public SpriteRenderer glowRenderer;
        public float baseAlpha = 0.28f;
        public float flickerAmount = 0.08f;
        public float flickerSpeed = 9f;

        private float _offset;

        private void Start()
        {
            _offset = Random.Range(0f, 100f);
        }

        private void Update()
        {
            if (glowRenderer == null) return;
            float n = Mathf.PerlinNoise(Time.time * flickerSpeed, _offset);
            var col = glowRenderer.color;
            col.a = Mathf.Clamp01(baseAlpha + (n - 0.5f) * 2f * flickerAmount);
            glowRenderer.color = col;
            float sc = 1f + (n - 0.5f) * 0.14f;
            glowRenderer.transform.localScale = Vector3.one * sc;
        }
    }
}
