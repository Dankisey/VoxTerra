using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Entitas;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;

namespace _Project.Code.Shared.Gameplay.Features.BodyThrow.Systems
{
    public sealed class HoldAndThrowBodiesSystem : IExecuteSystem
    {
        private const uint NOTHING = 0u;
        private const float MIDDLE_HEIGHT_SHARE = 0.5f;
        private const int INITIAL_BUFFER_CAPACITY = 8;

        private readonly GameContext _game;
        private readonly MovementSettings _movement;
        private readonly ThrowableBodyFinder _bodies;
        private readonly IGroup<GameEntity> _holders;
        private readonly IGroup<GameEntity> _heldBodies;
        private readonly IGroup<GameEntity> _grabs;
        private readonly IGroup<GameEntity> _throws;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _grabsByHolder = (left, right) => left.grabBodyRequest.HolderNetworkId.CompareTo(right.grabBodyRequest.HolderNetworkId);
        private readonly Comparison<GameEntity> _throwsByHolder = (left, right) => left.throwHeldBodyRequest.HolderNetworkId.CompareTo(right.throwHeldBodyRequest.HolderNetworkId);
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly BodyThrowArc _bodyThrowArc;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly LivingEntityFinder _livingEntityFinder;

        public HoldAndThrowBodiesSystem(Contexts contexts, MovementSettings movement,
            BodyHitboxFinder bodyHitboxFinderDependency,
            BodyThrowArc bodyThrowArcDependency,
            CharacterCapabilityRules characterCapabilityRulesDependency,
            LivingEntityFinder livingEntityFinderDependency
        )
        {
            _bodyHitboxFinder = bodyHitboxFinderDependency;
            _bodyThrowArc = bodyThrowArcDependency;
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _game = contexts.game;
            _movement = movement;
            _bodies = new ThrowableBodyFinder(_game, _bodyHitboxFinder, _livingEntityFinder, _characterCapabilityRules);
            _holders = _game.GetGroup(GameMatcher.HoldingBody);
            _heldBodies = _game.GetGroup(GameMatcher.HeldBody);
            _grabs = _game.GetGroup(GameMatcher.GrabBodyRequest);
            _throws = _game.GetGroup(GameMatcher.ThrowHeldBodyRequest);
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;

            ReleaseFromChangedActions();
            DropBodiesWithoutHolders();
            GrabRequested(tick);
            ThrowRequested(tick);
        }

        private void ReleaseFromChangedActions()
        {
            foreach (GameEntity holder in _holders.GetEntities(_buffer))
            {
                if (IsStillHolding(holder) == false)
                    Release(holder);
            }
        }

        private void DropBodiesWithoutHolders()
        {
            foreach (GameEntity body in _heldBodies.GetEntities(_buffer))
            {
                GameEntity holder = _game.GetEntityWithNetworkId(body.heldBody.HolderNetworkId);
                bool isHeldByHolder = holder != null
                    && holder.hasHoldingBody
                    && holder.holdingBody.BodyNetworkId == body.networkId.Value;

                if (isHeldByHolder == false)
                    body.RemoveHeldBody();
            }
        }

        private void GrabRequested(uint tick)
        {
            List<GameEntity> requests = _grabs.GetEntities(_buffer);
            requests.Sort(_grabsByHolder);

            foreach (GameEntity request in requests)
            {
                GrabIfFree(request.grabBodyRequest, tick);
                request.Destroy();
            }
        }

        private void GrabIfFree(GrabBodyRequestComponent request, uint tick)
        {
            GameEntity holder = _livingEntityFinder.Find(_game, request.HolderNetworkId);
            bool canGrab = holder != null && holder.hasCombatActionState && holder.hasHoldingBody == false;

            if (canGrab == false)
                return;

            uint bodyId = NOTHING;

            if (_bodies.TryFind(holder, request.HandPoint, request.Reach, out GameEntity body))
            {
                bodyId = body.networkId.Value;
                uint grabTick = tick + (uint)request.ReachTicks;
                body.AddHeldBody(holder.networkId.Value, body.position.Value, request.HoldPoint, grabTick, request.LiftTicks);
            }

            holder.AddHoldingBody(bodyId, holder.combatActionState.Value.ActionInstanceId, request.EmptyHandActionId);
        }

        private void ThrowRequested(uint tick)
        {
            List<GameEntity> requests = _throws.GetEntities(_buffer);
            requests.Sort(_throwsByHolder);

            foreach (GameEntity request in requests)
            {
                ThrowIfHolding(request.throwHeldBodyRequest, tick);
                request.Destroy();
            }
        }

        private void ThrowIfHolding(ThrowHeldBodyRequestComponent request, uint tick)
        {
            GameEntity holder = _livingEntityFinder.Find(_game, request.HolderNetworkId);

            if (holder == null || holder.hasHoldingBody == false)
                return;

            GameEntity body = _livingEntityFinder.Find(_game, holder.holdingBody.BodyNetworkId);
            GameEntity target = holder.hasCombatActionTarget ? _livingEntityFinder.Find(_game, holder.combatActionTarget.Value) : null;
            Release(holder);

            if (body == null || target == null)
                return;

            float3 launch = LaunchVelocityOf(holder, body, target, request);
            float3 pending = body.hasPendingImpulse ? body.pendingImpulse.Value : float3.zero;
            float3 push = launch - pending;
            uint self = body.networkId.Value;

            body.AddThrownBody(holder.networkId.Value, request.HitEffectSetId, request.LandingEffectSetId, tick, false);
            _game.CreateEntity().AddKnockbackRequest(self, self, math.normalizesafe(push), math.length(push));
        }

        private float3 LaunchVelocityOf(GameEntity holder, GameEntity body, GameEntity target, ThrowHeldBodyRequestComponent request)
        {
            float3 lockedCourse = math.mul(quaternion.RotateY(holder.combatActionState.Value.LockedYaw), new float3(0f, 0f, 1f));
            float3 from = body.position.Value;
            float halfHeight = body.hasCapsuleShape ? body.capsuleShape.Height * MIDDLE_HEIGHT_SHARE : 0f;
            BodyHitbox hitbox = _bodyHitboxFinder.Of(target);
            float3 aim = hitbox.CenterOf(target.position.Value, _bodyHitboxFinder.RotationOf(target)) - new float3(0f, halfHeight, 0f);
            float3 course = CourseFrom(from, OnCourseLine(holder, lockedCourse, aim));
            float flightSeconds = _bodyThrowArc.FlightSecondsTo(from, aim, course, request.LaunchAngleDegrees, request.MaxLaunchSpeed, _movement.Gravity);
            float leadSeconds = math.min(flightSeconds, request.MaxLeadTicks * SimulationTime.TICK_DELTA) * request.LeadShare;
            float3 velocity = target.hasVelocity ? target.velocity.Value : float3.zero;
            float3 ledAim = OnCourseLine(holder, lockedCourse, aim + new float3(velocity.x, 0f, velocity.z) * leadSeconds);

            return _bodyThrowArc.LaunchVelocityOf(from, ledAim, CourseFrom(from, ledAim), request.LaunchAngleDegrees, request.MaxLaunchSpeed, _movement.Gravity);
        }

        private float3 OnCourseLine(GameEntity holder, float3 course, float3 point)
        {
            float3 offset = point - holder.position.Value;
            float along = offset.x * course.x + offset.z * course.z;
            float3 onLine = holder.position.Value + course * along;

            return new float3(onLine.x, point.y, onLine.z);
        }

        private float3 CourseFrom(float3 from, float3 to)
        {
            float3 offset = new float3(to.x - from.x, 0f, to.z - from.z);

            return math.normalizesafe(offset, new float3(0f, 0f, 1f));
        }

        private bool IsStillHolding(GameEntity holder)
        {
            if (_livingEntityFinder.IsLiving(holder) == false || holder.hasCombatActionState == false)
                return false;

            CombatActionState action = holder.combatActionState.Value;
            bool isSameAction = action.ActionId != (ushort)CombatActionId.None
                && action.ActionInstanceId == holder.holdingBody.ActionInstanceId
                && _characterCapabilityRules.IsStaggered(action) == false;

            return isSameAction;
        }

        private void Release(GameEntity holder)
        {
            GameEntity body = _game.GetEntityWithNetworkId(holder.holdingBody.BodyNetworkId);
            bool isHeldByHolder = body != null && body.hasHeldBody && body.heldBody.HolderNetworkId == holder.networkId.Value;

            if (isHeldByHolder)
                body.RemoveHeldBody();

            holder.RemoveHoldingBody();
        }
    }
}
