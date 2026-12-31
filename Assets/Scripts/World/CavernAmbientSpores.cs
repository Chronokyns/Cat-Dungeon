using System.Collections.Generic;
using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Spawns gentle bioluminescent floating crystal dust motes across Crystal Caverns scenes
    /// to bring depth, magic, and atmosphere to the underground environment.
    /// </summary>
    public class CavernAmbientSpores : MonoBehaviour
    {
        public Sprite sporeSprite;
        public int maxSpores = 26;
        public float spawnRangeX = 14f;
        public float spawnRangeY = 7.5f;

        private class Spore
        {
            public Transform Tr;
            public SpriteRenderer Sr;
            public Vector2 Drift;
            public float Phase;
            public float BaseAlpha;
            public float Age;
            public float Life;
        }

        private readonly List<Spore> _spores = new List<Spore>();
        private Transform _cam;

        private void Start()
        {
            if (Camera.main != null) _cam = Camera.main.transform;
            for (int i = 0; i < maxSpores; i++)
            {
                SpawnSpore(true);
            }
        }

        private void Update()
        {
            if (_cam == null)
            {
                if (Camera.main == null) return;
                _cam = Camera.main.transform;
            }

            float dt = Time.deltaTime;
            for (int i = _spores.Count - 1; i >= 0; i--)
            {
                var s = _spores[i];
                if (s.Tr == null)
                {
                    _spores.RemoveAt(i);
                    continue;
                }

                s.Age += dt;
                float sway = Mathf.Sin(Time.time * 1.4f + s.Phase) * 0.35f;
                s.Tr.position += new Vector3((s.Drift.x + sway) * dt, s.Drift.y * dt, 0f);

                float fadeIn = Mathf.Clamp01(s.Age / 0.8f);
                float fadeOut = Mathf.Clamp01((s.Life - s.Age) / 0.9f);
                float twinkle = 0.72f + 0.28f * Mathf.Sin(Time.time * 3.8f + s.Phase);
                var c = s.Sr.color;
                c.a = s.BaseAlpha * fadeIn * fadeOut * twinkle;
                s.Sr.color = c;

                if (s.Age >= s.Life || Mathf.Abs(s.Tr.position.x - _cam.position.x) > spawnRangeX * 1.35f)
                {
                    ResetSpore(s, false);
                }
            }
        }

        private void SpawnSpore(bool randomAge)
        {
            if (sporeSprite == null) return;
            var go = new GameObject("CrystalSpore");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sporeSprite;
            sr.sortingOrder = 15;

            var s = new Spore { Tr = go.transform, Sr = sr };
            ResetSpore(s, randomAge);
            _spores.Add(s);
        }

        private void ResetSpore(Spore s, bool randomAge)
        {
            Vector3 center = _cam != null ? _cam.position : Vector3.zero;
            s.Tr.position = new Vector3(
                center.x + Random.Range(-spawnRangeX, spawnRangeX),
                center.y + Random.Range(-spawnRangeY, spawnRangeY),
                0f);
            float sc = Random.Range(0.14f, 0.34f);
            s.Tr.localScale = Vector3.one * sc;
            s.Drift = new Vector2(Random.Range(-0.25f, 0.35f), Random.Range(0.18f, 0.55f));
            s.Phase = Random.Range(0f, Mathf.PI * 2f);
            s.BaseAlpha = Random.Range(0.35f, 0.75f);
            s.Life = Random.Range(4.0f, 8.5f);
            s.Age = randomAge ? Random.Range(0f, s.Life * 0.8f) : 0f;

            int pick = Random.Range(0, 3);
            s.Sr.color = pick == 0
                ? new Color(0.45f, 0.96f, 1f, 0f)
                : (pick == 1 ? new Color(0.86f, 0.52f, 1f, 0f) : new Color(1f, 0.92f, 0.52f, 0f));
        }
    }
}
