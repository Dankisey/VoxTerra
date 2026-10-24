using System;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    public unsafe struct ZoneOccupantBuffer
    {
        private fixed uint _networkIds[CombatRuntimeLimits.TARGET_CAPACITY];

        private byte _count;

        public ZoneOccupantBuffer(in AbilityTargetBuffer inside) : this()
        {
            for (int index = 0; index < inside.Count; index++)
                Add(inside.NetworkIdAt(index));
        }

        public int Count => _count;

        public bool Contains(uint networkId)
        {
            for (int index = 0; index < _count; index++)
            {
                if (_networkIds[index] == networkId)
                    return true;
            }

            return false;
        }

        public AbilityTargetBuffer ArrivalsAmong(in AbilityTargetBuffer inside)
        {
            AbilityTargetBuffer arrivals = default(AbilityTargetBuffer);
            arrivals.Point = inside.Point;
            arrivals.Direction = inside.Direction;

            for (int index = 0; index < inside.Count; index++)
            {
                uint networkId = inside.NetworkIdAt(index);
                bool hasJustEntered = Contains(networkId) == false;

                if (hasJustEntered)
                    arrivals.TryAdd(networkId);
            }

            return arrivals;
        }

        private void Add(uint networkId)
        {
            bool isFull = _count >= CombatRuntimeLimits.TARGET_CAPACITY;

            if (isFull)
                throw new InvalidOperationException($"Zone occupant buffer is full: {CombatRuntimeLimits.TARGET_CAPACITY}");

            _networkIds[_count] = networkId;
            _count++;
        }
    }
}
