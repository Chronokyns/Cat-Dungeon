using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace PawsAndPanic
{
    /// <summary>
    /// Non-playable 5-scene opening cinematic (~25 seconds) for PAWS & PANIC.
    /// Scenes 1-4: Ordinary unclothed house-cat Max in his sunlit living room ->
    /// spatial crack sound & jagged rift -> steady (non-rotating) portal gradually widens ->
    /// pulls Max inside -> white flash!
    /// Scene 5: Max falls into the ancient dungeon transformed into his 2-legged dungeon form ->
    /// PAWS & PANIC title reveal -> transitions to Stage 1 close-up dialogue!
    /// </summary>
    public class IntroCutsceneController : MonoBehaviour
    {
        [Header("Scene Groups")]
        public GameObject cozyHouseGroup;
        public GameObject dungeonArrivalGroup;

        [Header("Lighting & Camera")]
        public Camera mainCamera;
        public Light2D globalLight;
        public Light2D portalLight;

        [Header("Actor: Max (Ordinary House-Cat in Living Room, Scenes 1-4)")]
        public Transform maxActor;
        public SpriteRenderer maxRenderer;
        public Sprite maxSleepSprite;
        public Sprite maxIdleSprite;
        public Sprite maxRun1Sprite;
        public Sprite maxRun2Sprite;
        public Sprite maxJumpSprite;
        public Sprite maxHurtSprite;

        [Header("Actor: Max (Transformed Dungeon Form, Scene 5 Arrival)")]
        public Sprite maxFallSprite;
        public Sprite maxDungeonHurtSprite;
        public Sprite maxDungeonStandSprite;

        [Header("Cutscene Props & VFX")]
        public Transform portalRoot;
        public SpriteRenderer portalCrackRenderer;
        public SpriteRenderer portalVortexRenderer;
        public SpriteRenderer portalGlowRenderer;
        public Sprite sparkleSprite;
        public GameObject alertBubble;
        public GameObject zzzRoot;

        [Header("UI Overlays")]
        public Image blackFadeOverlay;
        public Image whiteFlashOverlay;
        public Text captionText;
        public GameObject titleCardRoot;
        public CanvasGroup titleCardGroup;
        public Button skipButton;

        private bool _isSkipping;
        private bool _isFinishing;
        private readonly List<CutsceneParticle> _particles = new List<CutsceneParticle>();
        private Vector3 _camBasePos;
        private float _shakeTimer;
        private float _shakeMag;

        private class CutsceneParticle
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector3 Vel;
            public float Age;
            public float Life;
            public bool PullToPortal;
        }

        private void Start()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera != null) _camBasePos = mainCamera.transform.position;

            if (skipButton != null)
            {
                skipButton.onClick.RemoveAllListeners();
                skipButton.onClick.AddListener(SkipCutscene);
            }

            StartCoroutine(PlayOpeningSequence());
        }

        private void Update()
        {
            if (!_isSkipping && !_isFinishing)
            {
                bool skipPressed = false;
                var kb = Keyboard.current;
                if (kb != null)
                {
                    skipPressed |= kb.escapeKey.wasPressedThisFrame
                                || kb.spaceKey.wasPressedThisFrame
                                || kb.enterKey.wasPressedThisFrame;
                }
                var pad = Gamepad.current;
                if (pad != null)
                {
                    skipPressed |= pad.startButton.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame;
                }
                if (skipPressed)
                {
                    SkipCutscene();
                }
            }

            UpdateCameraShake();
            UpdateParticles();
        }

        public void SkipCutscene()
        {
            if (_isSkipping || _isFinishing) return;
            _isSkipping = true;
            StopAllCoroutines();
            StartCoroutine(FadeOutAndStartLevel1(0.35f));
        }

        private IEnumerator PlayOpeningSequence()
        {
            if (cozyHouseGroup != null) cozyHouseGroup.SetActive(true);
            if (dungeonArrivalGroup != null) dungeonArrivalGroup.SetActive(false);
            if (titleCardRoot != null) titleCardRoot.SetActive(false);
            if (alertBubble != null) alertBubble.SetActive(false);
            if (zzzRoot != null) zzzRoot.SetActive(true);

            SetOverlayAlpha(blackFadeOverlay, 1f);
            SetOverlayAlpha(whiteFlashOverlay, 0f);
            SetCaption("A peaceful afternoon at home...");

            if (globalLight != null)
            {
                globalLight.color = new Color(1f, 0.93f, 0.80f, 1f);
                globalLight.intensity = 1.05f;
            }
            if (portalLight != null) portalLight.intensity = 0f;

            if (portalRoot != null)
            {
                portalRoot.gameObject.SetActive(false);
                portalRoot.localScale = Vector3.one;
                portalRoot.localRotation = Quaternion.identity;
            }
            if (portalCrackRenderer != null)
            {
                portalCrackRenderer.gameObject.SetActive(false);
                portalCrackRenderer.color = new Color(1f, 1f, 1f, 0f);
            }
            if (portalVortexRenderer != null)
            {
                portalVortexRenderer.transform.localRotation = Quaternion.identity;
                portalVortexRenderer.transform.localScale = Vector3.zero;
                portalVortexRenderer.color = new Color(1f, 1f, 1f, 0f);
            }
            if (portalGlowRenderer != null)
            {
                portalGlowRenderer.color = new Color(0.45f, 0.85f, 1f, 0f);
            }

            Vector3 sofaPos = new Vector3(-2.55f, -1.38f, 0f);
            Vector3 floorPos = new Vector3(-0.35f, -2.92f, 0f);
            Vector3 portalPos = portalRoot != null ? portalRoot.position : new Vector3(4.5f, -1.35f, 0f);

            if (maxActor != null)
            {
                maxActor.position = sofaPos;
                maxActor.rotation = Quaternion.identity;
                maxActor.localScale = Vector3.one * 0.92f;
            }
            if (maxRenderer != null && maxSleepSprite != null) maxRenderer.sprite = maxSleepSprite;

            // =================================================================
            // SCENE 1 — A PEACEFUL AFTERNOON (0.0s -> 4.8s)
            // =================================================================
            yield return StartCoroutine(FadeOverlay(blackFadeOverlay, 1f, 0f, 1.0f));

            float t = 0f;
            while (t < 3.8f)
            {
                t += Time.deltaTime;
                if (maxActor != null)
                {
                    float breath = Mathf.Sin(t * 2.6f) * 0.045f;
                    maxActor.localScale = new Vector3(0.92f * (1f + breath * 0.6f), 0.92f * (1f - breath), 1f);
                }
                if (zzzRoot != null)
                {
                    float zb = Mathf.Sin(t * 2.4f) * 0.16f;
                    zzzRoot.transform.position = sofaPos + new Vector3(0.85f, 0.85f + zb, 0f);
                }
                yield return null;
            }

            // =================================================================
            // SCENE 2 — SOMETHING STRANGE: CRACK SOUND -> RIFT APPEARS (4.8s -> 9.4s)
            // =================================================================
            SetCaption("*CRACK!!* A strange fracture splits open in the air...");
            if (portalRoot != null) portalRoot.gameObject.SetActive(true);
            if (portalCrackRenderer != null)
            {
                portalCrackRenderer.gameObject.SetActive(true);
                portalCrackRenderer.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                portalCrackRenderer.color = new Color(1f, 1f, 1f, 0.95f);
            }
            SoundManager.Instance?.PlaySfx(SfxType.DimensionalCrack, 1.0f);
            TriggerShake(0.22f, 0.14f);

            Color warmLight = new Color(1f, 0.93f, 0.80f, 1f);
            Color eerieLight = new Color(0.56f, 0.66f, 0.96f, 1f);

            t = 0f;
            bool wokeUp = false;
            bool secondCrackPlayed = false;
            float sparkleTimer = 0f;

            while (t < 4.6f)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / 4.6f);

                if (globalLight != null)
                {
                    globalLight.color = Color.Lerp(warmLight, eerieLight, p);
                    globalLight.intensity = Mathf.Lerp(1.05f, 0.70f, p);
                }
                if (portalLight != null)
                {
                    portalLight.intensity = Mathf.Lerp(0.45f, 1.45f, p) + Mathf.Sin(t * 7f) * 0.10f;
                }
                if (portalCrackRenderer != null)
                {
                    float sc = Mathf.Lerp(0.55f, 1.08f, p);
                    portalCrackRenderer.transform.localScale = new Vector3(sc, sc, 1f);
                    portalCrackRenderer.color = new Color(1f, 1f, 1f, 0.82f + Mathf.Sin(t * 14f) * 0.15f);
                }
                if (portalGlowRenderer != null)
                {
                    portalGlowRenderer.color = new Color(0.45f, 0.85f, 1f, Mathf.Lerp(0.05f, 0.28f, p));
                }

                // Second sharp crack sound as rift fractures wider!
                if (!secondCrackPlayed && t >= 2.35f)
                {
                    secondCrackPlayed = true;
                    SoundManager.Instance?.PlaySfx(SfxType.DimensionalCrack, 0.9f);
                    TriggerShake(0.18f, 0.12f);
                }

                sparkleTimer -= Time.deltaTime;
                if (sparkleTimer <= 0f)
                {
                    SpawnMagicSparkle(portalPos + (Vector3)Random.insideUnitCircle * 1.1f, false);
                    sparkleTimer = 0.22f;
                }

                // Ordinary house-cat Max wakes up startled!
                if (!wokeUp && t >= 1.15f)
                {
                    wokeUp = true;
                    if (zzzRoot != null) zzzRoot.SetActive(false);
                    if (maxRenderer != null && maxIdleSprite != null) maxRenderer.sprite = maxIdleSprite;
                    if (maxActor != null) maxActor.localScale = Vector3.one * 0.96f;
                    if (alertBubble != null)
                    {
                        alertBubble.SetActive(true);
                        alertBubble.transform.position = sofaPos + new Vector3(0.45f, 1.15f, 0f);
                    }
                    SoundManager.Instance?.PlaySfx(SfxType.CatMeowAlert);
                    SetCaption("Max wakes up and stares at the glowing crack!");
                }

                if (wokeUp && maxActor != null && t < 1.50f)
                {
                    float hopT = (t - 1.15f) / 0.35f;
                    maxActor.position = sofaPos + Vector3.up * (Mathf.Sin(hopT * Mathf.PI) * 0.42f);
                }

                yield return null;
            }

            if (alertBubble != null) alertBubble.SetActive(false);

            // =================================================================
            // SCENE 3 — THE STEADY PORTAL GRADUALLY APPEARS (9.4s -> 15.2s)
            // =================================================================
            SetCaption("A steady magical portal slowly opens from the crack...");
            SoundManager.Instance?.PlaySfx(SfxType.PortalHum);

            // Ordinary Max hops gracefully down from the sofa (0.65s)
            if (maxRenderer != null && maxJumpSprite != null) maxRenderer.sprite = maxJumpSprite;
            t = 0f;
            while (t < 0.65f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 0.65f);
                if (maxActor != null)
                {
                    Vector3 pos = Vector3.Lerp(sofaPos, floorPos, u);
                    pos.y += Mathf.Sin(u * Mathf.PI) * 0.85f;
                    maxActor.position = pos;
                }
                AnimateSteadyPortal(Mathf.Lerp(0.10f, 0.35f, u), Mathf.Lerp(0.45f, 0.72f, u), Mathf.Lerp(0.15f, 0.55f, u), 1.6f, 1f - u * 0.5f, ref sparkleTimer, portalPos, false);
                yield return null;
            }

            // Ordinary Max trots cautiously closer out of curiosity (3.35s) while steady portal opens fully!
            Vector3 stopPos = new Vector3(1.95f, floorPos.y, 0f);
            t = 0f;
            float walkDur = 3.35f;
            float runAnim = 0f;
            while (t < walkDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / walkDur);
                if (maxActor != null) maxActor.position = Vector3.Lerp(floorPos, stopPos, u);
                runAnim += Time.deltaTime * 7.5f;
                if (maxRenderer != null) maxRenderer.sprite = ((int)runAnim % 2 == 0) ? maxRun1Sprite : maxRun2Sprite;

                float sx = Mathf.Lerp(0.35f, 1.12f, u);
                float sy = Mathf.Lerp(0.72f, 1.12f, u);
                float alpha = Mathf.Lerp(0.55f, 1.0f, u);
                float crackFade = Mathf.Clamp01(0.5f - u * 0.9f);
                AnimateSteadyPortal(sx, sy, alpha, Mathf.Lerp(1.6f, 2.5f, u), crackFade, ref sparkleTimer, portalPos, false);
                yield return null;
            }

            if (portalCrackRenderer != null) portalCrackRenderer.gameObject.SetActive(false);

            // Curious pause right in front of the steady glowing portal (1.8s)
            if (maxRenderer != null && maxIdleSprite != null) maxRenderer.sprite = maxIdleSprite;
            SetCaption("Max steps closer out of curiosity...");
            t = 0f;
            while (t < 1.8f)
            {
                t += Time.deltaTime;
                if (maxActor != null)
                {
                    float lean = Mathf.Sin(t * 4f) * 0.04f;
                    maxActor.localScale = new Vector3(0.96f * (1f + lean), 0.96f * (1f - lean * 0.5f), 1f);
                }
                AnimateSteadyPortal(1.14f, 1.14f, 1f, 2.75f, 0f, ref sparkleTimer, portalPos, true);
                yield return null;
            }

            // =================================================================
            // SCENE 4 — TRANSPORTATION (15.2s -> 18.8s)
            // =================================================================
            SetCaption("WHOA!! The portal surges and pulls Max right inside!");
            SoundManager.Instance?.PlaySfx(SfxType.PortalPull);
            TriggerShake(2.4f, 0.24f);
            if (maxRenderer != null && maxHurtSprite != null) maxRenderer.sprite = maxHurtSprite;

            t = 0f;
            float pullDur = 2.35f;
            Vector3 pullStart = maxActor != null ? maxActor.position : stopPos;
            while (t < pullDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / pullDur);
                float easeIn = u * u;

                // Steady portal swells wide (NO spinning!)
                float swell = Mathf.Lerp(1.15f, 1.95f, easeIn);
                AnimateSteadyPortal(swell, swell, 1f, Mathf.Lerp(2.8f, 4.8f, easeIn), 0f, ref sparkleTimer, portalPos, true);

                if (maxActor != null)
                {
                    Vector3 pos = Vector3.Lerp(pullStart, portalPos, easeIn);
                    pos.y += Mathf.Sin(u * Mathf.PI) * 0.8f;
                    maxActor.position = pos;
                    maxActor.Rotate(0f, 0f, -260f * Time.deltaTime);
                    maxActor.localScale = Vector3.one * Mathf.Lerp(0.96f, 0.08f, easeIn);
                }

                if (u > 0.65f)
                {
                    SetOverlayAlpha(whiteFlashOverlay, Mathf.InverseLerp(0.65f, 1.0f, u));
                }

                yield return null;
            }

            SoundManager.Instance?.PlaySfx(SfxType.FlashTransition);
            SetOverlayAlpha(whiteFlashOverlay, 1f);
            SetCaption(string.Empty);
            ClearAllParticles();
            yield return new WaitForSeconds(0.55f);

            // =================================================================
            // SCENE 5 — DUNGEON ARRIVAL (TRANSFORMED MAX!) + TITLE REVEAL
            // =================================================================
            if (cozyHouseGroup != null) cozyHouseGroup.SetActive(false);
            if (portalRoot != null) portalRoot.gameObject.SetActive(false);
            if (dungeonArrivalGroup != null) dungeonArrivalGroup.SetActive(true);
            SoundManager.Instance?.PlayMusic(MusicTrack.Dungeon);

            if (globalLight != null)
            {
                globalLight.color = new Color(0.88f, 0.90f, 1f, 1f);
                globalLight.intensity = 0.95f;
            }
            if (portalLight != null) portalLight.intensity = 0f;

            Vector3 dropStart = new Vector3(0f, 5.8f, 0f);
            Vector3 dungeonLandPos = new Vector3(0f, -2.05f, 0f);

            if (maxActor != null)
            {
                maxActor.position = dropStart;
                maxActor.rotation = Quaternion.identity;
                maxActor.localScale = Vector3.one * 0.96f;
            }
            // Now in his magical dungeon form!
            if (maxRenderer != null && maxFallSprite != null) maxRenderer.sprite = maxFallSprite;

            t = 0f;
            float fallDur = 0.95f;
            while (t < fallDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / fallDur);
                SetOverlayAlpha(whiteFlashOverlay, Mathf.Clamp01(1f - u * 1.4f));
                if (maxActor != null) maxActor.position = Vector3.Lerp(dropStart, dungeonLandPos, u * u);
                yield return null;
            }
            SetOverlayAlpha(whiteFlashOverlay, 0f);

            // Brief cushioned landing + thud + dust
            SoundManager.Instance?.PlaySfx(SfxType.LandingThud);
            TriggerShake(0.22f, 0.22f);
            if (maxRenderer != null && maxDungeonHurtSprite != null) maxRenderer.sprite = maxDungeonHurtSprite;
            for (int i = 0; i < 6; i++)
            {
                SpawnMagicSparkle(dungeonLandPos + new Vector3(Random.Range(-0.6f, 0.6f), -0.45f, 0f), false, new Color(0.82f, 0.80f, 0.72f, 0.85f));
            }

            t = 0f;
            while (t < 0.60f)
            {
                t += Time.deltaTime;
                if (maxActor != null)
                {
                    float u = Mathf.Clamp01(t / 0.60f);
                    maxActor.localScale = new Vector3(Mathf.Lerp(1.24f, 0.96f, u), Mathf.Lerp(0.72f, 0.96f, u), 1f);
                }
                yield return null;
            }

            // Max stands up on TWO LEGS in surprise!
            if (maxRenderer != null && maxDungeonStandSprite != null) maxRenderer.sprite = maxDungeonStandSprite;
            if (alertBubble != null)
            {
                alertBubble.SetActive(true);
                alertBubble.transform.position = dungeonLandPos + new Vector3(0.45f, 1.35f, 0f);
            }
            SetCaption("Max stands up in the ancient dungeon... wait—something feels very different!");
            SoundManager.Instance?.PlaySfx(SfxType.CatMeowAlert);
            yield return new WaitForSeconds(0.85f);

            if (alertBubble != null) alertBubble.SetActive(false);
            if (maxActor != null) maxActor.localScale = new Vector3(-0.96f, 0.96f, 1f);
            yield return new WaitForSeconds(0.55f);
            if (maxActor != null) maxActor.localScale = new Vector3(0.96f, 0.96f, 1f);
            yield return new WaitForSeconds(0.45f);

            // Title Reveal: PAWS & PANIC!
            SetCaption(string.Empty);
            SoundManager.Instance?.PlaySfx(SfxType.TitleReveal);
            if (titleCardRoot != null) titleCardRoot.SetActive(true);
            if (titleCardGroup != null) titleCardGroup.alpha = 0f;

            t = 0f;
            while (t < 0.85f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 0.85f);
                if (titleCardGroup != null) titleCardGroup.alpha = u;
                if (titleCardRoot != null) titleCardRoot.transform.localScale = Vector3.one * Mathf.Lerp(0.82f, 1.0f, u);
                yield return null;
            }

            yield return new WaitForSeconds(1.9f);
            yield return StartCoroutine(FadeOutAndStartLevel1(0.60f));
        }

        private IEnumerator FadeOutAndStartLevel1(float duration)
        {
            _isFinishing = true;
            yield return StartCoroutine(FadeOverlay(blackFadeOverlay, blackFadeOverlay != null ? blackFadeOverlay.color.a : 0f, 1f, duration));
            GameManager.Instance?.CompleteIntroCutscene();
        }

        private void AnimateSteadyPortal(float scaleX, float scaleY, float portalAlpha, float lightIntensity, float crackAlpha, ref float sparkleTimer, Vector3 portalPos, bool pullParticles)
        {
            // Portal stays completely STEADY & UPRIGHT (no rotation!) with a soft magical shimmer
            if (portalVortexRenderer != null)
            {
                portalVortexRenderer.transform.localRotation = Quaternion.identity;
                float shimmer = 1f + Mathf.Sin(Time.time * 6.5f) * 0.035f;
                portalVortexRenderer.transform.localScale = new Vector3(scaleX * shimmer, scaleY * (2f - shimmer * 0.98f), 1f);
                portalVortexRenderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(portalAlpha));
            }
            if (portalCrackRenderer != null && portalCrackRenderer.gameObject.activeSelf)
            {
                portalCrackRenderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(crackAlpha));
            }
            if (portalGlowRenderer != null)
            {
                float pulse = 1.6f + Mathf.Sin(Time.time * 7.5f) * 0.22f;
                portalGlowRenderer.transform.localScale = Vector3.one * (pulse * Mathf.Max(0.4f, scaleY));
                portalGlowRenderer.color = new Color(0.45f, 0.85f, 1f, Mathf.Clamp01(portalAlpha * 0.45f));
            }
            if (portalLight != null)
            {
                portalLight.intensity = lightIntensity + Mathf.Sin(Time.time * 10f) * 0.16f;
            }

            sparkleTimer -= Time.deltaTime;
            if (sparkleTimer <= 0f)
            {
                Vector3 spawnOffset = (Vector3)Random.insideUnitCircle.normalized * Random.Range(1.1f, 2.7f);
                SpawnMagicSparkle(portalPos + spawnOffset, pullParticles);
                sparkleTimer = pullParticles ? 0.06f : 0.14f;
            }
        }

        private void SpawnMagicSparkle(Vector3 pos, bool pullToPortal, Color? customColor = null)
        {
            if (sparkleSprite == null) return;
            var go = new GameObject("CutsceneSparkle");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * Random.Range(0.22f, 0.48f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sparkleSprite;
            sr.sortingOrder = 22;
            sr.color = customColor ?? (Random.value > 0.45f
                ? new Color(0.45f, 0.96f, 1f, 0.9f)
                : new Color(0.75f, 0.55f, 1f, 0.9f));

            _particles.Add(new CutsceneParticle
            {
                Go = go,
                Sr = sr,
                Vel = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.6f, 1.8f), 0f),
                Age = 0f,
                Life = Random.Range(0.55f, 1.0f),
                PullToPortal = pullToPortal
            });
        }

        private void UpdateParticles()
        {
            Vector3 portalPos = portalRoot != null ? portalRoot.position : new Vector3(4.5f, -1.35f, 0f);
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                if (p.Go == null)
                {
                    _particles.RemoveAt(i);
                    continue;
                }
                p.Age += Time.deltaTime;
                if (p.PullToPortal)
                {
                    p.Go.transform.position = Vector3.MoveTowards(p.Go.transform.position, portalPos, Time.deltaTime * 6.5f);
                }
                else
                {
                    p.Go.transform.position += p.Vel * Time.deltaTime;
                }
                float alpha = Mathf.Clamp01(1f - (p.Age / p.Life));
                if (p.Sr != null)
                {
                    var c = p.Sr.color;
                    c.a = alpha;
                    p.Sr.color = c;
                }
                if (p.Age >= p.Life)
                {
                    Destroy(p.Go);
                    _particles.RemoveAt(i);
                }
            }
        }

        private void ClearAllParticles()
        {
            for (int i = 0; i < _particles.Count; i++)
            {
                if (_particles[i].Go != null) Destroy(_particles[i].Go);
            }
            _particles.Clear();
        }

        private void TriggerShake(float duration, float magnitude)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
            _shakeMag = Mathf.Max(_shakeMag, magnitude);
        }

        private void UpdateCameraShake()
        {
            if (mainCamera == null) return;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                Vector2 jitter = Random.insideUnitCircle * _shakeMag;
                mainCamera.transform.position = _camBasePos + new Vector3(jitter.x, jitter.y, 0f);
            }
            else
            {
                mainCamera.transform.position = _camBasePos;
            }
        }

        private void SetCaption(string msg)
        {
            if (captionText == null) return;
            captionText.text = msg;
            captionText.gameObject.SetActive(!string.IsNullOrEmpty(msg));
        }

        private static void SetOverlayAlpha(Image img, float a)
        {
            if (img == null) return;
            var c = img.color;
            c.a = a;
            img.color = c;
            img.raycastTarget = a > 0.2f;
        }

        private static IEnumerator FadeOverlay(Image img, float from, float to, float dur)
        {
            if (img == null) yield break;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                SetOverlayAlpha(img, Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / dur)));
                yield return null;
            }
            SetOverlayAlpha(img, to);
        }
    }
}
