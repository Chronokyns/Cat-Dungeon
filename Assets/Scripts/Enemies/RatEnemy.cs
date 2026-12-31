using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Dungeon Rat (Small: 2 HP, Giant: 4 HP): brisk floor scurrier that lunges faster when Max gets close.
    /// Giant Rats have a chance to drop a fresh Catnip Elixir on defeat!
    /// </summary>
    public class RatEnemy : EnemyBase
    {
        [Header("Rat Behavior")]
        public float patrolSpeed = 3.4f;
        public float chaseSpeed = 5.4f;
        public float detectRange = 6.5f;

        private float _scurryBob;
        private bool _wasChasing;

        protected override void Awake()
        {
            if (maxHp < 2) maxHp = 2;
            contactDamage = 1;
            attackDamage = maxHp >= 4 ? 1 : 1;
            fishDropChance = 0.35f;
            if (maxHp >= 4 && catnipDropChance <= 0f) catnipDropChance = 0.35f;
            base.Awake();
            SetFacing(-1);
        }

        private void FixedUpdate()
        {
            if (IsDead || HurtStunTimer > 0f) return;

            var player = FindPlayer();
            bool chasing = false;
            if (player != null && !IsDazed)
            {
                float dx = player.transform.position.x - transform.position.x;
                float dy = Mathf.Abs(player.transform.position.y - transform.position.y);
                if (Mathf.Abs(dx) < detectRange && dy < 2.4f)
                {
                    chasing = true;
                    SetFacing(dx >= 0f ? 1 : -1);
                }
            }

            if (chasing && !_wasChasing)
            {
                PlayEnemyAttackCue(SfxType.EnemyAttack, 0.52f);
            }
            _wasChasing = chasing;
            IsAttackingState = chasing;

            bool blocked = HasWallAhead(0.35f) || !HasGroundAhead(0.35f);
            if (!chasing && (blocked || (transform.position.x < patrolMinX && Facing < 0) || (transform.position.x > patrolMaxX && Facing > 0)))
            {
                SetFacing(-Facing);
            }
            else if (chasing && !HasGroundAhead(0.3f))
            {
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                return;
            }

            float spd = (chasing ? chaseSpeed : patrolSpeed) * GetDazeSpeedScale();
            Rb.linearVelocity = new Vector2(Facing * spd, Rb.linearVelocity.y);

            _scurryBob += Time.fixedDeltaTime * (chasing ? 18f : 11f);
            float sy = 1f + Mathf.Sin(_scurryBob) * 0.06f;
            transform.localScale = new Vector3(Mathf.Abs(BaseScale.x) * Facing, BaseScale.y * sy, BaseScale.z);

            PlayEnemyMoveCue(chasing ? 0.36f : 0.65f, chasing ? 0.28f : 0.18f);
        }
    }
}
