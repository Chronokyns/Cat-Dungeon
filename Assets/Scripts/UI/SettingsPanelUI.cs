using UnityEngine;
using UnityEngine.UI;

namespace PawsAndPanic
{
    /// <summary>
    /// Reusable Settings Panel for both Main Menu and Pause Menu.
    /// Controls Master, Music, SFX, and Dungeon Ambience volumes, Mute, and Fullscreen.
    /// </summary>
    public class SettingsPanelUI : MonoBehaviour
    {
        [Header("Sliders")]
        public Slider masterSlider;
        public Slider bgmSlider;
        public Slider sfxSlider;
        public Slider ambienceSlider;

        [Header("Value Labels")]
        public Text masterValueText;
        public Text bgmValueText;
        public Text sfxValueText;
        public Text ambienceValueText;

        [Header("Toggles & Buttons")]
        public Text muteButtonText;
        public Text fullscreenButtonText;

        private bool _isRefreshing;

        private void OnEnable()
        {
            BindListeners();
            RefreshFromSettings();
        }

        private void BindListeners()
        {
            if (masterSlider != null)
            {
                masterSlider.onValueChanged.RemoveListener(OnMasterChanged);
                masterSlider.onValueChanged.AddListener(OnMasterChanged);
            }
            if (bgmSlider != null)
            {
                bgmSlider.onValueChanged.RemoveListener(OnBgmChanged);
                bgmSlider.onValueChanged.AddListener(OnBgmChanged);
            }
            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
                sfxSlider.onValueChanged.AddListener(OnSfxChanged);
            }
            if (ambienceSlider != null)
            {
                ambienceSlider.onValueChanged.RemoveListener(OnAmbienceChanged);
                ambienceSlider.onValueChanged.AddListener(OnAmbienceChanged);
            }
        }

        public void RefreshFromSettings()
        {
            _isRefreshing = true;
            var sm = SoundManager.Instance;
            float master = sm != null ? sm.MasterVolume : PlayerPrefs.GetFloat("Audio_Master", 0.85f);
            float bgm = sm != null ? sm.BgmVolume : PlayerPrefs.GetFloat("Audio_Bgm", 0.65f);
            float sfx = sm != null ? sm.SfxVolume : PlayerPrefs.GetFloat("Audio_Sfx", 0.80f);
            float amb = sm != null ? sm.AmbienceVolume : PlayerPrefs.GetFloat("Audio_Ambience", 0.55f);
            bool muted = sm != null ? sm.IsMuted : (PlayerPrefs.GetInt("Audio_Muted", 0) == 1);

            if (masterSlider != null) masterSlider.value = master;
            if (bgmSlider != null) bgmSlider.value = bgm;
            if (sfxSlider != null) sfxSlider.value = sfx;
            if (ambienceSlider != null) ambienceSlider.value = amb;

            UpdateLabels(master, bgm, sfx, amb, muted);
            _isRefreshing = false;
        }

        private void OnMasterChanged(float val)
        {
            if (_isRefreshing) return;
            SoundManager.Instance?.SetMasterVolume(val);
            if (masterValueText != null) masterValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        private void OnBgmChanged(float val)
        {
            if (_isRefreshing) return;
            SoundManager.Instance?.SetBgmVolume(val);
            if (bgmValueText != null) bgmValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        private void OnSfxChanged(float val)
        {
            if (_isRefreshing) return;
            SoundManager.Instance?.SetSfxVolume(val);
            if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        private void OnAmbienceChanged(float val)
        {
            if (_isRefreshing) return;
            SoundManager.Instance?.SetAmbienceVolume(val);
            if (ambienceValueText != null) ambienceValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        public void OnToggleMuteClicked()
        {
            GameManager.Instance?.ToggleMute();
            RefreshFromSettings();
            SoundManager.Instance?.PlaySfx(SfxType.FishPickup, 0.55f);
        }

        public void OnToggleFullscreenClicked()
        {
            Screen.fullScreen = !Screen.fullScreen;
            RefreshFromSettings();
            SoundManager.Instance?.PlaySfx(SfxType.DialogueBlip, 0.65f);
        }

        public void OnTestSfxClicked()
        {
            SoundManager.Instance?.PlaySfx(SfxType.CatMeowAlert, 0.85f);
        }

        public void OnCloseClicked()
        {
            gameObject.SetActive(false);
        }

        private void UpdateLabels(float master, float bgm, float sfx, float amb, bool muted)
        {
            if (masterValueText != null) masterValueText.text = $"{Mathf.RoundToInt(master * 100f)}%";
            if (bgmValueText != null) bgmValueText.text = $"{Mathf.RoundToInt(bgm * 100f)}%";
            if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(sfx * 100f)}%";
            if (ambienceValueText != null) ambienceValueText.text = $"{Mathf.RoundToInt(amb * 100f)}%";
            if (muteButtonText != null) muteButtonText.text = muted ? "MUTE ALL: ON" : "MUTE ALL: OFF";
            if (fullscreenButtonText != null) fullscreenButtonText.text = Screen.fullScreen ? "DISPLAY: FULLSCREEN" : "DISPLAY: WINDOWED";
        }
    }
}
