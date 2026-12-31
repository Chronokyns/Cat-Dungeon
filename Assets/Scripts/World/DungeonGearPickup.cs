using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Charming glowing dungeon equipment / item pickup for Max:
    /// Golden Cat Collar (+1 Max Heart & Speed), Sharp Claw Charm (2x Paw Swipe),
    /// Swift Scarf (faster Dash & Roll), or Catnip Elixir (press E for Power Boost!).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DungeonGearPickup : MonoBehaviour
    {
        public DungeonGearType gearType = DungeonGearType.CatnipElixir;
        public float bobAmplitude = 0.18f;
        public float bobSpeed = 3.0f;
        public SpriteRenderer auraRenderer;

        private Vector3 _basePos;
        private bool _collected;

        private void Start()
        {
            _basePos = transform.position;
        }

        private void Update()
        {
            float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.position = _basePos + new Vector3(0f, bob, 0f);

            if (auraRenderer != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 4.5f) * 0.15f;
                auraRenderer.transform.localScale = Vector3.one * (2.2f * pulse);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected || other == null) return;
            var player = other.GetComponentInParent<MaxPlayerController>();
            if (player == null) return;

            _collected = true;
            GameManager.Instance?.GrantDungeonGear(gearType);
            SoundManager.Instance?.PlaySfx(SfxType.GearPickup);
            CameraFollow2D.Instance?.TriggerShake(0.10f, 0.08f);
            Destroy(gameObject);
        }
    }
}
