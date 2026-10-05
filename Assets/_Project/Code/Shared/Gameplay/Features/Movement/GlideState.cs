namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Планер игрока на границе тика.</summary>
    /// <remarks>
    /// Курс планера — курс тела (<see cref="MovementState.Yaw"/>), отдельно не хранится.
    /// Углы в радианах: <see cref="Pitch"/> положителен носом вверх, <see cref="Bank"/> — креном вправо.
    /// </remarks>
    public struct GlideState
    {
        public bool IsOpen;

        /// <summary>Отпускал ли игрок пробел с тех пор, как оторвался от опоры или потратил прошлое нажатие.</summary>
        /// <remarks>Пока да, удержанный пробел — новое нажатие: оно раскрывает или складывает планер, а прыжок — нет.</remarks>
        public bool HasReleasedJump;

        /// <summary>Сколько тиков держат новое нажатие в воздухе: раскрывает удержание, а не касание кнопки.</summary>
        public byte JumpHeldTicks;

        /// <summary>Пробел, которым сложили планер или с которым сели: прыжка нет, пока его не отпустят.</summary>
        /// <remarks>Иначе удержанный прыжок повторялся бы при касании, и посадка подбрасывала бы тело.</remarks>
        public bool IsJumpLocked;

        /// <summary>Сваливание: нос опущен сам, пока скорость не вернётся выше сваливания с запасом.</summary>
        public bool IsStalled;

        /// <summary>Наклон пути, радианы; положительный — нос вверх.</summary>
        public float Pitch;

        /// <summary>Крен, радианы; положительный — вправо, и планер поворачивает вправо.</summary>
        public float Bank;

        /// <summary>Скорость вдоль пути, м/с; постоянное снижение сюда не входит.</summary>
        public float Speed;

        /// <summary>Подъём от восходящего потока, м/с: набирается в потоке и гаснет вне его, а не включается скачком.</summary>
        public float Lift;
    }
}
