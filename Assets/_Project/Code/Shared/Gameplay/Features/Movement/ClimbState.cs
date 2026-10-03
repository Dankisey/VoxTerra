using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Чем занят игрок у стены.</summary>
    public enum ClimbMode : byte
    {
        None = 0,
        Climbing = 1,

        /// <summary>Подтягивание на уступ: вверх до края, потом вперёд на него.</summary>
        Mantling = 2,

        /// <summary>Обход выгнутого угла по ребру, пока игрок ведёт тело вбок. Потом снова лазание.</summary>
        Shifting = 3,

        /// <summary>Перелезание через карниз в блок: шаг от стены и подъём на его переднюю грань. Потом снова лазание.</summary>
        PassingOverhang = 4,

        /// <summary>Срыв под карнизом глубже блока: тело отклоняется, пока игрок давит вверх, и в горизонтали падает.</summary>
        Slipping = 5
    }

    /// <summary>С какой стороны от игрока стена: грань вокселя всегда смотрит вдоль одной из осей.</summary>
    public enum ClimbWallSide : byte
    {
        None = 0,
        PositiveX = 1,
        NegativeX = 2,
        PositiveZ = 3,
        NegativeZ = 4
    }

    /// <summary>Лазание и переходы у стены на границе тика.</summary>
    /// <remarks>
    /// Переход — заранее проверенный путь от <see cref="TransitionFrom"/> к <see cref="TransitionTo"/>:
    /// позиция выводится из пройденной доли <see cref="TransitionProgress"/>, а не копится, поэтому
    /// переигрывание и зритель ставят тело в ту же точку. Корпус за переход поворачивается от
    /// <see cref="FromWall"/> к <see cref="Wall"/>.
    /// </remarks>
    public struct ClimbState
    {
        public ClimbMode Mode;
        public ClimbWallSide Wall;

        /// <summary>Стена, у которой начался переход; у подтягивания и лазания совпадает с <see cref="Wall"/>.</summary>
        public ClimbWallSide FromWall;

        /// <summary>Отпускал ли игрок пробел с тех пор, как схватился: отскок — новое нажатие, а не то, которым он полез.</summary>
        public bool HasReleasedJump;

        /// <summary>Раньше этого тика схватиться нельзя: отскок иначе тут же цеплялся бы обратно.</summary>
        public uint GrabBlockedUntilTick;

        /// <summary>Какая доля перехода пройдена, от 0 до 1.</summary>
        /// <remarks>
        /// Подтягивание прибавляет её само; остальные переходы — только пока игрок держит их направление:
        /// отпустил — тело стоит, нажал обратное — идёт назад, а на нуле возвращается к прежней стене.
        /// </remarks>
        public float TransitionProgress;

        public float3 TransitionFrom;

        /// <summary>Промежуточная точка пути: у выгнутого угла — ребро, вокруг которого тело поворачивает.</summary>
        /// <remarks>У переходов без излома совпадает с <see cref="TransitionFrom"/>.</remarks>
        public float3 TransitionVia;

        public float3 TransitionTo;
    }
}
