using UnityEngine;
using UnityEngine.InputSystem;

namespace AD
{
    /// One place that reads keyboard and gamepad, so every script asks the same questions.
    public static class Controls
    {
        static Keyboard K => Keyboard.current;
        static Gamepad G => Gamepad.current;

        public static float Horizontal
        {
            get
            {
                float x = 0;
                if (K != null)
                {
                    if (K.leftArrowKey.isPressed || K.aKey.isPressed) x -= 1;
                    if (K.rightArrowKey.isPressed || K.dKey.isPressed) x += 1;
                }
                if (G != null)
                {
                    float s = G.leftStick.x.ReadValue();
                    if (Mathf.Abs(s) > 0.25f) x = s;
                    if (G.dpad.left.isPressed) x = -1;
                    if (G.dpad.right.isPressed) x = 1;
                }
                return Mathf.Clamp(x, -1, 1);
            }
        }

        public static bool DownPressed =>
            (K != null && (K.sKey.wasPressedThisFrame || K.downArrowKey.wasPressedThisFrame)) ||
            (G != null && G.dpad.down.wasPressedThisFrame);

        public static bool LeftPressed =>
            (K != null && (K.aKey.wasPressedThisFrame || K.leftArrowKey.wasPressedThisFrame)) ||
            (G != null && G.dpad.left.wasPressedThisFrame);

        public static bool RightPressed =>
            (K != null && (K.dKey.wasPressedThisFrame || K.rightArrowKey.wasPressedThisFrame)) ||
            (G != null && G.dpad.right.wasPressedThisFrame);

        /// Hold Shift (or a gamepad shoulder button / right trigger) to sprint.
        public static bool SprintHeld =>
            (K != null && (K.leftShiftKey.isPressed || K.rightShiftKey.isPressed)) ||
            (G != null && (G.rightShoulder.isPressed || G.leftShoulder.isPressed || G.rightTrigger.ReadValue() > 0.4f));

        public static bool JumpPressed =>
            (K != null && (K.spaceKey.wasPressedThisFrame || K.wKey.wasPressedThisFrame || K.upArrowKey.wasPressedThisFrame)) ||
            (G != null && G.buttonSouth.wasPressedThisFrame);

        public static bool JumpHeld =>
            (K != null && (K.spaceKey.isPressed || K.wKey.isPressed || K.upArrowKey.isPressed)) ||
            (G != null && G.buttonSouth.isPressed);

        public static bool InteractPressed =>
            (K != null && (K.eKey.wasPressedThisFrame || K.enterKey.wasPressedThisFrame)) ||
            (G != null && G.buttonWest.wasPressedThisFrame);

        /// Continue / confirm in menus and story cards.
        public static bool ConfirmPressed =>
            (K != null && (K.spaceKey.wasPressedThisFrame || K.enterKey.wasPressedThisFrame || K.eKey.wasPressedThisFrame)) ||
            (G != null && (G.buttonSouth.wasPressedThisFrame || G.startButton.wasPressedThisFrame)) ||
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        public static bool PausePressed =>
            (K != null && K.escapeKey.wasPressedThisFrame) || (G != null && G.startButton.wasPressedThisFrame);

        public static int NumberPressed()
        {
            if (K == null) return -1;
            if (K.digit1Key.wasPressedThisFrame) return 1;
            if (K.digit2Key.wasPressedThisFrame) return 2;
            if (K.digit3Key.wasPressedThisFrame) return 3;
            if (K.digit4Key.wasPressedThisFrame) return 4;
            return -1;
        }
    }
}
