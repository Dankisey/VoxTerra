using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.BodyThrow
{
    public sealed class ThrowableBodyFinder
    {
        private const uint NO_PACK = 0u;
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly IGroup<GameEntity> _bodies;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);

        public ThrowableBodyFinder(GameContext game)
        {
            _bodies = game.GetGroup(GameMatcher.AllOf(GameMatcher.Throwable, GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.MobPackId)
                .NoneOf(GameMatcher.HeldBody, GameMatcher.ThrownBody)
            );
        }

        public static bool TryGetGrab(CombatActionDefinition action, out GrabPackMemberCombatEffectData grab)
        {
            grab = null;

            if (action == null)
                return false;

            foreach (ActionInstructionData instruction in action.Instructions)
            {
                if (instruction == null)
                    continue;

                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is GrabPackMemberCombatEffectData found)
                    {
                        grab = found;

                        return true;
                    }
                }
            }

            return false;
        }

        public bool TryFind(GameEntity holder, float3 handPoint, float reach, out GameEntity body)
        {
            body = null;
            bool isInPack = holder.hasMobPackId && holder.mobPackId.Value != NO_PACK && holder.hasPosition;

            if (isInPack == false)
                return false;

            float3 hand = holder.position.Value + math.mul(BodyHitboxFinder.RotationOf(holder), handPoint);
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

        private static bool IsFreePackMate(GameEntity holder, GameEntity candidate)
        {
            bool isPackMate = candidate != holder && candidate.mobPackId.Value == holder.mobPackId.Value;

            if (isPackMate == false || LivingEntityFinder.IsLiving(candidate) == false)
                return false;

            CombatActionState action = candidate.hasCombatActionState ? candidate.combatActionState.Value : default(CombatActionState);
            bool isFree = action.ActionId == (ushort)CombatActionId.None && CombatActionStateMachine.IsStaggered(action) == false;

            return isFree;
        }
    }
}
