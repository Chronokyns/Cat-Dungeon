using System.Collections.Generic;
using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Spawns serene fluttering azure Lifeblood-style glowing butterflies around a cavern sanctuary
    /// (inspired by Hollow Knight's Joni's Repose!).
    /// </summary>
    public class CavernButterfly : MonoBehaviour
    {
        public Sprite butterflySprite;
        public int butterflyCount = 14;
        public Vector2 areaHalfSize = new Vector2(12f, 5.5f);

        private class Flier
        {
            public Transform Tr;
            public SpriteRenderer Sr;
            public Vector3 Anchor;
            public float BaseScale;
            public float Phase;
            public float Speed;
            public float FlapSpeed;
        }

        private readonly List<Flier> _fliers = new List<Flier>();

        private void Start()
        {
            if (butterflySprite == null) return;
            for (int i = 0; i < butterflyCount; i++)
            {
                var go = new GameObject($"AzureButterfly_{i}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = butterflySprite;
                bool foreground = (i % 4 == 0);
                sr.sortingOrder = foreground ? 19 : -4;
                sr.color = foreground
                    ? new Color(0.68f, 0.94f, 1f, 0.72f)
                    : new Color(0.56f, 0.88f, 1f, 0.88f);

                float sc = foreground ? Random.Range(0.75f, 1.15f) : Random.Range(0.32f, 0.65f);
                Vector3 anchor = transform.position + new Vector3(
                    Random.Range(-areaHalfSize.x, areaHalfSize.x),
                    Random.Range(-areaHalfSize.y, areaHalfSize.y),
                    0f);
                go.transform.position = anchor;
                go.transform.localScale = Vector3.one * sc;

                _fliers.Add(new Flier
                {
                    Tr = go.transform,
                    Sr = sr,
                    Anchor = anchor,
                    BaseScale = sc,
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    Speed = Random.Range(0.7f, 1.5f),
                    FlapSpeed = Random.Range(8f, 14f)
                });
            }
        }

        private void Update()
        {
            float t = Time.time;
            for (int i = 0; i < _fliers.Count; i++)
            {
                var f = _fliers[i];
                if (f.Tr == null) continue;
                float ox = Mathf.Sin(t * f.Speed + f.Phase) * 1.4f;
                float oy = Mathf.Cos(t * f.Speed * 1.3f + f.Phase) * 0.85f;
                f.Tr.position = f.Anchor + new Vector3(ox, oy, 0f);

                // Wing flap width oscillation
                float flap = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * f.FlapSpeed + f.Phase));
                f.Tr.localScale = new Vector3(f.BaseScale * flap, f.BaseScale, 1f);
            }
        }
    }
}
