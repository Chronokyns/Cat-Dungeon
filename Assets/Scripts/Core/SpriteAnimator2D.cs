using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Crisp frame-swapping and squash-and-stretch 2D character animator for Max.
    /// Supports 2-legged Standing Idle & Bipedal Walk, 4-legged Full-Speed Run,
    /// Jump, Fall, Scratch/Attack, Taking Damage (Hurt), Dash, and Spin-Roll.
    /// </summary>
    public class SpriteAnimator2D : MonoBehaviour
    {
        public SpriteRenderer spriteRenderer;
        public Sprite idleSprite;
        public Sprite[] walkSprites;
        public Sprite[] runSprites;
        public Sprite jumpSprite;
        public Sprite fallSprite;
        public Sprite attackSprite;
        public Sprite hurtSprite;
        public Sprite deathSprite;
        public Sprite dashSprite;
        public Sprite rollSprite;
        public float walkFps = 7.5f;
        public float runFps = 10.5f;

        private float _animTimer;
        private int _animIndex;
        private bool _wasRunningFourLegs;
        private Vector3 _baseLocalScale = Vector3.one;
        private Vector3 _squashTarget = Vector3.one;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) _baseLocalScale = spriteRenderer.transform.localScale;
        }

        public void SetAnimationState(
            bool isGrounded,
            float speedX,
            float speedY,
            bool isAttacking,
            bool isHurt = false,
            bool isDashing = false,
            bool isRolling = false,
            float rollProgress = 0f,
            bool isRunningFourLegs = false,
            bool isDead = false)
        {
            if (spriteRenderer == null) return;

            // Priority order: Death -> Hurt -> Roll -> Dash -> Attack -> Jump/Fall -> 4-Leg Run / 2-Leg Walk -> 2-Leg Idle
            if (isDead && deathSprite != null)
            {
                spriteRenderer.sprite = deathSprite;
            }
            else if (isHurt && hurtSprite != null)
            {
                spriteRenderer.sprite = hurtSprite;
            }
            else if (isRolling && rollSprite != null)
            {
                spriteRenderer.sprite = rollSprite;
            }
            else if (isDashing && dashSprite != null)
            {
                spriteRenderer.sprite = dashSprite;
            }
            else if (isAttacking && attackSprite != null)
            {
                spriteRenderer.sprite = attackSprite;
            }
            else if (!isGrounded)
            {
                if (speedY < -0.35f && fallSprite != null)
                {
                    spriteRenderer.sprite = fallSprite;
                }
                else if (jumpSprite != null)
                {
                    spriteRenderer.sprite = jumpSprite;
                }
            }
            else if (Mathf.Abs(speedX) > 0.2f)
            {
                if (isRunningFourLegs && !_wasRunningFourLegs)
                {
                    // Cute subtle drop-to-all-fours squash when breaking into a 4-legged sprint!
                    TriggerSquash(1.14f, 0.88f);
                }
                _wasRunningFourLegs = isRunningFourLegs;

                Sprite[] activeFrames = isRunningFourLegs
                    ? runSprites
                    : (walkSprites != null && walkSprites.Length > 0 ? walkSprites : runSprites);
                float fps = isRunningFourLegs ? runFps : walkFps;

                if (activeFrames != null && activeFrames.Length > 0)
                {
                    _animTimer += Time.deltaTime * fps;
                    if (_animTimer >= 1f)
                    {
                        _animTimer -= 1f;
                        _animIndex = (_animIndex + 1) % activeFrames.Length;
                    }
                    int idx = _animIndex % activeFrames.Length;
                    if (activeFrames[idx] != null)
                    {
                        spriteRenderer.sprite = activeFrames[idx];
                    }
                }
            }
            else if (idleSprite != null)
            {
                _wasRunningFourLegs = false;
                spriteRenderer.sprite = idleSprite;
                _animTimer = 0f;
            }

            // Smooth spin rotation while rolling, cleanly upright otherwise
            if (isRolling)
            {
                float angle = -360f * Mathf.Clamp01(rollProgress);
                spriteRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            else
            {
                spriteRenderer.transform.localRotation = Quaternion.identity;
            }

            // Smooth spring back from squash/stretch + gentle idle breathing
            float breath = (isGrounded && !isRolling && !isDashing && !isHurt && Mathf.Abs(speedX) < 0.2f)
                ? Mathf.Sin(Time.time * 4.2f) * 0.028f
                : 0f;

            Vector3 desired = new Vector3(
                _baseLocalScale.x * _squashTarget.x * (1f - breath * 0.5f),
                _baseLocalScale.y * _squashTarget.y * (1f + breath),
                _baseLocalScale.z
            );
            spriteRenderer.transform.localScale = Vector3.Lerp(spriteRenderer.transform.localScale, desired, Time.deltaTime * 16f);
            _squashTarget = Vector3.Lerp(_squashTarget, Vector3.one, Time.deltaTime * 14f);
        }

        public void TriggerSquash(float scaleX, float scaleY)
        {
            _squashTarget = new Vector3(scaleX, scaleY, 1f);
        }
    }
}
