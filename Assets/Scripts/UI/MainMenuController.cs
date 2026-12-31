using UnityEngine;
using UnityEngine.UI;

namespace PawsAndPanic
{
    /// <summary>
    /// Interactive Main Menu controller for PAWS & PANIC.
    /// Provides New Game, Continue (when save data exists), Settings (audio/display), How to Play,
    /// quick Area Select, and Exit.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Buttons & Labels")]
        public Button continueButton;
        public Text continueButtonLabel;
        public Text muteButtonLabel;

        [Header("Modals & Visuals")]
        public GameObject settingsPanel;
        public GameObject controlsPanel;
        public Transform floatingMaxPreview;

        private Vector3 _previewBasePos;

        private void Start()
        {
            if (floatingMaxPreview != null) _previewBasePos = floatingMaxPreview.localPosition;
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);

            RefreshContinueButton();
            RefreshMuteLabel();
        }

        private void Update()
        {
            if (floatingMaxPreview != null)
            {
                float bob = Mathf.Sin(Time.time * 3.2f) * 10f;
                floatingMaxPreview.localPosition = _previewBasePos + new Vector3(0f, bob, 0f);
            }
        }

        private void RefreshContinueButton()
        {
            bool hasSave = GameManager.Instance != null && GameManager.Instance.HasSaveData;
            if (continueButton != null)
            {
                continueButton.interactable = hasSave;
                var img = continueButton.GetComponent<Image>();
                if (img != null)
                {
                    img.color = hasSave
                        ? new Color(0.22f, 0.58f, 0.42f, 1f)
                        : new Color(0.22f, 0.24f, 0.30f, 0.65f);
                }
            }
            if (continueButtonLabel != null)
            {
                continueButtonLabel.text = hasSave
                    ? $"CONTINUE ({GameManager.Instance.SavedAreaLabel})"
                    : "CONTINUE (NO SAVE)";
                continueButtonLabel.color = hasSave ? Color.white : new Color(0.65f, 0.68f, 0.76f, 0.85f);
            }
        }

        public void OnStartAdventureClicked()
        {
            SoundManager.Instance?.PlaySfx(SfxType.FishPickup, 0.7f);
            GameManager.Instance?.StartNewGame();
        }

        public void OnContinueClicked()
        {
            if (GameManager.Instance != null && GameManager.Instance.HasSaveData)
            {
                SoundManager.Instance?.PlaySfx(SfxType.PortalActivate, 0.65f);
                GameManager.Instance.ContinueSavedGame();
            }
        }

        public void OnToggleSettingsClicked()
        {
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (settingsPanel != null)
            {
                bool show = !settingsPanel.activeSelf;
                settingsPanel.SetActive(show);
                SoundManager.Instance?.PlaySfx(SfxType.DialogueBlip, 0.6f);
            }
        }

        public void OnToggleControlsClicked()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (controlsPanel != null)
            {
                controlsPanel.SetActive(!controlsPanel.activeSelf);
                SoundManager.Instance?.PlaySfx(SfxType.DialogueBlip, 0.6f);
            }
        }

        public void OnStage1Clicked() => GameManager.Instance?.LoadLevel(GameManager.SceneArea1);
        public void OnStage2Clicked() => GameManager.Instance?.LoadLevel(GameManager.SceneArea2);
        public void OnStage3Clicked() => GameManager.Instance?.LoadLevel(GameManager.SceneArea3);
        public void OnStage4Clicked() => GameManager.Instance?.LoadLevel(GameManager.SceneArea4);
        public void OnStage5Clicked() => GameManager.Instance?.LoadLevel(GameManager.SceneArea5);

        public void OnToggleMuteClicked()
        {
            GameManager.Instance?.ToggleMute();
            RefreshMuteLabel();
        }

        public void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void RefreshMuteLabel()
        {
            if (muteButtonLabel != null && GameManager.Instance != null)
            {
                muteButtonLabel.text = GameManager.Instance.IsMuted ? "AUDIO: OFF" : "AUDIO: ON";
            }
        }
    }
}
