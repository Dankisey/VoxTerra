using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour
{
    public readonly struct MobTargetChoice
    {
        public readonly MobTargetChoiceKind Kind;
        public readonly uint NetworkId;
        public readonly float3 Position;
        public readonly uint SeenAtTick;
        public readonly bool IsProvoked;
        public readonly bool ClearsIgnore;

        public MobTargetChoice(MobTargetChoiceKind kind) : this(kind, 0u, float3.zero, 0u, false, false)
        {
        }

        public MobTargetChoice(uint networkId, float3 position, uint seenAtTick, bool isProvoked) : this(MobTargetChoiceKind.Remember, networkId, position, seenAtTick, isProvoked, false)
        {
        }

        private MobTargetChoice(
            MobTargetChoiceKind kind,
            uint networkId,
            float3 position,
            uint seenAtTick,
            bool isProvoked,
            bool clearsIgnore
        )
        {
            Kind = kind;
            NetworkId = networkId;
            Position = position;
            SeenAtTick = seenAtTick;
            IsProvoked = isProvoked;
            ClearsIgnore = clearsIgnore;
        }

        public MobTargetChoice WithIgnoreCleared()
        {
            return new MobTargetChoice(Kind, NetworkId, Position, SeenAtTick, IsProvoked, true);
        }
    }
}
