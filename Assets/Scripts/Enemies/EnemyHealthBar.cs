using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Crisp world-space enemy health bar floating above damaged dungeon enemies.
    /// Automatically created by EnemyBase so every enemy visually communicates remaining HP.
    /// </summary>
    public class EnemyHealthBar : MonoBehaviour
    {
        private SpriteRenderer _bgRenderer;
        private SpriteRenderer _fillRenderer;
        private Transform _fillTransform;
        private float _barWidth = 1.05f;
        private float _barHeight = 0.13f;
        private float _targetRatio = 1f;
        private float _displayRatio = 1f;
        private float _hideTimer;
        private bool _visible;
        private Vector3 _localOffset;

        private static Sprite _whitePixelSprite;

        public static EnemyHealthBar AttachTo(Transform parent, Vector3 localOffset, float width = 1.05f)
        {
            var go = new GameObject("EnemyHealthBar");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localOffset;

            var bar = go.AddComponent<EnemyHealthBar>();
            bar._localOffset = localOffset;
            bar._barWidth = width;
            bar.BuildVisuals();
            bar.SetVisible(false);
            return bar;
        }

        private static Sprite GetWhiteSprite()
        {
            if (_whitePixelSprite != null) return _whitePixelSprite;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var cols = new Color[] { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(cols);
            tex.Apply();
            _whitePixelSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            return _whitePixelSprite;
        }

        private void BuildVisuals()
        {
            var sp = GetWhiteSprite();

            var borderGo = new GameObject("Border");
            borderGo.transform.SetParent(transform, false);
            var borderSr = borderGo.AddComponent<SpriteRenderer>();
            borderSr.sprite = sp;
            borderSr.color = new Color(0.05f, 0.04f, 0.08f, 0.92f);
            borderSr.sortingOrder = 28;
            borderGo.transform.localScale = new Vector3(_barWidth + 0.08f, _barHeight + 0.07f, 1f);

            var bgGo = new GameObject("Bg");
            bgGo.transform.SetParent(transform, false);
            _bgRenderer = bgGo.AddComponent<SpriteRenderer>();
            _bgRenderer.sprite = sp;
            _bgRenderer.color = new Color(0.22f, 0.12f, 0.15f, 0.95f);
            _bgRenderer.sortingOrder = 29;
            bgGo.transform.localScale = new Vector3(_barWidth, _barHeight, 1f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(transform, false);
            _fillRenderer = fillGo.AddComponent<SpriteRenderer>();
            _fillRenderer.sprite = sp;
            _fillRenderer.color = new Color(0.28f, 0.92f, 0.42f, 1f);
            _fillRenderer.sortingOrder = 30;
            _fillTransform = fillGo.transform;
            UpdateFillTransform(1f);
        }

        public void UpdateHealth(int currentHp, int maxHp, bool isDazed = false)
        {
            _targetRatio = maxHp > 0 ? Mathf.Clamp01((float)currentHp / maxHp) : 0f;
            SetVisible(currentHp > 0 && currentHp < maxHp);
            _hideTimer = 4.5f;

            if (_fillRenderer != null)
            {
                if (isDazed)
                {
                    _fillRenderer.color = new Color(0.45f, 1f, 0.55f, 1f);
                }
                else if (_targetRatio > 0.55f)
                {
                    _fillRenderer.color = new Color(0.32f, 0.90f, 0.42f, 1f);
                }
                else if (_targetRatio > 0.28f)
                {
                    _fillRenderer.color = new Color(1f, 0.76f, 0.22f, 1f);
                }
                else
                {
                    _fillRenderer.color = new Color(0.96f, 0.26f, 0.26f, 1f);
                }
            }
        }

        private void LateUpdate()
        {
            // Keep bar unflipped even when enemy turns left/right!
            if (transform.parent != null)
            {
                float sx = transform.parent.localScale.x;
                float sign = sx < 0f ? -1f : 1f;
                float invX = Mathf.Abs(sx) > 0.01f ? sign / Mathf.Abs(sx) : 1f;
                float invY = Mathf.Abs(transform.parent.localScale.y) > 0.01f ? 1f / Mathf.Abs(transform.parent.localScale.y) : 1f;
                transform.localScale = new Vector3(invX, invY, 1f);
                transform.localPosition = new Vector3(_localOffset.x, _localOffset.y, 0f);
            }

            if (!_visible) return;

            _displayRatio = Mathf.MoveTowards(_displayRatio, _targetRatio, Time.deltaTime * 2.8f);
            UpdateFillTransform(_displayRatio);

            _hideTimer -= Time.deltaTime;
            if (_hideTimer <= 0f)
            {
                SetVisible(false);
            }
        }

        private void UpdateFillTransform(float ratio)
        {
            if (_fillTransform == null) return;
            float w = _barWidth * Mathf.Clamp01(ratio);
            _fillTransform.localScale = new Vector3(w, _barHeight, 1f);
            _fillTransform.localPosition = new Vector3(-(_barWidth - w) * 0.5f, 0f, 0f);
        }

        private void SetVisible(bool show)
        {
            _visible = show;
            for (int i = 0; i < transform.childCount; i++)
            {
                transform.GetChild(i).gameObject.SetActive(show);
            }
        }
    }
}
