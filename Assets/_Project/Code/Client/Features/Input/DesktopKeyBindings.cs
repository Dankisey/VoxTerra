using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Code.Client.Features.Input
{
    public static class DesktopKeyBindings
    {
        public static bool IsF3ChordPressed(Keyboard keyboard, Key key)
        {
            if (keyboard == null)
                return false;

            bool isSecondKeyPressed = keyboard.f3Key.isPressed && keyboard[key].wasPressedThisFrame;
            bool isF3Pressed = keyboard[key].isPressed && keyboard.f3Key.wasPressedThisFrame;

            return isSecondKeyPressed || isF3Pressed;
        }

        public static float2 ReadMoveAxis(Keyboard keyboard)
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

        public static bool IsJumpHeld(Keyboard keyboard)
        {
            return keyboard != null && keyboard.spaceKey.isPressed;
        }

        /// <remarks>
        /// Ctrl рядом с Alt потому, что Alt+R до игры не доходит: его перехватывает оверлей
        /// NVIDIA. Пока модификатор зажат, Q, E и R принадлежат перебору целиком — иначе
        /// смена способности тратила бы заряд прежней.
        /// </remarks>
        public static bool IsSlotSwapHeld(Keyboard keyboard)
        {
            return keyboard.leftAltKey.isPressed
                || keyboard.rightAltKey.isPressed
                || keyboard.leftCtrlKey.isPressed
                || keyboard.rightCtrlKey.isPressed;
        }

        public static PlayerInputButtons ReadHeldButtons(Keyboard keyboard, Mouse mouse)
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

            // Нырок — Ctrl, как присед. С Q/E/R он же перебирает слоты, но в воде способности почти все закрыты.
            bool isSwimDownHeld = keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed);

            if (isSwimDownHeld)
                buttons |= PlayerInputButtons.SwimDown;

            bool isCursorCaptured = Cursor.lockState == CursorLockMode.Locked;
            bool isAttackHeld = mouse != null && isCursorCaptured && mouse.leftButton.isPressed;

            if (isAttackHeld)
                buttons |= PlayerInputButtons.PrimaryAttack;

            return buttons;
        }

        public static PlayerInputButtons ReadPressedButtons(Keyboard keyboard)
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
