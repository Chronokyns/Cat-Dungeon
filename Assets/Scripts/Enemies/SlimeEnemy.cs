using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Cute Pink Slime: rhythmic bouncy patrol along dungeon floors.
    /// 2 HP, 1 damage, easy starter enemy to teach combat & head-stomps.
    /// </summary>
    public class SlimeEnemy : EnemyBase
    {
        [Header("Slime Hop Settings")]
        public float hopInterval = 1.25f;
        public float hopHorizontalSpeed = 2.6f;
        public float hopVerticalForce = 6.2f;

        private float _hopTimer;

        protected override void Awake()
        {
            maxHp = 2;
            contactDamage = 1;
            attackDamage = 1;
            scoreValue = 75;
            fishDropChance = 0.30f;
            base.Awake();
            _hopTimer = Random.Range(0.2f, hopInterval);
            SetFacing(-1);
        }

        protected override void Update()
        {
            base.Update();
            if (IsDead || HurtStunTimer > 0f) return;

            bool nearGround = Mathf.Abs(Rb.linearVelocity.y) < 0.25f;
            if (nearGround)
            {
                Rb.linearVelocity = new Vector2(Mathf.Lerp(Rb.linearVelocity.x, 0f, Time.deltaTime * 8f), Rb.linearVelocity.y);
                _hopTimer -= Time.deltaTime * GetDazeSpeedScale();

                // Anticipation squash right before hop
                float squash = _hopTimer < 0.25f ? 0.82f : 1f;
                transform.localScale = new Vector3(
                    Mathf.Abs(BaseScale.x) * Facing * (2f - squash),
                    BaseScale.y * squash,
                    BaseScale.z);

                if (_hopTimer <= 0f)
                {
                    if (HasWallAhead() || !HasGroundAhead() || transform.position.x < patrolMinX || transform.position.x > patrolMaxX)
                    {
                        SetFacing(-Facing);
                    }
                    float scale = GetDazeSpeedScale();
                    Rb.linearVelocity = new Vector2(Facing * hopHorizontalSpeed * scale, hopVerticalForce);
                    PlayEnemyMoveCue(0.75f, 0.26f);
                    _hopTimer = hopInterval;
                }
            }
            else
            {
                transform.localScale = new Vector3(Mathf.Abs(BaseScale.x) * Facing * 0.9f, BaseScale.y * 1.12f, BaseScale.z);
            }
        }
    }
}
