using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Angry Dungeon Rooster / Chicken (3 HP): patrols, squawks (telegraph), and charges with fluttering hops!
    /// </summary>
    public class ChickenEnemy : EnemyBase
    {
        [Header("Chicken Settings")]
        public float patrolSpeed = 2.6f;
        public float chargeSpeed = 6.6f;
        public float flutterJumpForce = 5.4f;
        public float sightRange = 8.0f;

        private enum State { Patrol, Telegraph, Charge, Cooldown }
        private State _state = State.Patrol;
        private float _stateTimer;
        private float _flutterTimer;

        protected override void Awake()
        {
            maxHp = 3;
            contactDamage = 1;
            attackDamage = 1;
            scoreValue = 150;
            fishDropChance = 0.45f;
            catnipDropChance = 0.18f;
            base.Awake();
            SetFacing(-1);
        }

        private void FixedUpdate()
        {
            if (IsDead || HurtStunTimer > 0f) return;

            var player = FindPlayer();
            float dazeScale = GetDazeSpeedScale();

            switch (_state)
            {
                case State.Patrol:
                    IsAttackingState = false;
                    if (HasWallAhead() || !HasGroundAhead() ||
                        (transform.position.x < patrolMinX && Facing < 0) ||
                        (transform.position.x > patrolMaxX && Facing > 0))
                    {
                        SetFacing(-Facing);
                    }
                    Rb.linearVelocity = new Vector2(Facing * patrolSpeed * dazeScale, Rb.linearVelocity.y);
                    PlayEnemyMoveCue(0.68f, 0.20f);

                    if (player != null && !IsDazed)
                    {
                        float dx = player.transform.position.x - transform.position.x;
                        float dy = Mathf.Abs(player.transform.position.y - transform.position.y);
                        if (Mathf.Abs(dx) < sightRange && dy < 2.8f)
                        {
                            SetFacing(dx >= 0f ? 1 : -1);
                            _state = State.Telegraph;
                            _stateTimer = 0.38f;
                            Rb.linearVelocity = new Vector2(0f, 3.6f);
                            PlayEnemyAttackCue(SfxType.ChickenSquawk, 0.65f);
                        }
                    }
                    break;

                case State.Telegraph:
                    IsAttackingState = false;
                    _stateTimer -= Time.fixedDeltaTime;
                    if (spriteRenderer != null && !IsDazed)
                    {
                        spriteRenderer.color = Color.Lerp(BaseColor, new Color(1f, 0.55f, 0.35f, 1f), 0.7f);
                    }
                    if (_stateTimer <= 0f)
                    {
                        if (spriteRenderer != null && !IsDazed) spriteRenderer.color = BaseColor;
                        _state = State.Charge;
                        _stateTimer = 1.15f;
                        _flutterTimer = 0.1f;
                        PlayEnemyAttackCue(SfxType.EnemyAttack, 0.60f);
                    }
                    break;

                case State.Charge:
                    IsAttackingState = true;
                    _stateTimer -= Time.fixedDeltaTime;
                    _flutterTimer -= Time.fixedDeltaTime;

                    if (HasWallAhead(0.4f) || !HasGroundAhead(0.25f) || IsDazed)
                    {
                        _state = State.Cooldown;
                        _stateTimer = 0.65f;
                        Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                        break;
                    }

                    float vy = Rb.linearVelocity.y;
                    if (_flutterTimer <= 0f && Mathf.Abs(vy) < 0.4f)
                    {
                        vy = flutterJumpForce;
                        _flutterTimer = 0.36f;
                        PlayEnemyMoveCue(0.32f, 0.30f);
                    }
                    Rb.linearVelocity = new Vector2(Facing * chargeSpeed * dazeScale, vy);

                    if (_stateTimer <= 0f)
                    {
                        _state = State.Cooldown;
                        _stateTimer = 0.65f;
                    }
                    break;

                case State.Cooldown:
                    IsAttackingState = false;
                    _stateTimer -= Time.fixedDeltaTime;
                    Rb.linearVelocity = new Vector2(Mathf.Lerp(Rb.linearVelocity.x, 0f, Time.fixedDeltaTime * 8f), Rb.linearVelocity.y);
                    if (_stateTimer <= 0f)
                    {
                        _state = State.Patrol;
                    }
                    break;
            }
        }
    }
}
