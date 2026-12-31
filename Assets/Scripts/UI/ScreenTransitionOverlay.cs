using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PawsAndPanic
{
    /// <summary>
    /// Persistent smooth screen fade & area title transition overlay for level transitions.
    /// Automatically created by GameManager and survives across scene loads.
    /// </summary>
    public class ScreenTransitionOverlay : MonoBehaviour
    {
        public static ScreenTransitionOverlay Instance { get; private set; }

        private Canvas _canvas;
        private Image _curtain;
        private Text _titleText;
        private Text _subtitleText;
        private bool _isTransitioning;

        public bool IsTransitioning => _isTransitioning;

        public static ScreenTransitionOverlay EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("ScreenTransitionOverlay");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ScreenTransitionOverlay>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildOverlayUI();
        }

        private void BuildOverlayUI()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 999;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            var curtainGo = new GameObject("FadeCurtain");
            curtainGo.transform.SetParent(transform, false);
            _curtain = curtainGo.AddComponent<Image>();
            _curtain.color = new Color(0.03f, 0.03f, 0.07f, 0f);
            _curtain.raycastTarget = false;
            var crt = _curtain.rectTransform;
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.one;
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var titleGo = new GameObject("TransitionTitle");
            titleGo.transform.SetParent(curtainGo.transform, false);
            _titleText = titleGo.AddComponent<Text>();
            _titleText.font = font;
            _titleText.fontSize = 38;
            _titleText.fontStyle = FontStyle.Bold;
            _titleText.alignment = TextAnchor.MiddleCenter;
            _titleText.color = new Color(1f, 0.88f, 0.36f, 0f);
            _titleText.raycastTarget = false;
            var trt = _titleText.rectTransform;
            trt.anchorMin = new Vector2(0.5f, 0.54f);
            trt.anchorMax = new Vector2(0.5f, 0.54f);
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.sizeDelta = new Vector2(960f, 64f);

            var subGo = new GameObject("TransitionSubtitle");
            subGo.transform.SetParent(curtainGo.transform, false);
            _subtitleText = subGo.AddComponent<Text>();
            _subtitleText.font = font;
            _subtitleText.fontSize = 20;
            _subtitleText.fontStyle = FontStyle.Bold;
            _subtitleText.alignment = TextAnchor.MiddleCenter;
            _subtitleText.color = new Color(0.84f, 0.90f, 1f, 0f);
            _subtitleText.raycastTarget = false;
            var srt = _subtitleText.rectTransform;
            srt.anchorMin = new Vector2(0.5f, 0.45f);
            srt.anchorMax = new Vector2(0.5f, 0.45f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(820f, 40f);
        }

        public void TransitionToScene(string sceneName, string title = "", string subtitle = "", Action onMidpoint = null)
        {
            if (_isTransitioning) return;
            StartCoroutine(TransitionRoutine(sceneName, title, subtitle, onMidpoint));
        }

        private IEnumerator TransitionRoutine(string sceneName, string title, string subtitle, Action onMidpoint)
        {
            _isTransitioning = true;
            _curtain.raycastTarget = true;

            _titleText.text = title ?? string.Empty;
            _subtitleText.text = subtitle ?? string.Empty;
            bool hasText = !string.IsNullOrEmpty(title);

            // Fade Out to dark
            float t = 0f;
            const float fadeOutDur = 0.34f;
            while (t < fadeOutDur)
            {
                t += Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(t / fadeOutDur);
                SetVisualAlpha(a, hasText ? a : 0f);
                yield return null;
            }
            SetVisualAlpha(1f, hasText ? 1f : 0f);

            onMidpoint?.Invoke();
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);

            // Hold briefly so the area title card reads cleanly
            yield return new WaitForSecondsRealtime(hasText ? 0.55f : 0.12f);

            // Fade In smoothly
            t = 0f;
            const float fadeInDur = 0.42f;
            while (t < fadeInDur)
            {
                t += Time.unscaledDeltaTime;
                float a = 1f - Mathf.Clamp01(t / fadeInDur);
                SetVisualAlpha(a, hasText ? a : 0f);
                yield return null;
            }

            SetVisualAlpha(0f, 0f);
            _curtain.raycastTarget = false;
            _isTransitioning = false;
        }

        private void SetVisualAlpha(float curtainAlpha, float textAlpha)
        {
            if (_curtain != null) _curtain.color = new Color(0.03f, 0.03f, 0.07f, curtainAlpha);
            if (_titleText != null) _titleText.color = new Color(1f, 0.88f, 0.36f, textAlpha);
            if (_subtitleText != null) _subtitleText.color = new Color(0.84f, 0.90f, 1f, textAlpha);
        }
    }
}
