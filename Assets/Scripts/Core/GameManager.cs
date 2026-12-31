using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PawsAndPanic
{
    public enum GameState
    {
        MainMenu,
        Cutscene,
        Playing,
        Paused,
        GameOver,
        Victory
    }

    public enum DungeonGearType
    {
        CatCollar,    // +1 Max Heart (3 -> 4) & +12% agility
        ClawCharm,    // Paw Swipe deals +1 bonus damage & larger golden arc
        SwiftScarf,   // -40% Dash & Roll cooldowns + longer dash burst
        CatnipElixir  // Consumable (press E / Q): Heals +1 Heart, grants Catnip Shield, +1 Damage, Daze & Speed!
    }

    /// <summary>
    /// Persistent central game state manager for PAWS & PANIC.
    /// Tracks Max's 3-heart health (4 with Golden Cat Collar), fish treats, score, checkpoints,
    /// PlayerPrefs save/continue progress, collected dungeon gear, Catnip Elixirs, and smooth transitions.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const string SceneMainMenu = "MainMenu";
        public const string SceneIntroCutscene = "IntroCutscene";
        public const string SceneArea1 = "Area1_ForgottenEntrance";
        public const string SceneArea2 = "Area2_SunkenAqueduct";
        public const string SceneArea3 = "Area3_CrystalCatacombs";
        public const string SceneArea4 = "Area4_IronPrison";
        public const string SceneArea5 = "Area5_CerberusSanctum";

        // Legacy aliases for backwards compatibility
        public const string SceneLevel1 = SceneArea1;
        public const string SceneLevel2 = SceneArea2;
        public const string SceneLevel3 = SceneArea5;

        public static readonly string[] LevelOrder =
        {
            SceneArea1,
            SceneArea2,
            SceneArea3,
            SceneArea4,
            SceneArea5
        };

        // 3-heart base health display, expandable to 4 hearts with the Golden Cat Collar!
        public const int BaseMaxPlayerHealth = 3;
        public const int MaxPlayerHealthCap = 4;
        public const int MaxPlayerHealth = BaseMaxPlayerHealth;
        public const int FishPerBonusHeart = 15;
        public const int MaxCatnipElixirs = 5;

        // PlayerPrefs save keys
        private const string SaveKeyHasSave = "PP_HasSave";
        private const string SaveKeyScene = "PP_SavedScene";
        private const string SaveKeyFish = "PP_SavedFish";
        private const string SaveKeyScore = "PP_SavedScore";
        private const string SaveKeyCollar = "PP_SavedCollar";
        private const string SaveKeyClaw = "PP_SavedClaw";
        private const string SaveKeyScarf = "PP_SavedScarf";
        private const string SaveKeyCatnip = "PP_SavedCatnip";
        private const string SaveKeyHasCp = "PP_SavedHasCp";
        private const string SaveKeyCpX = "PP_SavedCpX";
        private const string SaveKeyCpY = "PP_SavedCpY";

        [Header("Runtime State")]
        public GameState CurrentState { get; private set; } = GameState.Playing;
        public int CurrentHealth { get; private set; } = BaseMaxPlayerHealth;
        public int CurrentMaxHealth => HasCatCollar ? MaxPlayerHealthCap : BaseMaxPlayerHealth;
        public int FishCount { get; private set; }
        public int Score { get; private set; }
        public int CurrentLevelIndex { get; private set; }
        public string CurrentStageTitle { get; private set; } = string.Empty;
        public bool HasCheckpoint { get; private set; }
        public Vector3 ActiveCheckpointPosition { get; private set; }
        public string ActiveInteractionPrompt { get; private set; } = string.Empty;

        [Header("Dungeon Gear & Items")]
        public bool HasCatCollar { get; private set; }
        public bool HasClawCharm { get; private set; }
        public bool HasSwiftScarf { get; private set; }
        public int CatnipElixirCount { get; private set; } = 1;

        public bool HasSaveData => PlayerPrefs.GetInt(SaveKeyHasSave, 0) == 1 &&
                                   !string.IsNullOrEmpty(PlayerPrefs.GetString(SaveKeyScene, string.Empty));

        public string SavedAreaLabel => GetShortAreaLabel(PlayerPrefs.GetString(SaveKeyScene, SceneArea1));

        // Events for HUD and gameplay decoupling
        public event Action<int, int> OnHealthChanged;
        public event Action<int, int> OnScoreOrFishChanged;
        public event Action<GameState> OnGameStateChanged;
        public event Action<string, float, float, bool> OnBossHealthUpdated;
        public event Action<string> OnBannerMessage;
        public event Action OnGearChanged;
        public event Action<string> OnInteractionPromptChanged;
        public event Action<float, float, bool> OnCatnipStatusChanged;

        public bool IsMuted => SoundManager.Instance != null && SoundManager.Instance.IsMuted;

        private readonly HashSet<string> _seenDialogues = new HashSet<string>();
        private bool _preserveCheckpointOnNextLoad;

        public bool HasSeenDialogue(string id) => !string.IsNullOrEmpty(id) && _seenDialogues.Contains(id);
        public void MarkDialogueSeen(string id) { if (!string.IsNullOrEmpty(id)) _seenDialogues.Add(id); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureBootstrap()
        {
            if (Instance == null)
            {
                var go = new GameObject("GameManager");
                go.AddComponent<GameManager>();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (GetComponent<SoundManager>() == null)
            {
                gameObject.AddComponent<SoundManager>();
            }
            ScreenTransitionOverlay.EnsureInstance();

            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Time.timeScale = 1f;
            ActiveInteractionPrompt = string.Empty;
            OnInteractionPromptChanged?.Invoke(string.Empty);
            OnCatnipStatusChanged?.Invoke(0f, 1f, false);

            if (!_preserveCheckpointOnNextLoad)
            {
                HasCheckpoint = false;
            }
            _preserveCheckpointOnNextLoad = false;

            if (scene.name == SceneMainMenu)
            {
                SetState(GameState.MainMenu);
                SoundManager.Instance?.PlayMusic(MusicTrack.Menu);
                SoundManager.Instance?.SetDungeonAmbience(false);
                return;
            }

            if (scene.name == SceneIntroCutscene)
            {
                SetState(GameState.Cutscene);
                SoundManager.Instance?.PlayMusic(MusicTrack.CutsceneCozy);
                SoundManager.Instance?.SetDungeonAmbience(false);
                return;
            }

            CurrentLevelIndex = Array.IndexOf(LevelOrder, scene.name);
            if (CurrentLevelIndex < 0) CurrentLevelIndex = 0;

            if (CurrentHealth <= 0 || CurrentHealth > CurrentMaxHealth)
            {
                CurrentHealth = CurrentMaxHealth;
            }

            SetState(GameState.Playing);
            OnHealthChanged?.Invoke(CurrentHealth, CurrentMaxHealth);
            OnScoreOrFishChanged?.Invoke(FishCount, Score);
            OnGearChanged?.Invoke();
            OnBossHealthUpdated?.Invoke(string.Empty, 0f, 1f, false);

            SoundManager.Instance?.PlayMusic(MusicTrack.Dungeon);
            SoundManager.Instance?.SetDungeonAmbience(true);

            CurrentStageTitle = GetFullAreaTitle(scene.name);
            ShowBanner(CurrentStageTitle);
            SaveProgress(scene.name);
        }

        public static string GetFullAreaTitle(string sceneName)
        {
            return sceneName switch
            {
                SceneArea1 => "AREA 1: THE FORGOTTEN ENTRANCE",
                SceneArea2 => "AREA 2: THE SUNKEN AQUEDUCT",
                SceneArea3 => "AREA 3: THE CRYSTAL CATACOMBS",
                SceneArea4 => "AREA 4: THE IRON PRISON",
                SceneArea5 => "AREA 5: CERBERUS'S SANCTUM",
                _ => "PAWS & PANIC"
            };
        }

        public static string GetShortAreaLabel(string sceneName)
        {
            return sceneName switch
            {
                SceneArea1 => "AREA 1",
                SceneArea2 => "AREA 2",
                SceneArea3 => "AREA 3",
                SceneArea4 => "AREA 4",
                SceneArea5 => "AREA 5 — BOSS",
                _ => "AREA 1"
            };
        }

        public void SaveProgress(string sceneName = null)
        {
            string targetScene = string.IsNullOrEmpty(sceneName) ? SceneManager.GetActiveScene().name : sceneName;
            if (Array.IndexOf(LevelOrder, targetScene) < 0) return;

            PlayerPrefs.SetInt(SaveKeyHasSave, 1);
            PlayerPrefs.SetString(SaveKeyScene, targetScene);
            PlayerPrefs.SetInt(SaveKeyFish, FishCount);
            PlayerPrefs.SetInt(SaveKeyScore, Score);
            PlayerPrefs.SetInt(SaveKeyCollar, HasCatCollar ? 1 : 0);
            PlayerPrefs.SetInt(SaveKeyClaw, HasClawCharm ? 1 : 0);
            PlayerPrefs.SetInt(SaveKeyScarf, HasSwiftScarf ? 1 : 0);
            PlayerPrefs.SetInt(SaveKeyCatnip, CatnipElixirCount);
            PlayerPrefs.SetInt(SaveKeyHasCp, HasCheckpoint ? 1 : 0);
            PlayerPrefs.SetFloat(SaveKeyCpX, ActiveCheckpointPosition.x);
            PlayerPrefs.SetFloat(SaveKeyCpY, ActiveCheckpointPosition.y);
            PlayerPrefs.Save();
        }

        public void StartNewGame()
        {
            _seenDialogues.Clear();
            HasCatCollar = false;
            HasClawCharm = false;
            HasSwiftScarf = false;
            CatnipElixirCount = 1; // Max starts with 1 Catnip Elixir ready to try!
            CurrentHealth = BaseMaxPlayerHealth;
            FishCount = 0;
            Score = 0;
            HasCheckpoint = false;
            _preserveCheckpointOnNextLoad = false;
            CurrentLevelIndex = 0;
            Time.timeScale = 1f;

            TransitionToScene(SceneIntroCutscene, "PAWS & PANIC", "A peaceful afternoon...");
        }

        public void ContinueSavedGame()
        {
            if (!HasSaveData)
            {
                StartNewGame();
                return;
            }

            string savedScene = PlayerPrefs.GetString(SaveKeyScene, SceneArea1);
            if (Array.IndexOf(LevelOrder, savedScene) < 0) savedScene = SceneArea1;

            FishCount = Mathf.Max(0, PlayerPrefs.GetInt(SaveKeyFish, 0));
            Score = Mathf.Max(0, PlayerPrefs.GetInt(SaveKeyScore, 0));
            HasCatCollar = PlayerPrefs.GetInt(SaveKeyCollar, 0) == 1;
            HasClawCharm = PlayerPrefs.GetInt(SaveKeyClaw, 0) == 1;
            HasSwiftScarf = PlayerPrefs.GetInt(SaveKeyScarf, 0) == 1;
            CatnipElixirCount = Mathf.Clamp(PlayerPrefs.GetInt(SaveKeyCatnip, 1), 0, MaxCatnipElixirs);
            CurrentHealth = CurrentMaxHealth;

            bool hadCp = PlayerPrefs.GetInt(SaveKeyHasCp, 0) == 1;
            HasCheckpoint = hadCp;
            if (hadCp)
            {
                ActiveCheckpointPosition = new Vector3(
                    PlayerPrefs.GetFloat(SaveKeyCpX, 2f),
                    PlayerPrefs.GetFloat(SaveKeyCpY, 1.5f),
                    0f);
                _preserveCheckpointOnNextLoad = true;
            }

            // Do not replay first-time intro dialogue when continuing a saved game
            MarkDialogueSeen("Dialogue_Area1Start");

            TransitionToScene(savedScene, GetFullAreaTitle(savedScene), "Resuming adventure...");
        }

        public void CompleteIntroCutscene()
        {
            HasCheckpoint = false;
            _preserveCheckpointOnNextLoad = false;
            CurrentLevelIndex = 0;
            Time.timeScale = 1f;
            TransitionToScene(SceneArea1, GetFullAreaTitle(SceneArea1), "Enter the underground dungeon...");
        }

        public void LoadLevel(string sceneName)
        {
            CurrentHealth = CurrentMaxHealth;
            HasCheckpoint = false;
            _preserveCheckpointOnNextLoad = false;
            Time.timeScale = 1f;
            TransitionToScene(sceneName, GetFullAreaTitle(sceneName), "Exploring the dungeon...");
        }

        public void LoadNextLevelOrVictory()
        {
            int nextIndex = CurrentLevelIndex + 1;
            if (nextIndex < LevelOrder.Length)
            {
                HasCheckpoint = false;
                _preserveCheckpointOnNextLoad = false;
                HealPlayer(1);
                Time.timeScale = 1f;
                string nextScene = LevelOrder[nextIndex];
                TransitionToScene(nextScene, GetFullAreaTitle(nextScene), "Descending deeper...");
            }
            else
            {
                TriggerVictory();
            }
        }

        /// <summary>
        /// Respawns Max at the last activated Checkpoint Lantern in the current area (with full hearts).
        /// Falls back to area start if no checkpoint was lit yet.
        /// </summary>
        public void RestartFromCheckpoint()
        {
            CurrentHealth = CurrentMaxHealth;
            _preserveCheckpointOnNextLoad = HasCheckpoint;
            Time.timeScale = 1f;
            string active = SceneManager.GetActiveScene().name;
            string subtitle = HasCheckpoint ? "Returning to checkpoint..." : "Restarting area...";
            TransitionToScene(active, GetFullAreaTitle(active), subtitle);
        }

        public void RestartCurrentLevel()
        {
            CurrentHealth = CurrentMaxHealth;
            HasCheckpoint = false;
            _preserveCheckpointOnNextLoad = false;
            Time.timeScale = 1f;
            string active = SceneManager.GetActiveScene().name;
            TransitionToScene(active, GetFullAreaTitle(active), "Restarting area...");
        }

        public void ReturnToMainMenu()
        {
            SaveProgress();
            Time.timeScale = 1f;
            _preserveCheckpointOnNextLoad = false;
            TransitionToScene(SceneMainMenu, "", "");
        }

        private void TransitionToScene(string sceneName, string title, string subtitle)
        {
            var overlay = ScreenTransitionOverlay.EnsureInstance();
            if (overlay != null && !overlay.IsTransitioning)
            {
                overlay.TransitionToScene(sceneName, title, subtitle);
            }
            else
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(sceneName);
            }
        }

        public void SetCheckpoint(Vector3 position)
        {
            ActiveCheckpointPosition = position;
            HasCheckpoint = true;
            SaveProgress();
            ShowBanner("CHECKPOINT SAVED!");
        }

        public void GrantDungeonGear(DungeonGearType gear)
        {
            switch (gear)
            {
                case DungeonGearType.CatCollar:
                    if (!HasCatCollar)
                    {
                        HasCatCollar = true;
                        CurrentHealth = Mathf.Min(CurrentMaxHealth, CurrentHealth + 1);
                        OnHealthChanged?.Invoke(CurrentHealth, CurrentMaxHealth);
                    }
                    AddScore(250);
                    ShowBanner("GOT GOLDEN CAT COLLAR! +1 MAX HEART & AGILITY!");
                    break;

                case DungeonGearType.ClawCharm:
                    HasClawCharm = true;
                    AddScore(250);
                    ShowBanner("GOT SHARP CLAW CHARM! PAW SWIPE +1 DAMAGE!");
                    break;

                case DungeonGearType.SwiftScarf:
                    HasSwiftScarf = true;
                    AddScore(250);
                    ShowBanner("GOT SWIFT SCARF! FASTER DASH & ROLL!");
                    break;

                case DungeonGearType.CatnipElixir:
                    CatnipElixirCount = Mathf.Min(MaxCatnipElixirs, CatnipElixirCount + 1);
                    AddScore(150);
                    ShowBanner("GOT CATNIP ELIXIR! PRESS [E] FOR CATNIP FRENZY!");
                    break;
            }

            SaveProgress();
            OnGearChanged?.Invoke();
        }

        public bool TryConsumeCatnipElixir()
        {
            if (CatnipElixirCount <= 0) return false;
            CatnipElixirCount--;
            SaveProgress();
            OnGearChanged?.Invoke();
            return true;
        }

        public void NotifyCatnipStatus(float remaining, float maxDuration, bool hasShield)
        {
            OnCatnipStatusChanged?.Invoke(remaining, maxDuration, hasShield);
        }

        public void SetInteractionPrompt(string prompt)
        {
            ActiveInteractionPrompt = prompt ?? string.Empty;
            OnInteractionPromptChanged?.Invoke(ActiveInteractionPrompt);
        }

        public void ClearInteractionPrompt(string matchingPrompt = null)
        {
            if (!string.IsNullOrEmpty(matchingPrompt) && ActiveInteractionPrompt != matchingPrompt) return;
            ActiveInteractionPrompt = string.Empty;
            OnInteractionPromptChanged?.Invoke(string.Empty);
        }

        public void DamagePlayer(int amount)
        {
            if (CurrentState != GameState.Playing) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - Mathf.Abs(amount));
            OnHealthChanged?.Invoke(CurrentHealth, CurrentMaxHealth);

            if (CurrentHealth <= 0)
            {
                SetState(GameState.GameOver);
                Time.timeScale = 0f;
                SoundManager.Instance?.PlaySfx(SfxType.GameOver);
            }
        }

        public void HealPlayer(int amount)
        {
            CurrentHealth = Mathf.Min(CurrentMaxHealth, CurrentHealth + Mathf.Abs(amount));
            OnHealthChanged?.Invoke(CurrentHealth, CurrentMaxHealth);
        }

        public void AddFishTreat(int value = 1)
        {
            FishCount += value;
            Score += value * 50;

            if (FishCount > 0 && FishCount % FishPerBonusHeart == 0 && CurrentHealth < CurrentMaxHealth)
            {
                HealPlayer(1);
                ShowBanner("15 FISH TREATS! +1 HEART!");
                SoundManager.Instance?.PlaySfx(SfxType.HeartPickup);
            }

            OnScoreOrFishChanged?.Invoke(FishCount, Score);
        }

        public void AddScore(int points)
        {
            Score += points;
            OnScoreOrFishChanged?.Invoke(FishCount, Score);
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                SetState(GameState.Paused);
                Time.timeScale = 0f;
            }
            else if (CurrentState == GameState.Paused)
            {
                SetState(GameState.Playing);
                Time.timeScale = 1f;
            }
        }

        public void ResumeGame()
        {
            if (CurrentState == GameState.Paused)
            {
                SetState(GameState.Playing);
                Time.timeScale = 1f;
            }
        }

        public void TriggerVictory()
        {
            AddScore(1000);
            SetState(GameState.Victory);
            Time.timeScale = 0f;
            SoundManager.Instance?.PlaySfx(SfxType.Victory);
        }

        public void NotifyBossHealth(string bossName, float currentHp, float maxHp, bool visible)
        {
            OnBossHealthUpdated?.Invoke(bossName, currentHp, maxHp, visible);
        }

        public void ShowBanner(string message)
        {
            OnBannerMessage?.Invoke(message);
        }

        public void ToggleMute()
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.SetMuted(!SoundManager.Instance.IsMuted);
            }
        }

        private void SetState(GameState newState)
        {
            CurrentState = newState;
            OnGameStateChanged?.Invoke(CurrentState);
        }
    }
}
