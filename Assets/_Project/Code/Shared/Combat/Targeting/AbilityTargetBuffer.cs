using _Project.Code.Shared.Combat.Content;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Targeting
{
    /// <summary>Результат targeting без массивов: точка, направление и стабильные <c>NetworkId</c> целей.</summary>
    public unsafe struct AbilityTargetBuffer
    {
        private const uint NO_TARGET = 0u;

        private fixed uint _networkIds[CombatRuntimeLimits.TARGET_CAPACITY];

        private byte _count;

        public float3 Point;
        public float3 Direction;

        public int Count => _count;

        public uint NetworkIdAt(int index)
        {
            bool isStored = index >= 0 && index < _count;

            return isStored ? _networkIds[index] : NO_TARGET;
        }

        public bool TryAdd(uint networkId)
        {
            bool isFull = _count >= CombatRuntimeLimits.TARGET_CAPACITY;

            if (isFull)
                return false;

            _networkIds[_count] = networkId;
            _count++;

            return true;
        }
    }
}
