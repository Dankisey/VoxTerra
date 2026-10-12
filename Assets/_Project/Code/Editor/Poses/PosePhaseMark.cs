using _Project.Code.Shared.Combat;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Фаза действия на шкале предпросмотра: какая и в каких тиках от начала действия.</summary>
    public readonly struct PosePhaseMark
    {
        public PosePhaseMark(CombatActionPhase phase, int startTick, int ticks)
        {
            Phase = phase;
            StartTick = startTick;
            Ticks = ticks;
        }

        public CombatActionPhase Phase { get; }

        public int StartTick { get; }

        public int Ticks { get; }

        public int EndTick => StartTick + Ticks;
    }
}
