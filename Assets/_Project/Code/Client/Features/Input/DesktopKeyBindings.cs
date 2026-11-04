using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;
using UnityEngine.InputSystem;

namespace _Project.Code.Client.Features.Input
{
    public sealed class DesktopKeyBindings
    {
        private const PlayerInputButtons ACTION_BUTTONS = PlayerInputButtons.AbilityOne
            | PlayerInputButtons.AbilityTwo
            | PlayerInputButtons.AbilityThree;

        public bool IsF3ChordPressed(Keyboard keyboard, Key key)
        {
            if (keyboard == null)
                return false;

            bool isSecondKeyPressed = keyboard.f3Key.isPressed && keyboard[key].wasPressedThisFrame;
            bool isF3Pressed = keyboard[key].isPressed && keyboard.f3Key.wasPressedThisFrame;

            return isSecondKeyPressed || isF3Pressed;
        }

        public float2 ReadMoveAxis(Keyboard keyboard)
        {
            if (keyboard == null)
                return float2.zero;

            float2 axis = float2.zero;

            if (keyboard.wKey.isPressed)
                axis.y += 1f;

            if (keyboard.sKey.isPressed)
                axis.y -= 1f;

            if (keyboard.dKey.isPressed)
                axis.x += 1f;

            if (keyboard.aKey.isPressed)
                axis.x -= 1f;

            float lengthSquared = math.lengthsq(axis);

            if (lengthSquared <= 1f)
                return axis;

            return axis / math.sqrt(lengthSquared);
        }

        public RunKeys ReadRunKeys(Keyboard keyboard, Mouse mouse)
        {
            if (keyboard == null)
                return default;

            bool isRunHeld = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            bool isAttackPressed = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool isAbilityPressed = (ReadPressedButtons(keyboard) & ACTION_BUTTONS) != PlayerInputButtons.None;

            bool isMoveHeld = keyboard.wKey.isPressed || keyboard.sKey.isPressed || keyboard.aKey.isPressed || keyboard.dKey.isPressed;

            return new RunKeys(
                isMoveHeld: isMoveHeld,
                pressedMoveKey: PressedMoveKeyOf(keyboard),
                isRunHeld: isRunHeld,
                isActionPressed: isAttackPressed || isAbilityPressed
            );
        }

        private MoveKey PressedMoveKeyOf(Keyboard keyboard)
        {
            if (keyboard.wKey.wasPressedThisFrame)
                return MoveKey.Forward;

            if (keyboard.sKey.wasPressedThisFrame)
                return MoveKey.Back;

            if (keyboard.aKey.wasPressedThisFrame)
                return MoveKey.Left;

            if (keyboard.dKey.wasPressedThisFrame)
                return MoveKey.Right;

            return MoveKey.None;
        }

        public bool IsJumpHeld(Keyboard keyboard)
        {
            return keyboard != null && keyboard.spaceKey.isPressed;
        }

        // Alt+R is intercepted by the NVIDIA overlay.
        public bool IsSlotSwapHeld(Keyboard keyboard)
        {
            return keyboard.leftAltKey.isPressed
                || keyboard.rightAltKey.isPressed
                || keyboard.leftCtrlKey.isPressed
                || keyboard.rightCtrlKey.isPressed;
        }

        public PlayerInputButtons ReadHeldButtons(Keyboard keyboard, Mouse mouse)
        {
            PlayerInputButtons buttons = PlayerInputButtons.None;

            if (keyboard != null && IsSlotSwapHeld(keyboard) == false)
            {
                if (keyboard.leftShiftKey.isPressed)
                    buttons |= PlayerInputButtons.Dodge;

                if (keyboard.qKey.isPressed)
                    buttons |= PlayerInputButtons.AbilityOne;

                if (keyboard.eKey.isPressed)
                    buttons |= PlayerInputButtons.AbilityTwo;

                if (keyboard.rKey.isPressed)
                    buttons |= PlayerInputButtons.AbilityThree;
            }

            bool isAttackHeld = mouse != null && mouse.leftButton.isPressed;

            if (isAttackHeld)
                buttons |= PlayerInputButtons.PrimaryAttack;

            return buttons;
        }

        public PlayerInputButtons ReadPressedButtons(Keyboard keyboard)
        {
            PlayerInputButtons buttons = PlayerInputButtons.None;

            if (keyboard.leftShiftKey.wasPressedThisFrame)
                buttons |= PlayerInputButtons.Dodge;

            if (IsSlotSwapHeld(keyboard))
                return buttons;

            if (keyboard.qKey.wasPressedThisFrame)
                buttons |= PlayerInputButtons.AbilityOne;

            if (keyboard.eKey.wasPressedThisFrame)
                buttons |= PlayerInputButtons.AbilityTwo;

            if (keyboard.rKey.wasPressedThisFrame)
                buttons |= PlayerInputButtons.AbilityThree;

            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.digit2Key.wasPressedThisFrame)
                buttons |= PlayerInputButtons.SwitchWeapon;

            return buttons;
        }
    }
}
