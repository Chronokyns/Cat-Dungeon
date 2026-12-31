using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PawsAndPanic
{
    public enum DialogueSpeaker
    {
        Max,
        Dog,
        Chicken,
        Rat,
        Cerberus
    }

    [Serializable]
    public struct DialogueLine
    {
        public DialogueSpeaker speaker;
        public string speakerName;
        [TextArea(2, 4)]
        public string text;

        public DialogueLine(DialogueSpeaker speaker, string speakerName, string text)
        {
            this.speaker = speaker;
            this.speakerName = speakerName;
            this.text = text;
        }
    }

    /// <summary>
    /// Charming portrait dialogue box controller for Max and Dungeon Bosses.
    /// Supports typewriter reveal, voice blips, Space/Enter/Click advance, and clean pause/resume.
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        [Header("UI Wiring")]
        public GameObject dialoguePanelRoot;
        public Image portraitImage;
        public Text speakerNameText;
        public Text dialogueBodyText;
        public Text continuePromptText;

        [Header("Speaker Portraits")]
        public Sprite maxPortrait;
        public Sprite dogPortrait;
        public Sprite chickenPortrait;
        public Sprite ratPortrait;
        public Sprite cerberusPortrait;

        [Header("Typewriter")]
        public float charsPerSecond = 44f;

        public bool IsDialogueActive { get; private set; }

        private DialogueLine[] _lines;
        private int _lineIndex;
        private float _visibleCharFloat;
        private int _lastBlipChar;
        private bool _lineFullyRevealed;
        private Action _onComplete;
        private float _inputLockTimer;
        private bool _closeUpActive;
        private float _savedCamOrthoSize = 6.2f;
        private Vector3 _savedCamPos;
        private Camera _zoomCam;

        private void Awake()
        {
            Instance = this;
            if (dialoguePanelRoot != null) dialoguePanelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void StartDialogue(DialogueLine[] lines, Action onComplete = null, bool closeUpFocus = false)
        {
            if (lines == null || lines.Length == 0)
            {
                onComplete?.Invoke();
                return;
            }

            _lines = lines;
            _lineIndex = 0;
            _onComplete = onComplete;
            IsDialogueActive = true;
            _inputLockTimer = 0.18f;
            _closeUpActive = closeUpFocus;

            if (_closeUpActive)
            {
                _zoomCam = Camera.main;
                if (_zoomCam != null)
                {
                    _savedCamOrthoSize = _zoomCam.orthographicSize;
                    _savedCamPos = _zoomCam.transform.position;
                }
            }

            Time.timeScale = 0f;
            if (dialoguePanelRoot != null) dialoguePanelRoot.SetActive(true);
            ShowCurrentLine();
        }

        private void Update()
        {
            if (!IsDialogueActive) return;

            float dt = Time.unscaledDeltaTime;
            if (_inputLockTimer > 0f) _inputLockTimer -= dt;

            // Dramatic close-up zoom onto Max during close-up story dialogues!
            if (_closeUpActive && _zoomCam != null)
            {
                _zoomCam.orthographicSize = Mathf.Lerp(_zoomCam.orthographicSize, 3.65f, dt * 6.5f);
                var player = FindAnyObjectByType<MaxPlayerController>();
                if (player != null)
                {
                    Vector3 targetPos = new Vector3(player.transform.position.x + 0.35f, player.transform.position.y + 0.45f, _savedCamPos.z);
                    _zoomCam.transform.position = Vector3.Lerp(_zoomCam.transform.position, targetPos, dt * 6.5f);
                }
            }

            if (!_lineFullyRevealed && _lines != null && _lineIndex < _lines.Length)
            {
                string full = _lines[_lineIndex].text ?? string.Empty;
                _visibleCharFloat += charsPerSecond * dt;
                int count = Mathf.Min(full.Length, Mathf.FloorToInt(_visibleCharFloat));

                if (dialogueBodyText != null) dialogueBodyText.text = full.Substring(0, count);

                if (count - _lastBlipChar >= 3)
                {
                    _lastBlipChar = count;
                    SoundManager.Instance?.PlaySfx(SfxType.DialogueBlip, 0.45f);
                }

                if (count >= full.Length)
                {
                    _lineFullyRevealed = true;
                    if (continuePromptText != null) continuePromptText.gameObject.SetActive(true);
                }
            }

            if (_inputLockTimer > 0f) return;

            bool advance = false;
            bool skipAll = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                advance |= kb.spaceKey.wasPressedThisFrame
                        || kb.enterKey.wasPressedThisFrame
                        || kb.eKey.wasPressedThisFrame
                        || kb.jKey.wasPressedThisFrame;
                skipAll |= kb.escapeKey.wasPressedThisFrame;
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                advance |= mouse.leftButton.wasPressedThisFrame;
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                advance |= pad.buttonSouth.wasPressedThisFrame;
                skipAll |= pad.startButton.wasPressedThisFrame;
            }

            if (skipAll)
            {
                EndDialogue();
            }
            else if (advance)
            {
                OnAdvancePressed();
            }
        }

        public void OnAdvancePressed()
        {
            if (!IsDialogueActive || _lines == null) return;

            if (!_lineFullyRevealed)
            {
                _lineFullyRevealed = true;
                if (dialogueBodyText != null && _lineIndex < _lines.Length)
                {
                    dialogueBodyText.text = _lines[_lineIndex].text;
                }
                if (continuePromptText != null) continuePromptText.gameObject.SetActive(true);
                return;
            }

            _lineIndex++;
            if (_lineIndex >= _lines.Length)
            {
                EndDialogue();
            }
            else
            {
                ShowCurrentLine();
            }
        }

        private void ShowCurrentLine()
        {
            var line = _lines[_lineIndex];
            _visibleCharFloat = 0f;
            _lastBlipChar = 0;
            _lineFullyRevealed = false;

            if (speakerNameText != null)
            {
                speakerNameText.text = line.speakerName;
                speakerNameText.color = GetSpeakerColor(line.speaker);
            }
            if (portraitImage != null)
            {
                portraitImage.sprite = GetSpeakerPortrait(line.speaker);
                portraitImage.enabled = portraitImage.sprite != null;
            }
            if (dialogueBodyText != null) dialogueBodyText.text = string.Empty;
            if (continuePromptText != null) continuePromptText.gameObject.SetActive(false);

            SoundManager.Instance?.PlaySfx(SfxType.DialogueBlip, 0.65f);
        }

        private void EndDialogue()
        {
            IsDialogueActive = false;
            if (dialoguePanelRoot != null) dialoguePanelRoot.SetActive(false);

            if (_closeUpActive && _zoomCam != null)
            {
                _zoomCam.orthographicSize = _savedCamOrthoSize;
                _zoomCam.transform.position = _savedCamPos;
                _closeUpActive = false;
            }

            if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing)
            {
                Time.timeScale = 1f;
            }

            var cb = _onComplete;
            _onComplete = null;
            cb?.Invoke();
        }

        private Sprite GetSpeakerPortrait(DialogueSpeaker speaker)
        {
            return speaker switch
            {
                DialogueSpeaker.Max => maxPortrait,
                DialogueSpeaker.Dog => dogPortrait,
                DialogueSpeaker.Chicken => chickenPortrait,
                DialogueSpeaker.Rat => ratPortrait,
                DialogueSpeaker.Cerberus => cerberusPortrait,
                _ => maxPortrait
            };
        }

        private static Color GetSpeakerColor(DialogueSpeaker speaker)
        {
            return speaker switch
            {
                DialogueSpeaker.Max => new Color(1f, 0.86f, 0.32f),
                DialogueSpeaker.Dog => new Color(1f, 0.62f, 0.35f),
                DialogueSpeaker.Chicken => new Color(1f, 0.45f, 0.45f),
                DialogueSpeaker.Rat => new Color(0.76f, 0.62f, 1f),
                DialogueSpeaker.Cerberus => new Color(1f, 0.32f, 0.32f),
                _ => Color.white
            };
        }
    }
}
