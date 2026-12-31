using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Smoothly blends the scene's Global Light2D intensity and color when Max moves
    /// between torch-lit halls, dark crystal corridors, hidden chambers, and the boss sanctum.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LightingZone2D : MonoBehaviour
    {
        public string zoneBannerName;
        public float targetIntensity = 0.30f;
        public Color targetColor = new Color(0.54f, 0.64f, 0.94f, 1f);
        public float blendSpeed = 2.6f;

        private bool _bannerShown;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || other.GetComponentInParent<MaxPlayerController>() == null) return;
            var blender = FindAnyObjectByType<GlobalLightBlender2D>();
            if (blender != null)
            {
                blender.SetTarget(targetIntensity, targetColor, blendSpeed);
            }
            if (!_bannerShown && !string.IsNullOrEmpty(zoneBannerName))
            {
                _bannerShown = true;
                GameManager.Instance?.ShowBanner(zoneBannerName);
            }
        }
    }
}
