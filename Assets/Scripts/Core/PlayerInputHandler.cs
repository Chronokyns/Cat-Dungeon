using UnityEngine;
using UnityEngine.InputSystem;

namespace PawsAndPanic
{
    /// <summary>
    /// Single centralized Unity Input System reader for Max's controls.
    /// Move: A/D or Arrows | Jump: Space/W/Up | Paw Swipe: J/Z/F/LeftClick
    /// Dash: Shift/K/X/RightClick | Roll: C/Ctrl/L/S+Shift | Catnip Elixir: E/Q | Pause: Esc/P | Mute: M
    /// </summary>
    public class PlayerInputHandler : MonoBehaviour
    {
        public float MoveX { get; private set; }
        public bool WalkModifierHeld { get; private set; }
        public bool JumpPressedThisFrame { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool AttackPressedThisFrame { get; private set; }
        public bool DashPressedThisFrame { get; private set; }
        public bool RollPressedThisFrame { get; private set; }
        public bool UseItemPressedThisFrame { get; private set; }
        public bool PausePressedThisFrame { get; private set; }
        public bool MutePressedThisFrame { get; private set; }

        private void Update()
        {
            float move = 0f;
            bool walkHeld = false;
            bool jumpDown = false;
            bool jumpHeld = false;
            bool attackDown = false;
            bool dashDown = false;
            bool rollDown = false;
            bool useItemDown = false;
            bool pauseDown = false;
            bool muteDown = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move += 1f;
                walkHeld |= kb.leftAltKey.isPressed || kb.rightAltKey.isPressed;

                jumpDown |= kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
                jumpHeld |= kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed;

                attackDown |= kb.jKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame;

                bool downHeld = kb.sKey.isPressed || kb.downArrowKey.isPressed;
                bool rawDash = kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame;
                if (downHeld && rawDash)
                {
                    rollDown = true;
                }
                else
                {
                    dashDown |= rawDash;
                }

                rollDown |= kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame || kb.rightCtrlKey.wasPressedThisFrame || kb.lKey.wasPressedThisFrame;
                useItemDown |= kb.eKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame;
                pauseDown |= kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
                muteDown |= kb.mKey.wasPressedThisFrame;
            }

            var mouse = Mouse.current;
            if (mouse != null && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                attackDown |= mouse.leftButton.wasPressedThisFrame;
                dashDown |= mouse.rightButton.wasPressedThisFrame;
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                float stickX = pad.leftStick.x.ReadValue();
                float dpadX = pad.dpad.x.ReadValue();
                if (Mathf.Abs(stickX) > 0.2f) move = stickX;
                else if (Mathf.Abs(dpadX) > 0.1f) move = dpadX;

                jumpDown |= pad.buttonSouth.wasPressedThisFrame;
                jumpHeld |= pad.buttonSouth.isPressed;
                attackDown |= pad.buttonWest.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame;
                dashDown |= pad.rightShoulder.wasPressedThisFrame;
                rollDown |= pad.buttonEast.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame;
                useItemDown |= pad.buttonNorth.wasPressedThisFrame || pad.leftTrigger.wasPressedThisFrame;
                pauseDown |= pad.startButton.wasPressedThisFrame;
            }

            MoveX = Mathf.Clamp(move, -1f, 1f);
            WalkModifierHeld = walkHeld;
            JumpPressedThisFrame = jumpDown;
            JumpHeld = jumpHeld;
            AttackPressedThisFrame = attackDown;
            DashPressedThisFrame = dashDown;
            RollPressedThisFrame = rollDown;
            UseItemPressedThisFrame = useItemDown;
            PausePressedThisFrame = pauseDown;
            MutePressedThisFrame = muteDown;

            if (MutePressedThisFrame)
            {
                GameManager.Instance?.ToggleMute();
            }

            if (PausePressedThisFrame && GameManager.Instance != null)
            {
                if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive) return;
                var st = GameManager.Instance.CurrentState;
                if (st == GameState.Playing || st == GameState.Paused)
                {
                    GameManager.Instance.TogglePause();
                }
            }
        }
    }
}
