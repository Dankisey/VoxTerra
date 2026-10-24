using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour
{
    public readonly struct MobTargetChoice
    {
        public static readonly MobTargetChoice Keep = new MobTargetChoice(MobTargetChoiceKind.Keep, 0u, float3.zero, 0u, false, false);
        public static readonly MobTargetChoice Forget = new MobTargetChoice(MobTargetChoiceKind.Forget, 0u, float3.zero, 0u, false, false);

        public readonly MobTargetChoiceKind Kind;
        public readonly uint NetworkId;
        public readonly float3 Position;
        public readonly uint SeenAtTick;
        public readonly bool IsProvoked;
        public readonly bool ClearsIgnore;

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

        public static MobTargetChoice Remember(uint networkId, float3 position, uint seenAtTick, bool isProvoked)
        {
            return new MobTargetChoice(MobTargetChoiceKind.Remember, networkId, position, seenAtTick, isProvoked, false);
        }

        public MobTargetChoice WithIgnoreCleared()
        {
            return new MobTargetChoice(Kind, NetworkId, Position, SeenAtTick, IsProvoked, true);
        }
    }
}
