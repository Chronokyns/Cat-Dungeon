using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Crisp floating world-space combat popup (damage numbers, CRIT!, CATNIP!, +1 HEART).
    /// </summary>
    public class FloatingDamageText : MonoBehaviour
    {
        private TextMesh _textMesh;
        private float _age;
        private float _lifetime = 0.72f;
        private Vector3 _velocity;
        private Color _baseColor;

        public static void Spawn(Vector3 worldPos, string label, Color color, float scale = 1f)
        {
            var go = new GameObject("FloatingCombatText");
            go.transform.position = worldPos + new Vector3(Random.Range(-0.22f, 0.22f), 0.35f, -0.2f);
            var ft = go.AddComponent<FloatingDamageText>();
            ft.Initialize(label, color, scale);
        }

        private void Initialize(string label, Color color, float scale)
        {
            _baseColor = color;
            _velocity = new Vector3(Random.Range(-0.6f, 0.6f), 2.6f, 0f);

            _textMesh = gameObject.AddComponent<TextMesh>();
            _textMesh.text = label;
            _textMesh.fontSize = 36;
            _textMesh.characterSize = 0.085f * scale;
            _textMesh.anchor = TextAnchor.MiddleCenter;
            _textMesh.alignment = TextAlignment.Center;
            _textMesh.fontStyle = FontStyle.Bold;
            _textMesh.color = color;

            var mr = GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingOrder = 40;
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            transform.position += _velocity * Time.deltaTime;
            _velocity.y = Mathf.MoveTowards(_velocity.y, 0.2f, Time.deltaTime * 4.2f);

            float t = Mathf.Clamp01(_age / _lifetime);
            if (_textMesh != null)
            {
                var c = _baseColor;
                c.a = t < 0.55f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.55f) / 0.45f);
                _textMesh.color = c;
            }

            if (_age >= _lifetime) Destroy(gameObject);
        }
    }
}
