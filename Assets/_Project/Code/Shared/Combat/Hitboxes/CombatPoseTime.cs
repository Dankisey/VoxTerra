namespace _Project.Code.Shared.Combat.Hitboxes
{
    public readonly struct CombatPoseTime
    {
        public readonly ICombatHistory History;
        public readonly uint ServerTick;
        public readonly uint Tick;

        public CombatPoseTime(uint tick) : this(null, tick, tick)
        {
        }

        public CombatPoseTime(ICombatHistory history, uint serverTick, uint tick)
        {
            History = history;
            ServerTick = serverTick;
            Tick = tick;
        }

        public bool IsPresent => Tick == ServerTick;
    }
    }
