using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Чем занят игрок у стены.</summary>
    public enum ClimbMode : byte
    {
        None = 0,
        Climbing = 1,
        Mantling = 2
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

    /// <summary>Лазание и подтягивание на границе тика.</summary>
    /// <remarks>
    /// Подтягивание — заранее посчитанный путь от <see cref="MantleFrom"/> к <see cref="MantleTo"/>
    /// по тикам с <see cref="MantleStartedAtTick"/>: позиция выводится из тика, а не копится, поэтому
    /// переигрывание и зритель ставят тело в ту же точку.
    /// </remarks>
    public struct ClimbState
    {
        public ClimbMode Mode;
        public ClimbWallSide Wall;

        /// <summary>Отпускал ли игрок пробел с тех пор, как схватился: отскок — новое нажатие, а не то, которым он полез.</summary>
        public bool HasReleasedJump;

        /// <summary>Раньше этого тика схватиться нельзя: отскок иначе тут же цеплялся бы обратно.</summary>
        public uint GrabBlockedUntilTick;

        public uint MantleStartedAtTick;
        public float3 MantleFrom;
        public float3 MantleTo;
    }
}
