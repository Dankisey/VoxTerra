using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Результат targeting без массивов: точка/направление и stable NetworkId целей.</summary>
    public unsafe struct AbilityTargetBuffer
    {
        private fixed uint _networkIds[CombatRuntimeLimits.TARGET_CAPACITY];

        private byte _count;

        public float3 Point;
        public float3 Direction;

        public int Count => _count;

        public uint NetworkIdAt(int index)
        {
            return index >= 0 && index < _count ? _networkIds[index] : 0u;
        }

        public bool TryAdd(uint networkId)
        {
            if (_count >= CombatRuntimeLimits.TARGET_CAPACITY)
                return false;

            _networkIds[_count] = networkId;
            _count++;

            return true;
        }
    }
}
