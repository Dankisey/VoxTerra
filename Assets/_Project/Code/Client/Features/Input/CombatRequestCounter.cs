using _Project.Code.Shared.Net.Input;

namespace _Project.Code.Client.Features.Input
{
    /// <remarks>
    /// Сервер не принимает удар с номером, который уже видел: так он отличает повторно
    /// присланное нажатие от нового. Зажатая атака продолжает связку сама, без нового нажатия,
    /// поэтому номер растёт и на каждом тике удержания — иначе все удары после первого
    /// уходили бы с номером первого и отбрасывались как повтор.
    /// </remarks>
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
