using System;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    public unsafe struct MobAttackCooldownBuffer
    {
        public const int CAPACITY = 8;

        private fixed uint _readyAtTicks[CAPACITY];

        public bool IsReadyAt(int index, uint tick)
        {
            return tick >= ReadyAtTickOf(index);
        }

        public uint ReadyAtTickOf(int index)
        {
            ThrowIfOutside(index);

            return _readyAtTicks[index];
        }

        public MobAttackCooldownBuffer WithReadyAtTick(int index, uint tick)
        {
            ThrowIfOutside(index);
            MobAttackCooldownBuffer changed = this;
            changed._readyAtTicks[index] = tick;

            return changed;
        }

        private static void ThrowIfOutside(int index)
        {
            bool isOutside = index < 0 || index >= CAPACITY;

            if (isOutside)
                throw new ArgumentOutOfRangeException(nameof(index), index, $"Attack table supports at most {CAPACITY} rows");
        }
    }
}
