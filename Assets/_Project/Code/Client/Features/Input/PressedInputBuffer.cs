using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>
    /// Копит однократные нажатия между тиками и выбрасывает те, которых никто не дождался.
    /// </summary>
    /// <remarks>
    /// Копить нажатия обязательно: при 30 Гц кнопку успевают нажать и отпустить между
    /// тиками, и без накопителя такое нажатие теряется — на ощупь это «игра не реагирует».
    ///
    /// Срок годности обязателен ровно так же. Забирает накопленное только мост собственного
    /// персонажа, а он появляется лишь после спавна: до этого потребителя не существует
    /// вовсе. Без срока годности щелчок по окну, которым игрок делает его активным, лежал
    /// в накопителе до самого спавна и уходил в первый же тик — персонаж начинал игру ударом.
    ///
    /// Три тика, а не один: тик симуляции и кадровый проход не выстроены в жёстком порядке,
    /// и нажатие обязано дожить до ближайшего тика даже на низком фреймрейте.
    /// </remarks>
    public sealed class PressedInputBuffer
    {
        private const float LIFETIME_SECONDS = SimulationTime.TICK_DELTA * 3f;

        private PlayerInputButtons _buttons;
        private float _filledAtTime;

        /// <summary>Добавляет нажатия этого кадра. Срок годности считается от первого из них.</summary>
        public void Add(PlayerInputButtons buttons, float time)
        {
            if (buttons == PlayerInputButtons.None)
                return;

            if (_buttons == PlayerInputButtons.None)
                _filledAtTime = time;

            _buttons |= buttons;
        }

        /// <summary>Отдаёт накопленное тику и очищает накопитель.</summary>
        public PlayerInputButtons Consume()
        {
            PlayerInputButtons buttons = _buttons;
            _buttons = PlayerInputButtons.None;

            return buttons;
        }

        /// <summary>Выбрасывает нажатия, за которыми так и не пришёл ни один тик.</summary>
        public void DropStale(float time)
        {
            if (_buttons == PlayerInputButtons.None)
                return;

            if (time - _filledAtTime <= LIFETIME_SECONDS)
                return;

            _buttons = PlayerInputButtons.None;
        }
    }
}
