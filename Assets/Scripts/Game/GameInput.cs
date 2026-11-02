using GraveShift.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveShift.Game
{
    /// <summary>
    /// Twin-stick controls from the Input System: WASD or the left stick moves; the mouse, the
    /// arrow keys or the right stick aim; holding the mouse button, an arrow key, the right
    /// trigger or simply pushing the right stick fires. The last device used for aiming wins.
    /// </summary>
    public sealed class GameInput
    {
        const float StickDeadZone = 0.3f;

        Vector2 lastMouse;
        bool mouseAim = true;
        Vec2 lastAim = new Vec2(0f, 1f);
        int stickNavigation;

        static Keyboard Keys => Keyboard.current;
        static Mouse Pointer => Mouse.current;
        static Gamepad Pad => Gamepad.current;

        /// <summary>True when the last aim came from a gamepad (the HUD shows pad prompts then).</summary>
        public bool UsingGamepad { get; private set; }

        public Vec2 Move()
        {
            float x = 0f, y = 0f;
            if (Keys != null)
            {
                x += (Keys.dKey.isPressed ? 1f : 0f) - (Keys.aKey.isPressed ? 1f : 0f);
                y += (Keys.wKey.isPressed ? 1f : 0f) - (Keys.sKey.isPressed ? 1f : 0f);
            }
            if (Pad != null)
            {
                Vector2 stick = Pad.leftStick.ReadValue();
                if (stick.magnitude > StickDeadZone * 0.6f)
                {
                    x += stick.x;
                    y += stick.y;
                    UsingGamepad = true;
                }
            }
            return new Vec2(x, y).ClampLength(1f);
        }

        /// <summary>
        /// The aim direction on the floor from <paramref name="origin"/> and whether to shoot.
        /// The camera turns a mouse position into a point on the floor (no physics needed).
        /// </summary>
        public Vec2 Aim(Camera view, Vector3 origin, out bool fire)
        {
            fire = false;
            if (Pad != null)
            {
                Vector2 stick = Pad.rightStick.ReadValue();
                bool trigger = Pad.rightTrigger.isPressed || Pad.rightShoulder.isPressed;
                if (stick.magnitude > StickDeadZone)
                {
                    lastAim = new Vec2(stick.x, stick.y).Normalized;
                    mouseAim = false;
                    UsingGamepad = true;
                    fire = true;
                }
                else if (trigger)
                {
                    mouseAim = false;
                    UsingGamepad = true;
                    fire = true;
                }
            }
            if (Keys != null)
            {
                float x = (Keys.rightArrowKey.isPressed ? 1f : 0f) - (Keys.leftArrowKey.isPressed ? 1f : 0f);
                float y = (Keys.upArrowKey.isPressed ? 1f : 0f) - (Keys.downArrowKey.isPressed ? 1f : 0f);
                if (x != 0f || y != 0f)
                {
                    lastAim = new Vec2(x, y).Normalized;
                    mouseAim = false;
                    UsingGamepad = false;
                    fire = true;
                }
            }
            if (Pointer != null && view != null)
            {
                Vector2 mouse = Pointer.position.ReadValue();
                // A tap can press and release within one frame; it still fires once.
                bool pressed = Pointer.leftButton.isPressed || Pointer.leftButton.wasPressedThisFrame;
                if ((mouse - lastMouse).sqrMagnitude > 4f || pressed)
                {
                    mouseAim = true;
                    UsingGamepad = false;
                }
                lastMouse = mouse;
                if (mouseAim)
                {
                    var floor = new Plane(Vector3.up, new Vector3(0f, origin.y, 0f));
                    Ray ray = view.ScreenPointToRay(mouse);
                    if (floor.Raycast(ray, out float enter))
                    {
                        Vec2 toMouse = Shapes.Floor(ray.GetPoint(enter)) - Shapes.Floor(origin);
                        if (toMouse.LengthSquared > 0.04f)
                        {
                            lastAim = toMouse.Normalized;
                        }
                    }
                    fire |= pressed;
                }
            }
            return lastAim;
        }

        public bool Dash =>
            (Keys != null && (Keys.spaceKey.wasPressedThisFrame || Keys.leftShiftKey.wasPressedThisFrame)) ||
            (Pointer != null && Pointer.rightButton.wasPressedThisFrame) ||
            (Pad != null && (Pad.buttonSouth.wasPressedThisFrame || Pad.leftShoulder.wasPressedThisFrame || Pad.leftTrigger.wasPressedThisFrame));

        public bool Pause =>
            (Keys != null && (Keys.escapeKey.wasPressedThisFrame || Keys.pKey.wasPressedThisFrame)) ||
            (Pad != null && Pad.startButton.wasPressedThisFrame);

        public bool Mute => Keys != null && Keys.mKey.wasPressedThisFrame;

        /// <summary>Starts a run from the title, or plays again from the results.</summary>
        public bool Confirm =>
            (Keys != null && (Keys.enterKey.wasPressedThisFrame || Keys.numpadEnterKey.wasPressedThisFrame || Keys.spaceKey.wasPressedThisFrame)) ||
            (Pad != null && Pad.buttonSouth.wasPressedThisFrame);

        public bool Restart =>
            (Keys != null && Keys.rKey.wasPressedThisFrame) || (Pad != null && Pad.buttonNorth.wasPressedThisFrame);

        public bool Menu =>
            (Keys != null && Keys.qKey.wasPressedThisFrame) || (Pad != null && Pad.buttonEast.wasPressedThisFrame);

        public bool Reroll =>
            (Keys != null && Keys.rKey.wasPressedThisFrame) || (Pad != null && Pad.buttonNorth.wasPressedThisFrame);

        /// <summary>The upgrade picked with a number key (0-based), or -1.</summary>
        public int Choice
        {
            get
            {
                if (Keys == null)
                {
                    return -1;
                }
                if (Keys.digit1Key.wasPressedThisFrame || Keys.numpad1Key.wasPressedThisFrame) return 0;
                if (Keys.digit2Key.wasPressedThisFrame || Keys.numpad2Key.wasPressedThisFrame) return 1;
                if (Keys.digit3Key.wasPressedThisFrame || Keys.numpad3Key.wasPressedThisFrame) return 2;
                return -1;
            }
        }

        /// <summary>-1 or +1 when a left or right step through a menu was pressed this frame.</summary>
        public int Navigate()
        {
            int step = 0;
            if (Keys != null)
            {
                if (Keys.aKey.wasPressedThisFrame || Keys.leftArrowKey.wasPressedThisFrame) step = -1;
                if (Keys.dKey.wasPressedThisFrame || Keys.rightArrowKey.wasPressedThisFrame) step = 1;
            }
            if (Pad != null)
            {
                if (Pad.dpad.left.wasPressedThisFrame) step = -1;
                if (Pad.dpad.right.wasPressedThisFrame) step = 1;
                float x = Pad.leftStick.ReadValue().x;
                int sign = x > 0.6f ? 1 : x < -0.6f ? -1 : 0;
                if (sign != 0 && sign != stickNavigation)
                {
                    step = sign;
                }
                stickNavigation = sign;
            }
            return step;
        }

        /// <summary>Confirms the highlighted menu choice (Enter, Space or the gamepad's south button).</summary>
        public bool Select => Confirm;
    }
}
