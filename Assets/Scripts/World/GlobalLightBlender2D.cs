using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PawsAndPanic
{
    /// <summary>
    /// Attached to the scene's Global Light 2D so LightingZone2D regions transition seamlessly.
    /// Lives in its own matching .cs file so Unity serializes it cleanly into every scene.
    /// </summary>
    [RequireComponent(typeof(Light2D))]
    public class GlobalLightBlender2D : MonoBehaviour
    {
        private Light2D _light;
        private float _targetIntensity;
        private Color _targetColor;
        private float _blendSpeed = 2.5f;

        private void Awake()
        {
            _light = GetComponent<Light2D>();
            if (_light != null)
            {
                _targetIntensity = _light.intensity;
                _targetColor = _light.color;
            }
        }

        public void SetTarget(float intensity, Color color, float speed = 2.5f)
        {
            _targetIntensity = intensity;
            _targetColor = color;
            _blendSpeed = speed;
        }

        private void Update()
        {
            if (_light == null) return;
            float t = 1f - Mathf.Exp(-_blendSpeed * Time.deltaTime);
            _light.intensity = Mathf.Lerp(_light.intensity, _targetIntensity, t);
            _light.color = Color.Lerp(_light.color, _targetColor, t);
        }
    }
}
