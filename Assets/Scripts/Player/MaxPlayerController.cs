using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Responsive, charming 2D platformer controller for Max the orange tabby cat.
    /// Features coyote time, jump buffering, variable jump height, double-jump,
    /// pounce dash, invulnerable combat roll (passes through enemies), paw swipe attack,
    /// Catnip Elixir power boost, head-stomp bounce, knockback, and checkpoint recovery.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(PlayerInputHandler))]
    public class MaxPlayerController : MonoBehaviour
    {
        [Header("Movement (2-Leg Walk -> 4-Leg Run)")]
        public float walkSpeed = 4.6f;
        public float moveSpeed = 7.9f;
        public float runMomentumDelay = 0.55f;
        public float groundAccel = 56f;
        public float airAccel = 38f;
        public float jumpForce = 13.4f;
        public float doubleJumpForce = 11.6f;
        public float stompBounceForce = 12.2f;
        public float fallGravityMultiplier = 1.65f;
        public float lowJumpGravityMultiplier = 2.1f;

        [Header("Assist Timers")]
        public float coyoteTime = 0.12f;
        public float jumpBufferTime = 0.13f;

        [Header("Dash, Roll & Attack")]
        public float dashSpeed = 16.8f;
        public float dashDuration = 0.16f;
        public float dashCooldown = 0.55f;
        public float rollSpeed = 11.4f;
        public float rollDuration = 0.34f;
        public float rollCooldown = 0.50f;
        public float attackDuration = 0.18f;
        public float attackCooldown = 0.28f;
        public PawSlashHitbox pawSlashHitbox;

        [Header("Catnip Elixir Boost")]
        public float catnipDuration = 8.0f;

        [Header("Wall-Slide & Wall-Jump (Cat Claws!)")]
        public float wallSlideMaxFallSpeed = -3.0f;
        public float wallJumpForceX = 9.4f;
        public float wallJumpForceY = 13.0f;

        [Header("Ground Detection & Bounds")]
        public Transform groundCheck;
        public float groundCheckRadius = 0.24f;
        public LayerMask groundLayer = ~0;
        public float fallRespawnY = -24f;

        [Header("Combat & Feedback")]
        public float invulnerabilityDuration = 1.2f;
        public SpriteRenderer visualRenderer;
        public SpriteAnimator2D spriteAnimator;

        public bool IsGrounded { get; private set; }
        public bool IsRunningOnFourLegs { get; private set; }
        public bool IsDashing { get; private set; }
        public bool IsRolling { get; private set; }
        public bool IsAttacking { get; private set; }
        public bool IsHurt => _hurtAnimTimer > 0f;
        public bool IsCatnipActive => _catnipTimer > 0f;
        public bool HasCatnipShield => IsCatnipActive && _hasCatnipShield;
        public bool IsInvulnerable => _invulnTimer > 0f || IsDashing || IsRolling;
        public int FacingDirection { get; private set; } = 1;

        private Rigidbody2D _rb;
        private CapsuleCollider2D _capsuleCol;
        private Collider2D _col;
        private PlayerInputHandler _input;
        private Vector3 _spawnPosition;

        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _moveHoldTimer;
        private int _wallDir;
        private bool _isWallSliding;
        private float _wallJumpLockTimer;
        private bool _canDoubleJump;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private float _rollTimer;
        private float _rollCooldownTimer;
        private float _attackTimer;
        private float _attackCooldownTimer;
        private float _invulnTimer;
        private float _hurtAnimTimer;
        private float _knockbackLockTimer;
        private float _catnipTimer;
        private bool _hasCatnipShield;
        private float _catnipSparkleTimer;
        private float _lastAirVelocityY;
        private float _ghostSpawnTimer;
        private bool _wasGrounded;
        private float _baseGravityScale = 3.2f;
        private Vector2 _defaultColliderSize;
        private Vector2 _defaultColliderOffset;
        private readonly List<Collider2D> _rollIgnoredEnemies = new List<Collider2D>();

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<Collider2D>();
            _capsuleCol = GetComponent<CapsuleCollider2D>();
            _input = GetComponent<PlayerInputHandler>();
            if (visualRenderer == null) visualRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteAnimator == null) spriteAnimator = GetComponent<SpriteAnimator2D>();
            _baseGravityScale = _rb.gravityScale > 0.1f ? _rb.gravityScale : 3.2f;
            _rb.gravityScale = _baseGravityScale;
            _spawnPosition = transform.position;
            if (_capsuleCol != null)
            {
                _defaultColliderSize = _capsuleCol.size;
                _defaultColliderOffset = _capsuleCol.offset;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null && GameManager.Instance.HasCheckpoint)
            {
                transform.position = GameManager.Instance.ActiveCheckpointPosition;
            }
            if (pawSlashHitbox != null)
            {
                pawSlashHitbox.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }
            if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
            {
                return;
            }

            UpdateGroundCheck();
            UpdateTimers();
            HandleFlip();
            HandleJumpInput();
            HandleDashInput();
            HandleRollInput();
            HandleAttackInput();
            HandleUseItemInput();
            UpdateVisuals();

            if (transform.position.y < fallRespawnY)
            {
                HandlePitFall();
            }
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }
            if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
            {
                return;
            }

            if (IsDashing)
            {
                _rb.gravityScale = 0f;
                float scarfMult = (GameManager.Instance != null && GameManager.Instance.HasSwiftScarf) ? 1.15f : 1f;
                _rb.linearVelocity = new Vector2(FacingDirection * dashSpeed * scarfMult, 0f);
                return;
            }

            _rb.gravityScale = _baseGravityScale;

            if (IsRolling)
            {
                float speedBoost = GetEffectiveSpeedMultiplier();
                _rb.linearVelocity = new Vector2(FacingDirection * rollSpeed * speedBoost, _rb.linearVelocity.y);
                return;
            }

            if (_knockbackLockTimer <= 0f && _wallJumpLockTimer <= 0f)
            {
                float inputMag = Mathf.Abs(_input.MoveX);
                bool wantsWalkOnly = _input.WalkModifierHeld || (inputMag > 0.05f && inputMag < 0.65f);

                if (inputMag > 0.1f && !wantsWalkOnly)
                {
                    _moveHoldTimer += Time.fixedDeltaTime;
                }
                else
                {
                    _moveHoldTimer = 0f;
                }

                IsRunningOnFourLegs = !wantsWalkOnly && _moveHoldTimer >= runMomentumDelay;
                float baseSpd = IsRunningOnFourLegs ? moveSpeed : walkSpeed;
                float targetSpeed = _input.MoveX * baseSpd * GetEffectiveSpeedMultiplier();
                float accel = IsGrounded ? groundAccel : airAccel;
                float newVx = Mathf.MoveTowards(_rb.linearVelocity.x, targetSpeed, accel * Time.fixedDeltaTime);
                _rb.linearVelocity = new Vector2(newVx, _rb.linearVelocity.y);
            }

            // Gentle cat claw wall-slide on vertical cavern walls!
            if (_isWallSliding && _rb.linearVelocity.y < wallSlideMaxFallSpeed)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, wallSlideMaxFallSpeed);
            }

            // Better platformer jump arc (snappier descent + variable jump cut)
            if (_rb.linearVelocity.y < -0.1f)
            {
                _rb.linearVelocity += Vector2.up * (Physics2D.gravity.y * (fallGravityMultiplier - 1f) * Time.fixedDeltaTime);
            }
            else if (_rb.linearVelocity.y > 0.1f && !_input.JumpHeld)
            {
                _rb.linearVelocity += Vector2.up * (Physics2D.gravity.y * (lowJumpGravityMultiplier - 1f) * Time.fixedDeltaTime);
            }

            if (_rb.linearVelocity.y < -20f)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, -20f);
            }
        }

        private float GetEffectiveSpeedMultiplier()
        {
            float mult = 1f;
            if (GameManager.Instance != null && GameManager.Instance.HasCatCollar) mult += 0.12f;
            if (IsCatnipActive) mult += 0.30f;
            return mult;
        }

        private float GetEffectiveJumpMultiplier()
        {
            return IsCatnipActive ? 1.15f : 1f;
        }

        private float GetCooldownScale()
        {
            float scale = (GameManager.Instance != null && GameManager.Instance.HasSwiftScarf) ? 0.60f : 1f;
            if (IsCatnipActive) scale *= 0.75f;
            return scale;
        }

        private void UpdateGroundCheck()
        {
            _wasGrounded = IsGrounded;
            Vector2 checkPos = groundCheck != null
                ? (Vector2)groundCheck.position
                : new Vector2(_col.bounds.center.x, _col.bounds.min.y - 0.04f);

            Collider2D[] hits = Physics2D.OverlapCircleAll(checkPos, groundCheckRadius, groundLayer);
            bool foundGround = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null || hits[i].isTrigger || hits[i].transform.IsChildOf(transform)) continue;
                if (hits[i].GetComponentInParent<EnemyBase>() != null) continue;
                foundGround = true;
                break;
            }

            IsGrounded = foundGround;

            if (IsGrounded)
            {
                _coyoteTimer = coyoteTime;
                _canDoubleJump = true;
                _isWallSliding = false;
                _wallDir = 0;
                if (!_wasGrounded && _rb.linearVelocity.y <= 0.5f && !IsRolling)
                {
                    spriteAnimator?.TriggerSquash(1.18f, 0.84f);
                    if (_lastAirVelocityY < -3.2f)
                    {
                        float landVol = Mathf.Clamp(Mathf.Abs(_lastAirVelocityY) / 15f, 0.32f, 0.85f);
                        SoundManager.Instance?.PlaySfxThrottled(SfxType.LandingThud, 0.12f, landVol, 0.08f);
                    }
                }
                _lastAirVelocityY = 0f;

                // Subtle non-repetitive cat paw footsteps while walking or running
                if (!IsDashing && !IsRolling && Mathf.Abs(_rb.linearVelocity.x) > 1.25f)
                {
                    float stepInterval = IsRunningOnFourLegs ? 0.19f : 0.31f;
                    float stepVol = IsRunningOnFourLegs ? 0.55f : 0.36f;
                    SoundManager.Instance?.PlaySfxThrottled(SfxType.CatFootstep, stepInterval, stepVol, 0.14f);
                }
            }
            else
            {
                _lastAirVelocityY = Mathf.Min(_lastAirVelocityY, _rb.linearVelocity.y);
                UpdateWallCheck();
            }
        }

        private void UpdateWallCheck()
        {
            _wallDir = 0;
            Vector2 center = _col.bounds.center;
            float dist = _col.bounds.extents.x + 0.12f;

            if (HasSolidWallInDir(center, Vector2.right, dist)) _wallDir = 1;
            else if (HasSolidWallInDir(center, Vector2.left, dist)) _wallDir = -1;

            bool pushingWall = _wallDir != 0 && Mathf.Sign(_input.MoveX) == _wallDir && Mathf.Abs(_input.MoveX) > 0.15f;
            _isWallSliding = pushingWall && !IsDashing && !IsRolling && _rb.linearVelocity.y < 0.5f;
        }

        private bool HasSolidWallInDir(Vector2 origin, Vector2 dir, float dist)
        {
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, dist, groundLayer);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i].collider;
                if (h == null || h.isTrigger || h.transform.IsChildOf(transform)) continue;
                if (h.GetComponentInParent<EnemyBase>() != null) continue;
                return true;
            }
            return false;
        }

        private void UpdateTimers()
        {
            float dt = Time.deltaTime;
            if (!IsGrounded) _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
            if (_jumpBufferTimer > 0f) _jumpBufferTimer -= dt;
            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= dt;
            if (_rollCooldownTimer > 0f) _rollCooldownTimer -= dt;
            if (_attackCooldownTimer > 0f) _attackCooldownTimer -= dt;
            if (_knockbackLockTimer > 0f) _knockbackLockTimer -= dt;
            if (_wallJumpLockTimer > 0f) _wallJumpLockTimer -= dt;
            if (_hurtAnimTimer > 0f) _hurtAnimTimer -= dt;
            if (_catnipTimer > 0f)
            {
                _catnipTimer = Mathf.Max(0f, _catnipTimer - dt);
                _catnipSparkleTimer -= dt;
                if (_catnipSparkleTimer <= 0f)
                {
                    SpawnAfterimage(new Color(0.55f, 1f, 0.58f, 0.34f));
                    _catnipSparkleTimer = 0.14f;
                }
                if (_catnipTimer <= 0f)
                {
                    _hasCatnipShield = false;
                }
                GameManager.Instance?.NotifyCatnipStatus(_catnipTimer, catnipDuration, _hasCatnipShield);
            }

            if (_dashTimer > 0f)
            {
                _dashTimer -= dt;
                _ghostSpawnTimer -= dt;
                if (_ghostSpawnTimer <= 0f)
                {
                    SpawnAfterimage(new Color(1f, 0.78f, 0.35f, 0.55f));
                    _ghostSpawnTimer = 0.045f;
                }
                if (_dashTimer <= 0f)
                {
                    IsDashing = false;
                    _rb.gravityScale = _baseGravityScale;
                }
            }

            if (_rollTimer > 0f)
            {
                _rollTimer -= dt;
                _ghostSpawnTimer -= dt;
                if (_ghostSpawnTimer <= 0f)
                {
                    SpawnAfterimage(new Color(0.72f, 0.96f, 0.82f, 0.45f));
                    _ghostSpawnTimer = 0.07f;
                }
                if (_rollTimer <= 0f)
                {
                    EndRoll();
                }
            }

            if (_attackTimer > 0f)
            {
                _attackTimer -= dt;
                if (_attackTimer <= 0f)
                {
                    IsAttacking = false;
                    if (pawSlashHitbox != null) pawSlashHitbox.gameObject.SetActive(false);
                }
            }

            if (_invulnTimer > 0f)
            {
                _invulnTimer -= dt;
            }

            ApplyVisualTint();
        }

        private void ApplyVisualTint()
        {
            if (visualRenderer == null) return;

            Color tint = Color.white;
            if (_hurtAnimTimer > 0f)
            {
                tint = new Color(1f, 0.42f, 0.42f, 1f);
            }
            else if (IsCatnipActive)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 16f);
                tint = Color.Lerp(new Color(1f, 0.98f, 0.72f, 1f), new Color(0.85f, 1f, 0.65f, 1f), pulse);
            }

            if (_invulnTimer > 0f)
            {
                bool visible = Mathf.FloorToInt(_invulnTimer * 18f) % 2 == 0;
                tint.a = visible ? 1f : 0.35f;
            }
            else
            {
                tint.a = 1f;
            }

            visualRenderer.color = tint;
        }

        private void HandleFlip()
        {
            if (IsDashing || IsRolling || _knockbackLockTimer > 0f) return;
            if (_input.MoveX > 0.08f) FacingDirection = 1;
            else if (_input.MoveX < -0.08f) FacingDirection = -1;

            Vector3 sc = transform.localScale;
            sc.x = Mathf.Abs(sc.x) * FacingDirection;
            transform.localScale = sc;
        }

        private void HandleJumpInput()
        {
            if (_input.JumpPressedThisFrame)
            {
                _jumpBufferTimer = jumpBufferTime;
            }

            if (_jumpBufferTimer > 0f)
            {
                if (_coyoteTimer > 0f)
                {
                    if (IsRolling) EndRoll();
                    ExecuteJump(jumpForce, false);
                }
                else if (_wallDir != 0 && !IsGrounded)
                {
                    if (IsRolling) EndRoll();
                    ExecuteWallJump();
                }
                else if (_canDoubleJump)
                {
                    if (IsRolling) EndRoll();
                    _canDoubleJump = false;
                    ExecuteJump(doubleJumpForce, true);
                }
            }
        }

        private void ExecuteWallJump()
        {
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _isWallSliding = false;
            IsDashing = false;
            _canDoubleJump = true;
            _wallJumpLockTimer = 0.14f;
            _rb.gravityScale = _baseGravityScale;

            int awayDir = -_wallDir;
            FacingDirection = awayDir;
            Vector3 sc = transform.localScale;
            sc.x = Mathf.Abs(sc.x) * FacingDirection;
            transform.localScale = sc;

            _rb.linearVelocity = new Vector2(awayDir * wallJumpForceX, wallJumpForceY);
            spriteAnimator?.TriggerSquash(0.84f, 1.22f);
            SoundManager.Instance?.PlaySfx(SfxType.DoubleJump);
        }

        private void ExecuteJump(float force, bool isDouble)
        {
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            IsDashing = false;
            _rb.gravityScale = _baseGravityScale;
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, force * GetEffectiveJumpMultiplier());
            spriteAnimator?.TriggerSquash(0.84f, 1.22f);
            SoundManager.Instance?.PlaySfx(isDouble ? SfxType.DoubleJump : SfxType.Jump);
        }

        private void HandleDashInput()
        {
            if (_input.DashPressedThisFrame && _dashCooldownTimer <= 0f && !IsDashing && !IsRolling)
            {
                if (Mathf.Abs(_input.MoveX) > 0.1f)
                {
                    FacingDirection = _input.MoveX > 0f ? 1 : -1;
                    Vector3 sc = transform.localScale;
                    sc.x = Mathf.Abs(sc.x) * FacingDirection;
                    transform.localScale = sc;
                }

                IsDashing = true;
                _dashTimer = dashDuration;
                _dashCooldownTimer = dashCooldown * GetCooldownScale();
                _ghostSpawnTimer = 0f;
                spriteAnimator?.TriggerSquash(1.24f, 0.78f);
                SoundManager.Instance?.PlaySfx(SfxType.Dash);
            }
        }

        private void HandleRollInput()
        {
            if (_input.RollPressedThisFrame && _rollCooldownTimer <= 0f && !IsRolling && !IsDashing)
            {
                if (Mathf.Abs(_input.MoveX) > 0.1f)
                {
                    FacingDirection = _input.MoveX > 0f ? 1 : -1;
                    Vector3 sc = transform.localScale;
                    sc.x = Mathf.Abs(sc.x) * FacingDirection;
                    transform.localScale = sc;
                }

                StartRoll();
            }
        }

        private void StartRoll()
        {
            IsRolling = true;
            _rollTimer = rollDuration;
            _rollCooldownTimer = rollCooldown * GetCooldownScale();
            _ghostSpawnTimer = 0f;

            // Lower hitbox while curled in a cat dodge-roll
            if (_capsuleCol != null)
            {
                _capsuleCol.size = new Vector2(_defaultColliderSize.x, _defaultColliderSize.y * 0.68f);
                _capsuleCol.offset = new Vector2(_defaultColliderOffset.x, _defaultColliderOffset.y - 0.14f);
            }

            // Allow rolling smoothly right through enemies!
            _rollIgnoredEnemies.Clear();
            foreach (var enemy in FindObjectsByType<EnemyBase>())
            {
                if (enemy == null) continue;
                var ecol = enemy.GetComponent<Collider2D>();
                if (ecol != null && _col != null)
                {
                    Physics2D.IgnoreCollision(_col, ecol, true);
                    _rollIgnoredEnemies.Add(ecol);
                }
            }

            spriteAnimator?.TriggerSquash(1.12f, 0.88f);
            SoundManager.Instance?.PlaySfx(SfxType.Roll);
        }

        private void EndRoll()
        {
            IsRolling = false;
            _rollTimer = 0f;

            if (_capsuleCol != null)
            {
                _capsuleCol.size = _defaultColliderSize;
                _capsuleCol.offset = _defaultColliderOffset;
            }

            for (int i = 0; i < _rollIgnoredEnemies.Count; i++)
            {
                if (_rollIgnoredEnemies[i] != null && _col != null)
                {
                    Physics2D.IgnoreCollision(_col, _rollIgnoredEnemies[i], false);
                }
            }
            _rollIgnoredEnemies.Clear();
        }

        private void HandleAttackInput()
        {
            if (_input.AttackPressedThisFrame && _attackCooldownTimer <= 0f && !IsRolling)
            {
                IsAttacking = true;
                _attackTimer = attackDuration;
                _attackCooldownTimer = attackCooldown;
                spriteAnimator?.TriggerSquash(1.16f, 0.90f);
                SoundManager.Instance?.PlaySfx(SfxType.PawSwipe);

                if (pawSlashHitbox != null)
                {
                    int dmg = 1;
                    bool empowered = false;
                    if (GameManager.Instance != null && GameManager.Instance.HasClawCharm)
                    {
                        dmg += 1;
                        empowered = true;
                    }
                    if (IsCatnipActive)
                    {
                        dmg += 1;
                        empowered = true;
                    }

                    pawSlashHitbox.gameObject.SetActive(true);
                    pawSlashHitbox.ActivateSlash(FacingDirection, dmg, empowered, IsCatnipActive);
                }
            }
        }

        private void HandleUseItemInput()
        {
            if (_input.UseItemPressedThisFrame && GameManager.Instance != null)
            {
                if (GameManager.Instance.TryConsumeCatnipElixir())
                {
                    _catnipTimer = catnipDuration;
                    _hasCatnipShield = true;
                    _catnipSparkleTimer = 0f;

                    bool healed = GameManager.Instance.CurrentHealth < GameManager.Instance.CurrentMaxHealth;
                    if (healed)
                    {
                        GameManager.Instance.HealPlayer(1);
                        FloatingDamageText.Spawn(transform.position + Vector3.up * 0.8f, "+1 HEART!", new Color(1f, 0.48f, 0.58f, 1f), 1.1f);
                    }
                    FloatingDamageText.Spawn(transform.position + Vector3.up * 1.25f, "CATNIP FRENZY!", new Color(0.50f, 1f, 0.48f, 1f), 1.15f);

                    GameManager.Instance.NotifyCatnipStatus(_catnipTimer, catnipDuration, _hasCatnipShield);
                    SoundManager.Instance?.PlaySfx(SfxType.CatnipBoost);
                    CameraFollow2D.Instance?.TriggerShake(0.14f, 0.12f);
                    string bannerMsg = healed
                        ? "CATNIP FRENZY! +1 HEART, SHIELD, SPEED & DAZE CLAWS!"
                        : "CATNIP FRENZY! SHIELD, SPEED, JUMP & DAZE CLAWS!";
                    GameManager.Instance.ShowBanner(bannerMsg);
                }
                else
                {
                    GameManager.Instance.ShowBanner("NO CATNIP ELIXIRS! FIND THEM IN CHESTS OR ENEMY DROPS!");
                }
            }
        }

        private void UpdateVisuals()
        {
            float rollProgress = IsRolling && rollDuration > 0.01f ? 1f - (_rollTimer / rollDuration) : 0f;
            bool isDead = GameManager.Instance != null && GameManager.Instance.CurrentHealth <= 0;
            spriteAnimator?.SetAnimationState(
                IsGrounded,
                _rb.linearVelocity.x,
                _rb.linearVelocity.y,
                IsAttacking,
                IsHurt,
                IsDashing,
                IsRolling,
                rollProgress,
                IsRunningOnFourLegs,
                isDead);
        }

        private void SpawnAfterimage(Color tint)
        {
            if (visualRenderer == null || visualRenderer.sprite == null) return;
            var ghost = new GameObject("MaxAfterimage");
            ghost.transform.position = visualRenderer.transform.position;
            ghost.transform.rotation = visualRenderer.transform.rotation;
            ghost.transform.localScale = visualRenderer.transform.lossyScale;

            var sr = ghost.AddComponent<SpriteRenderer>();
            sr.sprite = visualRenderer.sprite;
            sr.color = tint;
            sr.sortingOrder = visualRenderer.sortingOrder - 1;
            ghost.AddComponent<AfterimageFade>();
        }

        public void BounceUp(float force = -1f)
        {
            if (IsRolling) EndRoll();
            float launch = force > 0f ? force : stompBounceForce;
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, launch);
            _canDoubleJump = true;
            _coyoteTimer = 0f;
            spriteAnimator?.TriggerSquash(0.82f, 1.25f);
        }

        public void TakeDamage(int amount, Vector2 hazardPosition)
        {
            if (IsInvulnerable) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Catnip Aura Shield absorbs the first hit taken during Catnip Frenzy!
            if (HasCatnipShield)
            {
                _hasCatnipShield = false;
                _invulnTimer = 0.85f;
                float pushDir = transform.position.x >= hazardPosition.x ? 1f : -1f;
                _rb.linearVelocity = new Vector2(pushDir * 5.0f, 5.5f);
                SoundManager.Instance?.PlaySfx(SfxType.CatnipShieldBlock);
                CameraFollow2D.Instance?.TriggerShake(0.12f, 0.12f);
                FloatingDamageText.Spawn(transform.position + Vector3.up * 0.9f, "CATNIP SHIELD!", new Color(0.55f, 1f, 0.65f, 1f), 1.1f);
                GameManager.Instance?.NotifyCatnipStatus(_catnipTimer, catnipDuration, false);
                return;
            }

            if (IsRolling) EndRoll();
            IsDashing = false;
            _invulnTimer = invulnerabilityDuration;
            _hurtAnimTimer = 0.30f;
            _knockbackLockTimer = 0.22f;

            float dir = transform.position.x >= hazardPosition.x ? 1f : -1f;
            _rb.linearVelocity = new Vector2(dir * 6.5f, 8.2f);

            CameraFollow2D.Instance?.TriggerShake(0.18f, 0.22f);
            SoundManager.Instance?.PlaySfx(SfxType.PlayerHurt);
            FloatingDamageText.Spawn(transform.position + Vector3.up * 0.85f, $"-{Mathf.Abs(amount)}", new Color(1f, 0.35f, 0.35f, 1f), 1.05f);
            GameManager.Instance?.DamagePlayer(amount);
            if (GameManager.Instance != null && GameManager.Instance.CurrentHealth <= 0)
            {
                UpdateVisuals();
            }
        }

        private void HandlePitFall()
        {
            if (IsRolling) EndRoll();
            GameManager.Instance?.DamagePlayer(1);
            if (GameManager.Instance != null && GameManager.Instance.CurrentHealth <= 0) return;

            SoundManager.Instance?.PlaySfx(SfxType.PlayerHurt);
            Vector3 safePos = (GameManager.Instance != null && GameManager.Instance.HasCheckpoint)
                ? GameManager.Instance.ActiveCheckpointPosition
                : _spawnPosition;

            transform.position = safePos + Vector3.up * 0.6f;
            _rb.linearVelocity = Vector2.zero;
            _invulnTimer = 1.5f;
            _hurtAnimTimer = 0.25f;
        }
    }

    public class AfterimageFade : MonoBehaviour
    {
        public float lifetime = 0.18f;
        private float _age;
        private SpriteRenderer _sr;
        private Color _startColor;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null) _startColor = _sr.color;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_sr != null)
            {
                var c = _startColor;
                c.a = Mathf.Lerp(_startColor.a, 0f, _age / lifetime);
                _sr.color = c;
            }
            if (_age >= lifetime) Destroy(gameObject);
        }
    }
}
