using System.Collections.Generic;
using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Short-lived melee hitbox for Max's Paw Swipe.
    /// Damages enemies (upgradable via Sharp Claw Charm & Catnip Frenzy with Catnip Daze!)
    /// and bats Cerberus fireballs right back at him.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class PawSlashHitbox : MonoBehaviour
    {
        public int damage = 1;
        public SpriteRenderer slashRenderer;

        private readonly HashSet<GameObject> _hitThisSwing = new HashSet<GameObject>();
        private int _facing = 1;
        private int _activeDamage = 1;
        private DamageKind _activeKind = DamageKind.PawSwipe;
        private Vector3 _baseScale = Vector3.one;
        private bool _scaleCaptured;

        public void ActivateSlash(int facingDirection, int swingDamage = 1, bool empowered = false, bool isCatnipBoosted = false)
        {
            if (!_scaleCaptured)
            {
                _baseScale = transform.localScale;
                _scaleCaptured = true;
            }

            _facing = facingDirection >= 0 ? 1 : -1;
            _activeDamage = Mathf.Max(1, swingDamage);
            _activeKind = isCatnipBoosted ? DamageKind.CatnipSwipe : DamageKind.PawSwipe;
            _hitThisSwing.Clear();

            float scaleMult = isCatnipBoosted ? 1.42f : (empowered ? 1.26f : 1f);
            transform.localScale = _baseScale * scaleMult;

            if (slashRenderer != null)
            {
                if (isCatnipBoosted)
                    slashRenderer.color = new Color(0.55f, 1f, 0.45f, 1f);
                else if (empowered)
                    slashRenderer.color = new Color(1f, 0.85f, 0.25f, 1f);
                else
                    slashRenderer.color = Color.white;
            }

            var col = GetComponent<Collider2D>();
            if (col != null)
            {
                Collider2D[] hits = Physics2D.OverlapBoxAll(col.bounds.center, col.bounds.size, 0f);
                for (int i = 0; i < hits.Length; i++)
                {
                    ProcessHit(hits[i]);
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            ProcessHit(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            ProcessHit(other);
        }

        private void ProcessHit(Collider2D other)
        {
            if (other == null) return;
            var targetGo = other.gameObject;
            if (_hitThisSwing.Contains(targetGo)) return;

            var enemy = other.GetComponentInParent<EnemyBase>();
            if (enemy != null)
            {
                _hitThisSwing.Add(targetGo);
                enemy.TakeDamage(_activeDamage, transform.position, _facing, _activeKind);
                return;
            }

            var fireball = other.GetComponentInParent<BossProjectile>();
            if (fireball != null && !fireball.IsReflected)
            {
                _hitThisSwing.Add(targetGo);
                fireball.Reflect(_facing);
            }
        }
    }
}
