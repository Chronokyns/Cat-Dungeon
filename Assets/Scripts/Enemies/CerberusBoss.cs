using System.Collections;
using UnityEngine;

namespace PawsAndPanic
{
    /// <summary>
    /// Final Boss: CERBERUS — Three-Headed Guardian of the Dungeon Gate (20 HP)!
    /// Two phases: stalks, lunges, shoots reflectable Hellfire Fireballs, and performs leap ground-slams.
    /// Defeating Cerberus unlocks the Iron Gate and activates the glowing Way Home Portal!
    /// </summary>
    public class CerberusBoss : EnemyBase
    {
        [Header("Cerberus Boss Settings")]
        public string bossDisplayName = "CERBERUS — GUARDIAN OF THE GATE";
        public float arenaMinX = 48f;
        public float arenaMaxX = 72f;
        public float stalkSpeed = 3.8f;
        public float lungeSpeed = 11.5f;
        public GameObject fireballPrefab;
        public Sprite fireballSprite;
        public GameObject minionPrefab;
        public GameObject victoryPortalToActivate;
        public GameObject arenaGateToOpen;

        public bool IsAwake { get; private set; }
        public bool IsPhaseTwo => CurrentHp <= maxHp / 2;

        private bool _enteredPhaseTwo;
        private int _attackIndex;

        protected override void Awake()
        {
            maxHp = 20;
            contactDamage = 1;
            attackDamage = 1;
            scoreValue = 1500;
            knockbackForce = 1.2f;
            canBeStomped = true;
            showHealthBar = false; // Uses the large HUD Boss Health Bar!
            fishDropChance = 0f;
            catnipDropChance = 0f;
            base.Awake();
            SetFacing(-1);
        }

        public void AwakenBoss()
        {
            if (IsAwake || IsDead) return;
            IsAwake = true;
            SoundManager.Instance?.PlaySfx(SfxType.BossRoar);
            SoundManager.Instance?.PlayMusic(MusicTrack.Boss);
            CameraFollow2D.Instance?.TriggerShake(0.45f, 0.3f);
            GameManager.Instance?.NotifyBossHealth(bossDisplayName, CurrentHp, maxHp, true);

            if (DialogueManager.Instance != null && (GameManager.Instance == null || !GameManager.Instance.HasSeenDialogue("cerberus_intro")))
            {
                GameManager.Instance?.MarkDialogueSeen("cerberus_intro");
                DialogueManager.Instance.StartDialogue(new[]
                {
                    new DialogueLine(DialogueSpeaker.Cerberus, "CERBERUS", "ROOOAR!! Three heads, one rule: nobody escapes my dungeon, tiny cat!"),
                    new DialogueLine(DialogueSpeaker.Max, "MAX", "Three giant dog heads?! Gulp... okay Max, stay brave—I'm going home!"),
                    new DialogueLine(DialogueSpeaker.Cerberus, "CERBERUS", "HAHAHA! Fetch this Hellfire, furball!")
                }, () =>
                {
                    GameManager.Instance?.ShowBanner("CERBERUS AWAKENS! SWIPE FIREBALLS BACK OR USE CATNIP [E]!");
                    if (!IsDead) StartCoroutine(BossLoop());
                });
            }
            else
            {
                GameManager.Instance?.ShowBanner("CERBERUS AWAKENS! SWIPE FIREBALLS BACK!");
                StartCoroutine(BossLoop());
            }
        }

        public override void TakeDamage(int rawAmount, Vector2 sourcePos, int pushDir, DamageKind kind)
        {
            if (!IsAwake || IsDead) return;

            base.TakeDamage(rawAmount, sourcePos, pushDir, kind);
            GameManager.Instance?.NotifyBossHealth(bossDisplayName, CurrentHp, maxHp, !IsDead);

            if (!_enteredPhaseTwo && IsPhaseTwo && !IsDead)
            {
                _enteredPhaseTwo = true;
                attackDamage = 2; // Phase 2 lunges & slams hit harder — Catnip Shield shines here!
                BaseColor = new Color(1f, 0.72f, 0.65f, 1f);
                if (spriteRenderer != null) spriteRenderer.color = BaseColor;
                SoundManager.Instance?.PlaySfx(SfxType.BossRoar);
                CameraFollow2D.Instance?.TriggerShake(0.4f, 0.35f);

                if (DialogueManager.Instance != null && (GameManager.Instance == null || !GameManager.Instance.HasSeenDialogue("cerberus_phase2")))
                {
                    GameManager.Instance?.MarkDialogueSeen("cerberus_phase2");
                    DialogueManager.Instance.StartDialogue(new[]
                    {
                        new DialogueLine(DialogueSpeaker.Cerberus, "CERBERUS", "GRRAAAH!! How dare a house cat scratch us!! FULL HELLFIRE POWER!!"),
                        new DialogueLine(DialogueSpeaker.Max, "MAX", "Whoa, he's really mad now! Time to roll, use Catnip, and bat those fireballs back!")
                    }, () => GameManager.Instance?.ShowBanner("CERBERUS IS ENRAGED!"));
                }
                else
                {
                    GameManager.Instance?.ShowBanner("CERBERUS IS ENRAGED!");
                }
            }
        }

        private IEnumerator BossLoop()
        {
            yield return new WaitForSeconds(0.9f);

            while (!IsDead)
            {
                var player = FindPlayer();
                if (player == null)
                {
                    yield return new WaitForSeconds(0.25f);
                    continue;
                }

                float dx = player.transform.position.x - transform.position.x;
                SetFacing(dx >= 0f ? 1 : -1);

                float stalkDuration = IsPhaseTwo ? 0.65f : 1.0f;
                float elapsed = 0f;
                while (elapsed < stalkDuration && !IsDead)
                {
                    elapsed += Time.deltaTime;
                    if (player != null)
                    {
                        dx = player.transform.position.x - transform.position.x;
                        SetFacing(dx >= 0f ? 1 : -1);
                    }
                    float vx = Facing * (IsPhaseTwo ? stalkSpeed * 1.25f : stalkSpeed) * GetDazeSpeedScale();
                    if ((transform.position.x <= arenaMinX + 1.2f && vx < 0) || (transform.position.x >= arenaMaxX - 1.2f && vx > 0))
                    {
                        vx = 0f;
                    }
                    Rb.linearVelocity = new Vector2(vx, Rb.linearVelocity.y);
                    PlayEnemyMoveCue(0.45f, 0.36f);
                    yield return null;
                }

                if (IsDead) break;

                int pattern = _attackIndex % 3;
                _attackIndex++;

                if (pattern == 0)
                {
                    yield return StartCoroutine(FireballBarrageRoutine(player));
                }
                else if (pattern == 1)
                {
                    yield return StartCoroutine(LungeAttackRoutine(player));
                }
                else
                {
                    yield return StartCoroutine(LeapSlamRoutine(player));
                }

                IsAttackingState = false;
                float restTime = IsPhaseTwo ? 0.85f : 1.15f;
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                yield return new WaitForSeconds(restTime);
            }
        }

        private IEnumerator FireballBarrageRoutine(MaxPlayerController player)
        {
            Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.55f, 0.25f, 1f);
            yield return new WaitForSeconds(0.45f);
            if (spriteRenderer != null && !IsDead) spriteRenderer.color = BaseColor;
            if (IsDead) yield break;

            int shots = IsPhaseTwo ? 3 : 2;
            for (int i = 0; i < shots; i++)
            {
                if (IsDead) yield break;
                Vector2 aim = player != null
                    ? ((Vector2)player.transform.position - (Vector2)transform.position).normalized
                    : Vector2.right * Facing;
                aim.y = Mathf.Clamp(aim.y, -0.2f, 0.35f);
                SpawnFireball(aim, IsPhaseTwo ? 9.4f : 7.8f);
                if (IsPhaseTwo && i == 1)
                {
                    SpawnFireball((aim + Vector2.up * 0.25f).normalized, 8.6f);
                }
                SoundManager.Instance?.PlaySfx(SfxType.Fireball);
                yield return new WaitForSeconds(0.32f);
            }
        }

        private IEnumerator LungeAttackRoutine(MaxPlayerController player)
        {
            if (player != null) SetFacing(player.transform.position.x >= transform.position.x ? 1 : -1);

            Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
            transform.localScale = new Vector3(Mathf.Abs(BaseScale.x) * Facing * 1.14f, BaseScale.y * 0.82f, BaseScale.z);
            SoundManager.Instance?.PlaySfx(SfxType.BossRoar, 0.65f);
            yield return new WaitForSeconds(0.48f);
            SetFacing(Facing);
            if (IsDead) yield break;

            IsAttackingState = true;
            float spd = (IsPhaseTwo ? lungeSpeed * 1.18f : lungeSpeed) * GetDazeSpeedScale();
            float timer = 0.65f;
            while (timer > 0f && !IsDead)
            {
                timer -= Time.deltaTime;
                if ((transform.position.x <= arenaMinX + 1.0f && Facing < 0) || (transform.position.x >= arenaMaxX - 1.0f && Facing > 0))
                {
                    CameraFollow2D.Instance?.TriggerShake(0.18f, 0.22f);
                    break;
                }
                Rb.linearVelocity = new Vector2(Facing * spd, Rb.linearVelocity.y);
                yield return null;
            }
            IsAttackingState = false;
            Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
        }

        private IEnumerator LeapSlamRoutine(MaxPlayerController player)
        {
            float targetX = player != null ? Mathf.Clamp(player.transform.position.x, arenaMinX + 2f, arenaMaxX - 2f) : transform.position.x;
            float vx = Mathf.Clamp((targetX - transform.position.x) * 1.3f, -8.5f, 8.5f);
            SetFacing(vx >= 0f ? 1 : -1);

            IsAttackingState = true;
            Rb.linearVelocity = new Vector2(vx, 13.8f);
            SoundManager.Instance?.PlaySfx(SfxType.Jump);

            yield return new WaitForSeconds(0.35f);
            float guard = 1.6f;
            while (guard > 0f && Mathf.Abs(Rb.linearVelocity.y) > 0.25f && !IsDead)
            {
                guard -= Time.deltaTime;
                yield return null;
            }

            IsAttackingState = false;
            if (IsDead) yield break;
            Rb.linearVelocity = Vector2.zero;
            CameraFollow2D.Instance?.TriggerShake(0.3f, 0.28f);
            SoundManager.Instance?.PlaySfx(SfxType.LandingThud, 1.15f);
            SoundManager.Instance?.PlaySfx(SfxType.Fireball, 0.85f);

            SpawnFireball(Vector2.left, 7.2f, -0.55f);
            SpawnFireball(Vector2.right, 7.2f, -0.55f);

            if (IsPhaseTwo && minionPrefab != null && FindObjectsByType<SlimeEnemy>().Length == 0)
            {
                Vector3 spawnPos = new Vector3(Mathf.Clamp(transform.position.x - Facing * 2.5f, arenaMinX + 2f, arenaMaxX - 2f), transform.position.y + 0.5f, 0f);
                Instantiate(minionPrefab, spawnPos, Quaternion.identity);
            }
        }

        private void SpawnFireball(Vector2 dir, float speed, float yOffset = 0.25f)
        {
            GameObject fb;
            if (fireballPrefab != null)
            {
                fb = Instantiate(fireballPrefab, transform.position + new Vector3(Facing * 0.9f, yOffset, 0f), Quaternion.identity);
            }
            else
            {
                fb = new GameObject("CerberusFireball");
                fb.transform.position = transform.position + new Vector3(Facing * 0.9f, yOffset, 0f);
                var sr = fb.AddComponent<SpriteRenderer>();
                sr.sprite = fireballSprite;
                sr.sortingOrder = 18;
                fb.transform.localScale = Vector3.one * 0.95f;
                var rb = fb.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                var col = fb.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.32f;
                fb.AddComponent<BossProjectile>();
            }

            var proj = fb.GetComponent<BossProjectile>();
            proj?.Launch(dir, speed);
        }

        protected override void Die()
        {
            if (IsDead) return;
            IsDead = true;
            StopAllCoroutines();

            GameManager.Instance?.AddScore(scoreValue);
            GameManager.Instance?.NotifyBossHealth(bossDisplayName, 0f, maxHp, false);
            SoundManager.Instance?.PlaySfx(SfxType.BossDefeat);
            SoundManager.Instance?.PlaySfx(SfxType.DoorUnlock);
            SoundManager.Instance?.PlaySfx(SfxType.PortalActivate);
            SoundManager.Instance?.PlayMusic(MusicTrack.Menu);
            CameraFollow2D.Instance?.TriggerShake(0.6f, 0.38f);
            CameraFollow2D.Instance?.UnlockArena();

            foreach (var p in FindObjectsByType<BossProjectile>())
            {
                Destroy(p.gameObject);
            }

            if (arenaGateToOpen != null) arenaGateToOpen.SetActive(false);
            if (victoryPortalToActivate != null) victoryPortalToActivate.SetActive(true);

            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(new[]
                {
                    new DialogueLine(DialogueSpeaker.Cerberus, "CERBERUS", "Whimper... fine... you're the bravest cat we've ever met... take the portal..."),
                    new DialogueLine(DialogueSpeaker.Max, "MAX", "YES!! The portal home is open! Time for a well-earned nap on my sofa!")
                }, () => GameManager.Instance?.ShowBanner("CERBERUS DEFEATED! ENTER THE PORTAL HOME!"));
            }
            else
            {
                GameManager.Instance?.ShowBanner("CERBERUS DEFEATED! ENTER THE PORTAL HOME!");
            }

            SpawnDefeatBurst();
            Destroy(gameObject);
        }
    }
}
