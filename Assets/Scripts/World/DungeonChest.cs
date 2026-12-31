using System.Collections;
using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Interactive Crystal Caverns Treasure Chest!
    /// Opens when Max touches or swipes it, playing DoorUnlock + GearPickup chimes,
    /// bursting with golden Fish Treats (and optional Heart / Catnip Elixir), and sparkles.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DungeonChest : MonoBehaviour
    {
        public SpriteRenderer chestRenderer;
        public Sprite closedSprite;
        public Sprite openSprite;
        public Sprite sparkleSprite;
        public int fishReward = 3;
        public bool healsOneHeart;
        public bool grantsCatnip;

        private bool _opened;
        private Vector3 _baseScale;

        private void Awake()
        {
            if (chestRenderer == null) chestRenderer = GetComponentInChildren<SpriteRenderer>();
            if (chestRenderer != null && closedSprite != null) chestRenderer.sprite = closedSprite;
            _baseScale = transform.localScale;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_opened || other == null) return;
            if (other.GetComponentInParent<MaxPlayerController>() == null &&
                other.GetComponentInParent<PawSlashHitbox>() == null) return;

            OpenChest();
        }

        private void OpenChest()
        {
            _opened = true;
            if (chestRenderer != null && openSprite != null) chestRenderer.sprite = openSprite;

            SoundManager.Instance?.PlaySfx(SfxType.DoorUnlock);
            SoundManager.Instance?.PlaySfx(SfxType.GearPickup, 0.75f);
            CameraFollow2D.Instance?.TriggerShake(0.10f, 0.08f);

            if (fishReward > 0) GameManager.Instance?.AddFishTreat(fishReward);
            if (healsOneHeart) GameManager.Instance?.HealPlayer(1);
            if (grantsCatnip) GameManager.Instance?.GrantDungeonGear(DungeonGearType.CatnipElixir);

            string msg = grantsCatnip
                ? $"TREASURE CHEST! +{fishReward} FISH & +1 CATNIP ELIXIR!"
                : (healsOneHeart
                    ? $"TREASURE CHEST OPENED! +{fishReward} FISH TREATS & +1 HEART!"
                    : $"TREASURE CHEST OPENED! +{fishReward} FISH TREATS!");
            GameManager.Instance?.ShowBanner(msg);

            SpawnTreasureBurst();
            StartCoroutine(PopBounceRoutine());
        }

        private void SpawnTreasureBurst()
        {
            if (sparkleSprite == null) return;
            for (int i = 0; i < 8; i++)
            {
                var go = new GameObject("ChestSparkle");
                go.transform.position = transform.position + new Vector3(Random.Range(-0.4f, 0.4f), 0.25f, 0f);
                go.transform.localScale = Vector3.one * Random.Range(0.25f, 0.45f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sparkleSprite;
                sr.sortingOrder = 24;
                sr.color = (i % 3 == 0)
                    ? new Color(1f, 0.90f, 0.35f, 0.95f)
                    : (i % 3 == 1 ? new Color(0.42f, 0.96f, 1f, 0.95f) : new Color(0.88f, 0.55f, 1f, 0.95f));

                var p = go.AddComponent<SimpleBurstParticle>();
                p.velocity = new Vector2(Random.Range(-2.6f, 2.6f), Random.Range(3.2f, 6.2f));
                p.lifetime = Random.Range(0.45f, 0.72f);
            }
        }

        private IEnumerator PopBounceRoutine()
        {
            transform.localScale = new Vector3(_baseScale.x * 1.24f, _baseScale.y * 0.80f, _baseScale.z);
            yield return new WaitForSeconds(0.08f);
            transform.localScale = new Vector3(_baseScale.x * 0.92f, _baseScale.y * 1.16f, _baseScale.z);
            yield return new WaitForSeconds(0.10f);
            transform.localScale = _baseScale;
        }
    }
}
