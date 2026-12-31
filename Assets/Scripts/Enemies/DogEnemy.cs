using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Fierce Dungeon Guard Dog (5 HP): sturdy territorial hound that spots Max, barks, and dashes aggressively.
    /// High chance to drop a Catnip Elixir upon defeat!
    /// </summary>
    public class DogEnemy : EnemyBase
    {
        [Header("Guard Dog Settings")]
        public float patrolSpeed = 2.8f;
        public float dashSpeed = 7.4f;
        public float sightRange = 8.5f;

        private enum State { Patrol, BarkWindup, Dash, Recover }
        private State _state = State.Patrol;
        private float _stateTimer;

        protected override void Awake()
        {
            maxHp = 5;
            contactDamage = 1;
            attackDamage = 1;
            scoreValue = 220;
            fishDropChance = 0.55f;
            catnipDropChance = 0.45f;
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
                    if (HasWallAhead(0.5f) || !HasGroundAhead(0.45f) ||
                        (transform.position.x < patrolMinX && Facing < 0) ||
                        (transform.position.x > patrolMaxX && Facing > 0))
                    {
                        SetFacing(-Facing);
                    }
                    Rb.linearVelocity = new Vector2(Facing * patrolSpeed * dazeScale, Rb.linearVelocity.y);
                    PlayEnemyMoveCue(0.62f, 0.24f);

                    if (player != null && !IsDazed)
                    {
                        float dx = player.transform.position.x - transform.position.x;
                        float dy = Mathf.Abs(player.transform.position.y - transform.position.y);
                        if (Mathf.Abs(dx) < sightRange && dy < 2.6f)
                        {
                            SetFacing(dx >= 0f ? 1 : -1);
                            _state = State.BarkWindup;
                            _stateTimer = 0.42f;
                            Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                            PlayEnemyAttackCue(SfxType.DogBark, 0.72f);
                        }
                    }
                    break;

                case State.BarkWindup:
                    IsAttackingState = false;
                    _stateTimer -= Time.fixedDeltaTime;
                    float pulse = 1f + Mathf.Sin(Time.time * 32f) * 0.06f;
                    transform.localScale = new Vector3(Mathf.Abs(BaseScale.x) * Facing * pulse, BaseScale.y * (2f - pulse), BaseScale.z);
                    if (_stateTimer <= 0f)
                    {
                        SetFacing(Facing);
                        _state = State.Dash;
                        _stateTimer = 0.9f;
                        Rb.linearVelocity = new Vector2(Facing * dashSpeed * dazeScale, 4.2f);
                        PlayEnemyAttackCue(SfxType.EnemyAttack, 0.65f);
                    }
                    break;

                case State.Dash:
                    IsAttackingState = true;
                    _stateTimer -= Time.fixedDeltaTime;
                    if (HasWallAhead(0.5f) || !HasGroundAhead(0.25f) || IsDazed)
                    {
                        _state = State.Recover;
                        _stateTimer = 0.7f;
                        Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                        break;
                    }
                    Rb.linearVelocity = new Vector2(Facing * dashSpeed * dazeScale, Rb.linearVelocity.y);
                    PlayEnemyMoveCue(0.30f, 0.34f);
                    if (_stateTimer <= 0f)
                    {
                        _state = State.Recover;
                        _stateTimer = 0.7f;
                    }
                    break;

                case State.Recover:
                    IsAttackingState = false;
                    _stateTimer -= Time.fixedDeltaTime;
                    Rb.linearVelocity = new Vector2(Mathf.Lerp(Rb.linearVelocity.x, 0f, Time.fixedDeltaTime * 9f), Rb.linearVelocity.y);
                    if (_stateTimer <= 0f) _state = State.Patrol;
                    break;
            }
        }
    }
}
