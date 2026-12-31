using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Hellfire Fireball launched by Cerberus.
    /// Can be jumped over or batted right back at Cerberus using Max's Paw Swipe!
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class BossProjectile : MonoBehaviour
    {
        public float speed = 8.5f;
        public float lifetime = 4.5f;
        public int damageToPlayer = 1;
        public int reflectedDamageToBoss = 3;

        public bool IsReflected { get; private set; }

        private Rigidbody2D _rb;
        private Vector2 _direction = Vector2.left;
        private float _age;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
        }

        public void Launch(Vector2 direction, float projectileSpeed)
        {
            _direction = direction.normalized;
            speed = projectileSpeed;
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            _rb.linearVelocity = _direction * speed;
        }

        public void Reflect(int facingDir)
        {
            IsReflected = true;
            _age = 0f;
            var boss = FindAnyObjectByType<CerberusBoss>();
            if (boss != null)
            {
                _direction = ((Vector2)boss.transform.position - (Vector2)transform.position).normalized;
            }
            else
            {
                _direction = new Vector2(facingDir >= 0 ? 1f : -1f, 0.1f).normalized;
            }

            speed *= 1.45f;
            _rb.linearVelocity = _direction * speed;
            var sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.color = new Color(0.45f, 0.95f, 1f, 1f); // Bright cyan-gold reflected flame!
            SoundManager.Instance?.PlaySfx(SfxType.EnemyHit);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            transform.Rotate(0f, 0f, 360f * Time.deltaTime);
            if (_age >= lifetime) Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null) return;

            if (!IsReflected)
            {
                var player = other.GetComponentInParent<MaxPlayerController>();
                if (player != null)
                {
                    if (!player.IsInvulnerable)
                    {
                        player.TakeDamage(damageToPlayer, transform.position);
                        Destroy(gameObject);
                    }
                    return;
                }
            }
            else
            {
                var boss = other.GetComponentInParent<CerberusBoss>();
                if (boss != null)
                {
                    boss.TakeDamage(reflectedDamageToBoss, transform.position, 0, DamageKind.ReflectedFireball);
                    Destroy(gameObject);
                    return;
                }
            }

            // Destroy on solid dungeon walls
            if (!other.isTrigger && other.GetComponentInParent<EnemyBase>() == null && other.GetComponentInParent<MaxPlayerController>() == null)
            {
                Destroy(gameObject);
            }
        }
    }
}
