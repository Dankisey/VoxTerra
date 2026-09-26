using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>
    /// Копит однократные нажатия между тиками и выбрасывает те, которых никто не дождался.
    /// </summary>
    /// <remarks>
    /// Без накопления нажатие между тиками 30 Гц теряется. Без срока годности щелчок,
    /// которым игрок активирует окно, дожидался спавна и персонаж начинал игру ударом.
    /// Срок — три тика, а не один: тик и кадр не выстроены в жёстком порядке, и на низком
    /// фреймрейте нажатие обязано дожить до ближайшего тика.
    /// </remarks>
    public sealed class PressedInputBuffer
    {
        private const float LIFETIME_SECONDS = SimulationTime.TICK_DELTA * 3f;

        private PlayerInputButtons _buttons;
        private float _filledAtTime;

        private bool IsEmpty => _buttons == PlayerInputButtons.None;

        /// <summary>Срок годности считается от первого нажатия.</summary>
        public void Add(PlayerInputButtons buttons, float time)
        {
            if (buttons == PlayerInputButtons.None)
                return;

            if (IsEmpty)
                _filledAtTime = time;

            _buttons |= buttons;
        }

        public PlayerInputButtons Consume()
        {
            PlayerInputButtons buttons = _buttons;
            _buttons = PlayerInputButtons.None;

            return buttons;
        }

        public void DropStale(float time)
        {
            bool isStale = time - _filledAtTime > LIFETIME_SECONDS;

            if (IsEmpty == false && isStale)
                _buttons = PlayerInputButtons.None;
        }
    }
}
