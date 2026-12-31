using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace PawsAndPanic
{
    /// <summary>
    /// Clean, readable in-game HUD and Pause / Settings / Death / Victory overlays for PAWS & PANIC.
    /// Displays Max's 3-heart health (up to 4 with Golden Cat Collar), Fish Treats, Score,
    /// Dungeon Gear & Catnip Elixir counter, active Catnip Frenzy gauge, optional interaction prompts,
    /// Stage Banner, and Cerberus's Boss Health Bar.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [Header("Sprites")]
        public Sprite heartFullSprite;
        public Sprite heartEmptySprite;
        public Sprite fishSprite;
        public Sprite maxPortraitSprite;

        [Header("HUD References (Wired by Builder)")]
        public Image[] heartImages;
        public Text fishText;
        public Text scoreText;
        public Text bannerText;
        public GameObject bossBarRoot;
        public Image bossBarFill;
        public Text bossNameText;

        [Header("Catnip Frenzy Gauge & Interaction Prompt")]
        public GameObject catnipBarRoot;
        public Image catnipBarFill;
        public Text catnipBarLabel;
        public GameObject interactionPromptRoot;
        public Text interactionPromptText;

        [Header("Dungeon Gear Tray")]
        public Image collarIcon;
        public Image clawCharmIcon;
        public Image scarfIcon;
        public Image catnipIcon;
        public Text catnipCountText;

        [Header("Overlay Panels")]
        public GameObject pausePanel;
        public GameObject pauseSettingsPanel;
        public GameObject gameOverPanel;
        public Text gameOverStatsText;
        public GameObject victoryPanel;
        public Text victoryStatsText;

        private float _bannerTimer;
        private string _worldPrompt = string.Empty;
        private bool _catnipActive;

        private void Start()
        {
            if (bannerText != null) bannerText.gameObject.SetActive(false);
            if (catnipBarRoot != null) catnipBarRoot.SetActive(false);
            if (interactionPromptRoot != null) interactionPromptRoot.SetActive(false);
            if (pauseSettingsPanel != null) pauseSettingsPanel.SetActive(false);

            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnHealthChanged += UpdateHearts;
                gm.OnScoreOrFishChanged += UpdateScoreAndFish;
                gm.OnGameStateChanged += UpdateStatePanels;
                gm.OnBossHealthUpdated += UpdateBossBar;
                gm.OnBannerMessage += ShowBanner;
                gm.OnGearChanged += UpdateGearTray;
                gm.OnInteractionPromptChanged += HandleWorldPromptChanged;
                gm.OnCatnipStatusChanged += UpdateCatnipBar;

                UpdateHearts(gm.CurrentHealth, gm.CurrentMaxHealth);
                UpdateScoreAndFish(gm.FishCount, gm.Score);
                UpdateGearTray();
                UpdateStatePanels(gm.CurrentState);
                RefreshInteractionPrompt();

                if (!string.IsNullOrEmpty(gm.CurrentStageTitle))
                {
                    ShowBanner(gm.CurrentStageTitle);
                }
            }

            if (bossBarRoot != null) bossBarRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnHealthChanged -= UpdateHearts;
                gm.OnScoreOrFishChanged -= UpdateScoreAndFish;
                gm.OnGameStateChanged -= UpdateStatePanels;
                gm.OnBossHealthUpdated -= UpdateBossBar;
                gm.OnBannerMessage -= ShowBanner;
                gm.OnGearChanged -= UpdateGearTray;
                gm.OnInteractionPromptChanged -= HandleWorldPromptChanged;
                gm.OnCatnipStatusChanged -= UpdateCatnipBar;
            }
        }

        private void Update()
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= Time.unscaledDeltaTime;
                if (bannerText != null)
                {
                    var c = bannerText.color;
                    c.a = Mathf.Clamp01(_bannerTimer);
                    bannerText.color = c;
                    if (_bannerTimer <= 0f) bannerText.gameObject.SetActive(false);
                }
            }

            // Gentle low-health heart pulse when Max is down to 1 Heart!
            var gm = GameManager.Instance;
            if (gm != null && gm.CurrentState == GameState.Playing && gm.CurrentHealth == 1 && heartImages != null && heartImages.Length > 0 && heartImages[0] != null)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.10f;
                heartImages[0].rectTransform.localScale = new Vector3(s, s, 1f);
            }
            else if (heartImages != null && heartImages.Length > 0 && heartImages[0] != null)
            {
                heartImages[0].rectTransform.localScale = Vector3.one;
            }

            var kb = Keyboard.current;
            if (kb != null && gm != null)
            {
                var st = gm.CurrentState;
                if (st == GameState.GameOver && (kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                {
                    OnRespawnCheckpointClicked();
                }
                else if (st == GameState.Victory && kb.enterKey.wasPressedThisFrame)
                {
                    OnPlayAgainClicked();
                }
            }
        }

        private void UpdateHearts(int current, int max)
        {
            if (heartImages == null) return;
            for (int i = 0; i < heartImages.Length; i++)
            {
                if (heartImages[i] == null) continue;
                bool unlocked = i < max;
                heartImages[i].gameObject.SetActive(unlocked);
                if (!unlocked) continue;

                bool full = i < current;
                if (heartFullSprite != null && heartEmptySprite != null)
                {
                    heartImages[i].sprite = full ? heartFullSprite : heartEmptySprite;
                }
                heartImages[i].color = full ? Color.white : new Color(0.55f, 0.55f, 0.65f, 0.72f);
            }
            RefreshInteractionPrompt();
        }

        private void UpdateGearTray()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            Color dim = new Color(0.35f, 0.35f, 0.42f, 0.42f);
            if (collarIcon != null) collarIcon.color = gm.HasCatCollar ? Color.white : dim;
            if (clawCharmIcon != null) clawCharmIcon.color = gm.HasClawCharm ? Color.white : dim;
            if (scarfIcon != null) scarfIcon.color = gm.HasSwiftScarf ? Color.white : dim;
            if (catnipIcon != null) catnipIcon.color = gm.CatnipElixirCount > 0 ? Color.white : dim;
            if (catnipCountText != null) catnipCountText.text = $"x{gm.CatnipElixirCount} [E]";
            RefreshInteractionPrompt();
        }

        private void UpdateCatnipBar(float remaining, float maxDuration, bool hasShield)
        {
            _catnipActive = remaining > 0.01f;
            if (catnipBarRoot != null) catnipBarRoot.SetActive(_catnipActive);
            if (_catnipActive)
            {
                float ratio = maxDuration > 0.01f ? Mathf.Clamp01(remaining / maxDuration) : 0f;
                if (catnipBarFill != null)
                {
                    var rt = catnipBarFill.rectTransform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = new Vector2(ratio, 1f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
                if (catnipBarLabel != null)
                {
                    string shieldTag = hasShield ? "  |  SHIELD READY" : "";
                    catnipBarLabel.text = $"CATNIP FRENZY  {remaining:0.0}s{shieldTag}";
                }
            }
            RefreshInteractionPrompt();
        }

        private void HandleWorldPromptChanged(string prompt)
        {
            _worldPrompt = prompt ?? string.Empty;
            RefreshInteractionPrompt();
        }

        private void RefreshInteractionPrompt()
        {
            if (interactionPromptRoot == null || interactionPromptText == null) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing)
            {
                interactionPromptRoot.SetActive(false);
                return;
            }

            string shown = _worldPrompt;
            if (string.IsNullOrEmpty(shown) && !_catnipActive && gm.CatnipElixirCount > 0 && gm.CurrentHealth <= 1)
            {
                shown = "LOW HEALTH! PRESS [E] TO USE CATNIP (+1 HEART & SHIELD)";
            }

            bool hasPrompt = !string.IsNullOrEmpty(shown);
            interactionPromptRoot.SetActive(hasPrompt);
            if (hasPrompt) interactionPromptText.text = shown;
        }

        private void UpdateScoreAndFish(int fish, int score)
        {
            if (fishText != null) fishText.text = $"x {fish}";
            if (scoreText != null) scoreText.text = $"SCORE: {score:D5}";
        }

        private void UpdateBossBar(string bossName, float currentHp, float maxHp, bool visible)
        {
            if (bossBarRoot != null) bossBarRoot.SetActive(visible);
            if (!visible) return;
            if (bossNameText != null) bossNameText.text = bossName;
            if (bossBarFill != null)
            {
                float ratio = maxHp > 0f ? Mathf.Clamp01(currentHp / maxHp) : 0f;
                bossBarFill.fillAmount = ratio;
                var rt = bossBarFill.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = new Vector2(ratio, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
        }

        private void ShowBanner(string message)
        {
            if (bannerText == null) return;
            bannerText.text = message;
            var c = bannerText.color;
            c.a = 1f;
            bannerText.color = c;
            bannerText.gameObject.SetActive(true);
            _bannerTimer = 3.2f;
        }

        private void UpdateStatePanels(GameState state)
        {
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (pauseSettingsPanel != null && state != GameState.Paused) pauseSettingsPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);
            if (victoryPanel != null) victoryPanel.SetActive(state == GameState.Victory);
            RefreshInteractionPrompt();

            var gm = GameManager.Instance;
            if (state == GameState.GameOver && gameOverStatsText != null && gm != null)
            {
                string cpNote = gm.HasCheckpoint ? "Respawn at your last lit Checkpoint Lantern!" : "Respawn at the entrance of this dungeon area.";
                gameOverStatsText.text =
                    $"{cpNote}\n" +
                    $"Fish Treats: {gm.FishCount}   |   Score: {gm.Score}   |   Catnip: {gm.CatnipElixirCount}";
            }

            if (state == GameState.Victory && victoryStatsText != null && gm != null)
            {
                int gearFound = (gm.HasCatCollar ? 1 : 0)
                              + (gm.HasClawCharm ? 1 : 0)
                              + (gm.HasSwiftScarf ? 1 : 0);
                victoryStatsText.text =
                    $"Max defeated Cerberus and found the way back home!\n\n" +
                    $"Dungeon Gear Found: {gearFound}/3   |   Fish Treats: {gm.FishCount}\n" +
                    $"Final Score: {gm.Score}";
            }
        }

        public void OnResumeClicked() => GameManager.Instance?.ResumeGame();
        public void OnRespawnCheckpointClicked() => GameManager.Instance?.RestartFromCheckpoint();
        public void OnRetryClicked() => GameManager.Instance?.RestartCurrentLevel();
        public void OnPlayAgainClicked() => GameManager.Instance?.StartNewGame();
        public void OnMainMenuClicked() => GameManager.Instance?.ReturnToMainMenu();

        public void OnTogglePauseSettingsClicked()
        {
            if (pauseSettingsPanel != null)
            {
                pauseSettingsPanel.SetActive(!pauseSettingsPanel.activeSelf);
                SoundManager.Instance?.PlaySfx(SfxType.DialogueBlip, 0.6f);
            }
        }
    }
}
