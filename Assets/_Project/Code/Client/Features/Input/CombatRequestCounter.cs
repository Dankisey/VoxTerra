using _Project.Code.Shared.Net.Input;

namespace _Project.Code.Client.Features.Input
{
    // Held combos need fresh IDs because the server rejects repeats.
    public sealed class CombatRequestCounter
    {
        private ushort _current;

        public ushort Current => _current;

        public ushort Advance(PlayerInputButtons pressedButtons, PlayerInputButtons heldButtons)
        {
            bool hasNewPress = pressedButtons != PlayerInputButtons.None;
            bool isAttackHeld = (heldButtons & PlayerInputButtons.PrimaryAttack) != 0;

            if (hasNewPress || isAttackHeld)
                _current++;

            return _current;
        }
    }
}
