using System.Collections;
using UnityEngine;

namespace PawsAndPanic
{
    public enum DamageKind
    {
        PawSwipe,
        CatnipSwipe,
        Stomp,
        ReflectedFireball
    }

    /// <summary>
    /// Base class for all PAWS & PANIC enemies (Slime, Rat, Chicken, Dog, and Cerberus).
    /// Handles structured HP & damage logic, armor/crit/Catnip daze modifiers, world-space health bars,
    /// floating damage popups, proximity-attenuated movement/attack SFX, and combat loot drops.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public abstract class EnemyBase : MonoBehaviour
    {
        [Header("Base Enemy Stats")]
        public int maxHp = 2;
        public int contactDamage = 1;
        public int attackDamage = 1;
        public int defense = 0;
        public int scoreValue = 100;
        public bool canBeStomped = true;
        public bool showHealthBar = true;
        public float knockbackForce = 4.5f;
        public float hitInvulnDuration = 0.12f;
        public float patrolMinX = -999f;
        public float patrolMaxX = 999f;

        [Header("Loot Drops")]
        [Range(0f, 1f)] public float fishDropChance = 0.35f;
        [Range(0f, 1f)] public float catnipDropChance = 0.0f;

        [Header("Visuals")]
        public SpriteRenderer spriteRenderer;

        public int CurrentHp { get; protected set; }
        public bool IsDead { get; protected set; }
        public bool IsDazed => DazeTimer > 0f;
        public bool IsAttackingState { get; protected set; }

        protected Rigidbody2D Rb;
        protected Collider2D Col;
        protected int Facing = -1;
        protected float HurtStunTimer;
        protected float HitInvulnTimer;
        protected float DazeTimer;
        protected Vector3 BaseScale;
        protected Color BaseColor = Color.white;
        protected EnemyHealthBar HealthBar;

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            Col = GetComponent<Collider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            CurrentHp = Mathf.Max(1, maxHp);
            BaseScale = transform.localScale;
            if (spriteRenderer != null) BaseColor = spriteRenderer.color;

            if (showHealthBar && Col != null)
            {
                float topOffset = Col.bounds.extents.y + 0.42f;
                float barWidth = Mathf.Clamp(Col.bounds.size.x * 0.95f, 0.85f, 1.45f);
                HealthBar = EnemyHealthBar.AttachTo(transform, new Vector3(0f, topOffset, 0f), barWidth);
            }
        }

        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            if (HurtStunTimer > 0f) HurtStunTimer -= dt;
            if (HitInvulnTimer > 0f) HitInvulnTimer -= dt;

            if (DazeTimer > 0f)
            {
                DazeTimer = Mathf.Max(0f, DazeTimer - dt);
                if (spriteRenderer != null && !IsDead)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 14f);
                    spriteRenderer.color = Color.Lerp(BaseColor, new Color(0.55f, 1f, 0.65f, 1f), 0.45f + pulse * 0.25f);
                }
                if (DazeTimer <= 0f && spriteRenderer != null && !IsDead)
                {
                    spriteRenderer.color = BaseColor;
                    HealthBar?.UpdateHealth(CurrentHp, maxHp, false);
                }
            }
        }

        protected float GetDazeSpeedScale() => IsDazed ? 0.45f : 1f;

        protected void SetFacing(int dir)
        {
            Facing = dir >= 0 ? 1 : -1;
            transform.localScale = new Vector3(Mathf.Abs(BaseScale.x) * Facing, BaseScale.y, BaseScale.z);
        }

        protected bool HasWallAhead(float distance = 0.45f)
        {
            Vector2 origin = new Vector2(Col.bounds.center.x, Col.bounds.center.y);
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.right * Facing, Col.bounds.extents.x + distance);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i].collider;
                if (h == null || h.isTrigger || h.transform.IsChildOf(transform)) continue;
                if (h.GetComponentInParent<MaxPlayerController>() != null) continue;
                if (h.GetComponentInParent<EnemyBase>() != null) continue;
                return true;
            }
            return false;
        }

        protected bool HasGroundAhead(float forwardOffset = 0.45f, float downDistance = 0.9f)
        {
            Vector2 origin = new Vector2(Col.bounds.center.x + Facing * (Col.bounds.extents.x + forwardOffset), Col.bounds.min.y + 0.15f);
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, downDistance);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i].collider;
                if (h == null || h.isTrigger || h.transform.IsChildOf(transform)) continue;
                if (h.GetComponentInParent<MaxPlayerController>() != null) continue;
                if (h.GetComponentInParent<EnemyBase>() != null) continue;
                return true;
            }
            return false;
        }

        protected MaxPlayerController FindPlayer()
        {
            return FindAnyObjectByType<MaxPlayerController>();
        }

        protected void PlayEnemyMoveCue(float minInterval = 0.55f, float baseVolume = 0.28f)
        {
            var player = FindPlayer();
            if (player == null) return;
            float dist = Vector2.Distance(transform.position, player.transform.position);
            if (dist > 11.5f) return;
            float atten = Mathf.Clamp01(1f - dist / 11.5f);
            SoundManager.Instance?.PlaySfxThrottled(SfxType.EnemyMove, minInterval, baseVolume * atten, 0.14f);
        }

        protected void PlayEnemyAttackCue(SfxType sfx = SfxType.EnemyAttack, float baseVolume = 0.72f)
        {
            var player = FindPlayer();
            if (player == null) return;
            float dist = Vector2.Distance(transform.position, player.transform.position);
            if (dist > 15f) return;
            float atten = Mathf.Clamp01(1f - dist / 15f);
            SoundManager.Instance?.PlaySfx(sfx, baseVolume * Mathf.Max(0.35f, atten), 0.08f);
        }

        public void TakeDamage(int amount, Vector2 sourcePos, int pushDir = 0)
        {
            TakeDamage(amount, sourcePos, pushDir, DamageKind.PawSwipe);
        }

        public virtual void TakeDamage(int rawAmount, Vector2 sourcePos, int pushDir, DamageKind kind)
        {
            if (IsDead || HitInvulnTimer > 0f) return;
            HitInvulnTimer = hitInvulnDuration;

            // Compute final damage with armor & Catnip / Fireball multipliers
            int finalDamage = Mathf.Abs(rawAmount);
            if (kind == DamageKind.ReflectedFireball)
            {
                finalDamage = Mathf.Max(finalDamage, 3);
            }
            else if (kind == DamageKind.CatnipSwipe)
            {
                // Catnip claws pierce defense and apply a 1.8s Catnip Daze!
                DazeTimer = Mathf.Max(DazeTimer, 1.8f);
            }
            else
            {
                finalDamage = Mathf.Max(1, finalDamage - defense);
            }

            CurrentHp = Mathf.Max(0, CurrentHp - finalDamage);
            HealthBar?.UpdateHealth(CurrentHp, maxHp, IsDazed);

            SoundManager.Instance?.PlaySfx(SfxType.EnemyHit, kind == DamageKind.CatnipSwipe ? 1.05f : 0.85f);
            CameraFollow2D.Instance?.TriggerShake(kind == DamageKind.CatnipSwipe ? 0.12f : 0.08f, 0.10f);

            // Floating world-space damage popup
            Vector3 popPos = Col != null
                ? new Vector3(Col.bounds.center.x, Col.bounds.max.y + 0.1f, 0f)
                : transform.position + Vector3.up * 0.7f;
            if (kind == DamageKind.CatnipSwipe)
            {
                FloatingDamageText.Spawn(popPos, $"-{finalDamage} CATNIP!", new Color(0.55f, 1f, 0.45f, 1f), 1.15f);
            }
            else if (kind == DamageKind.ReflectedFireball)
            {
                FloatingDamageText.Spawn(popPos, $"-{finalDamage} COUNTER!", new Color(1f, 0.78f, 0.22f, 1f), 1.25f);
            }
            else if (finalDamage >= 2)
            {
                FloatingDamageText.Spawn(popPos, $"-{finalDamage}!", new Color(1f, 0.88f, 0.30f, 1f), 1.05f);
            }
            else
            {
                FloatingDamageText.Spawn(popPos, $"-{finalDamage}", Color.white, 0.92f);
            }

            int dir = pushDir != 0 ? pushDir : (transform.position.x >= sourcePos.x ? 1 : -1);
            if (knockbackForce > 0.01f && Rb != null)
            {
                HurtStunTimer = kind == DamageKind.CatnipSwipe ? 0.26f : 0.18f;
                float kbMult = kind == DamageKind.CatnipSwipe ? 1.25f : 1f;
                Rb.linearVelocity = new Vector2(dir * knockbackForce * kbMult, Mathf.Max(Rb.linearVelocity.y, 3.2f));
            }

            StartCoroutine(HitFlashRoutine());

            if (CurrentHp <= 0)
            {
                Die();
            }
        }

        protected virtual void Die()
        {
            if (IsDead) return;
            IsDead = true;
            GameManager.Instance?.AddScore(scoreValue);
            SoundManager.Instance?.PlaySfx(SfxType.EnemyDefeat);
            TryGrantLootDrop();
            SpawnDefeatBurst();
            Destroy(gameObject);
        }

        protected virtual void TryGrantLootDrop()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            // Sturdy enemies can drop a fresh Catnip Elixir if Max isn't already full!
            if (catnipDropChance > 0f && gm.CatnipElixirCount < GameManager.MaxCatnipElixirs && Random.value <= catnipDropChance)
            {
                gm.GrantDungeonGear(DungeonGearType.CatnipElixir);
                FloatingDamageText.Spawn(transform.position + Vector3.up * 0.6f, "+1 CATNIP!", new Color(0.50f, 1f, 0.55f, 1f), 1.1f);
                return;
            }

            // Bonus fish snack reward on defeat
            if (fishDropChance > 0f && Random.value <= fishDropChance)
            {
                gm.AddFishTreat(1);
                SoundManager.Instance?.PlaySfx(SfxType.FishPickup, 0.65f);
                FloatingDamageText.Spawn(transform.position + Vector3.up * 0.6f, "+1 FISH", new Color(1f, 0.90f, 0.35f, 1f), 0.95f);
            }
        }

        protected void SpawnDefeatBurst()
        {
            for (int i = 0; i < 6; i++)
            {
                var puff = new GameObject("DefeatPuff");
                puff.transform.position = transform.position + (Vector3)Random.insideUnitCircle * 0.35f;
                var sr = puff.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 25;
                sr.color = new Color(1f, 0.92f, 0.65f, 0.9f);
                if (spriteRenderer != null) sr.sprite = spriteRenderer.sprite;
                puff.transform.localScale = Vector3.one * 0.22f;
                var mover = puff.AddComponent<SimpleBurstParticle>();
                mover.velocity = Random.insideUnitCircle.normalized * Random.Range(2.5f, 5.5f) + Vector2.up * 2f;
                mover.lifetime = 0.35f;
            }
        }

        protected virtual void OnCollisionEnter2D(Collision2D collision)
        {
            HandlePlayerContact(collision.collider);
        }

        protected virtual void OnCollisionStay2D(Collision2D collision)
        {
            HandlePlayerContact(collision.collider);
        }

        protected virtual void HandlePlayerContact(Collider2D other)
        {
            if (IsDead || other == null) return;
            var player = other.GetComponentInParent<MaxPlayerController>();
            if (player == null) return;

            var playerRb = player.GetComponent<Rigidbody2D>();
            bool playerFalling = playerRb != null && playerRb.linearVelocity.y <= 0.4f;
            bool playerAbove = player.transform.position.y > Col.bounds.center.y + Col.bounds.extents.y * 0.25f;

            if (canBeStomped && playerFalling && playerAbove)
            {
                player.BounceUp();
                int stompDmg = player.IsCatnipActive ? 2 : 1;
                TakeDamage(stompDmg, player.transform.position, 0, player.IsCatnipActive ? DamageKind.CatnipSwipe : DamageKind.Stomp);
            }
            else if (!player.IsInvulnerable)
            {
                int dealt = IsAttackingState ? Mathf.Max(contactDamage, attackDamage) : contactDamage;
                player.TakeDamage(dealt, transform.position);
            }
        }

        private IEnumerator HitFlashRoutine()
        {
            if (spriteRenderer == null) yield break;
            spriteRenderer.color = new Color(1f, 0.38f, 0.38f, 1f);
            yield return new WaitForSeconds(0.11f);
            if (spriteRenderer != null && !IsDead && !IsDazed) spriteRenderer.color = BaseColor;
        }
    }

    public class SimpleBurstParticle : MonoBehaviour
    {
        public Vector2 velocity;
        public float lifetime = 0.35f;
        private float _age;
        private SpriteRenderer _sr;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            transform.position += (Vector3)(velocity * Time.deltaTime);
            velocity.y -= 9.8f * Time.deltaTime;
            float t = Mathf.Clamp01(_age / lifetime);
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.zero, Time.deltaTime * 5f);
            if (_sr != null)
            {
                var c = _sr.color;
                c.a = 1f - t;
                _sr.color = c;
            }
            if (_age >= lifetime) Destroy(gameObject);
        }
    }
}
