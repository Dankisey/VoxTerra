using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using Entitas;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;

namespace _Project.Code.Shared.Gameplay.Features.BodyThrow
{
    public sealed class ThrowableBodyFinder
    {
        private const uint NO_PACK = 0u;
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly IGroup<GameEntity> _bodies;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly CharacterCapabilityRules _capabilities;

        public ThrowableBodyFinder(GameContext game,
            BodyHitboxFinder bodyHitboxFinderDependency,
            LivingEntityFinder livingEntityFinder,
            CharacterCapabilityRules capabilities
        )
        {
            _bodyHitboxFinder = bodyHitboxFinderDependency;
            _livingEntityFinder = livingEntityFinder;
            _capabilities = capabilities;
            _bodies = game.GetGroup(GameMatcher.AllOf(GameMatcher.Throwable, GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.MobPackId)
                .NoneOf(GameMatcher.HeldBody, GameMatcher.ThrownBody)
            );
        }

        public bool TryFind(GameEntity holder, float3 handPoint, float reach, out GameEntity body)
        {
            body = null;
            bool isInPack = holder.hasMobPackId && holder.mobPackId.Value != NO_PACK && holder.hasPosition;

            if (isInPack == false)
                return false;

            float3 hand = holder.position.Value + math.mul(_bodyHitboxFinder.RotationOf(holder), handPoint);
            float bestDistanceSquared = reach * reach;

            foreach (GameEntity candidate in _bodies.GetEntities(_buffer))
            {
                if (IsFreePackMate(holder, candidate) == false)
                    continue;

                float distanceSquared = math.distancesq(hand, candidate.position.Value);
                bool isInReach = distanceSquared <= bestDistanceSquared;
                bool isCloser = distanceSquared < bestDistanceSquared;
                bool winsTie = body == null || candidate.networkId.Value < body.networkId.Value;
                bool isBetter = isCloser || (isInReach && winsTie);

                if (isBetter == false)
                    continue;

                body = candidate;
                bestDistanceSquared = distanceSquared;
            }

            return body != null;
        }

        private bool IsFreePackMate(GameEntity holder, GameEntity candidate)
        {
            bool isPackMate = candidate != holder && candidate.mobPackId.Value == holder.mobPackId.Value;

            if (isPackMate == false || _livingEntityFinder.IsLiving(candidate) == false)
                return false;

            CombatActionState action = candidate.hasCombatActionState ? candidate.combatActionState.Value : default(CombatActionState);
            bool isFree = action.ActionId == (ushort)CombatActionId.None && _capabilities.IsStaggered(action) == false;

            return isFree;
        }
    }
}
