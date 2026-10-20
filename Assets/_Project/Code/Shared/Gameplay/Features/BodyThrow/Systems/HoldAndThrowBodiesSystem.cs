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

namespace _Project.Code.Shared.Gameplay.Features.BodyThrow.Systems
{
    /// <summary>Единственный владелец того, кто кого держит: хватает по запросу, роняет при смене действия, бросает по запросу.</summary>
    /// <remarks>
    /// Сначала отпускает тех, чей держащий бросил действие (прерван, умер, перешёл в другое), — запрос захвата в том же тике
    /// уже не встретит старую хватку. Бросок — свой толчок тела: тяжесть и ход ведёт обычное движение, а толчок, накопленный
    /// в руке, вычитается, чтобы дуга вышла ровно рассчитанной. Цель ушла — тело просто падает из руки.
    /// </remarks>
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

        public HoldAndThrowBodiesSystem(Contexts contexts, MovementSettings movement)
        {
            _game = contexts.game;
            _movement = movement;
            _bodies = new ThrowableBodyFinder(_game);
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

        /// <remarks>Держащего выгрузили — его хватку снять некому.</remarks>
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

        /// <remarks>
        /// Тело выбирается сразу и ждёт руку на месте: иначе за то время, пока она тянется, оно уходило бы из досягаемости.
        /// Рука, не нашедшая никого, тоже держит — пустоту: так существо узнаёт, что осталось ни с чем.
        /// </remarks>
        private void GrabIfFree(GrabBodyRequestComponent request, uint tick)
        {
            GameEntity holder = LivingEntityFinder.Find(_game, request.HolderNetworkId);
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
            GameEntity holder = LivingEntityFinder.Find(_game, request.HolderNetworkId);

            if (holder == null || holder.hasHoldingBody == false)
                return;

            GameEntity body = LivingEntityFinder.Find(_game, holder.holdingBody.BodyNetworkId);
            GameEntity target = holder.hasCombatActionTarget ? LivingEntityFinder.Find(_game, holder.combatActionTarget.Value) : null;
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

        /// <remarks>
        /// Середина летящего тела должна пройти через середину торса цели. Упреждение — путь цели по земле за время полёта,
        /// посчитанное по месту без упреждения: второй круг уточнения почти ничего не меняет. Курс броска зафиксирован в замахе,
        /// поэтому точка берётся на линии курса держащего на дистанции цели: шаг вбок после фиксации спасает, а рука сбоку
        /// от тела не уводит дугу параллельно мимо цели.
        /// </remarks>
        private float3 LaunchVelocityOf(GameEntity holder, GameEntity body, GameEntity target, ThrowHeldBodyRequestComponent request)
        {
            float3 lockedCourse = math.mul(quaternion.RotateY(holder.combatActionState.Value.LockedYaw), new float3(0f, 0f, 1f));
            float3 from = body.position.Value;
            float halfHeight = body.hasCapsuleShape ? body.capsuleShape.Height * MIDDLE_HEIGHT_SHARE : 0f;
            BodyHitbox hitbox = BodyHitboxFinder.Of(target);
            float3 aim = hitbox.CenterOf(target.position.Value, BodyHitboxFinder.RotationOf(target)) - new float3(0f, halfHeight, 0f);
            float3 course = CourseFrom(from, OnCourseLine(holder, lockedCourse, aim));
            float flightSeconds = BodyThrowArc.FlightSecondsTo(from, aim, course, request.LaunchAngleDegrees, request.MaxLaunchSpeed, _movement.Gravity);
            float leadSeconds = math.min(flightSeconds, request.MaxLeadTicks * SimulationTime.TICK_DELTA) * request.LeadShare;
            float3 velocity = target.hasVelocity ? target.velocity.Value : float3.zero;
            float3 ledAim = OnCourseLine(holder, lockedCourse, aim + new float3(velocity.x, 0f, velocity.z) * leadSeconds);

            return BodyThrowArc.LaunchVelocityOf(from, ledAim, CourseFrom(from, ledAim), request.LaunchAngleDegrees, request.MaxLaunchSpeed, _movement.Gravity);
        }

        private static float3 OnCourseLine(GameEntity holder, float3 course, float3 point)
        {
            float3 offset = point - holder.position.Value;
            float along = offset.x * course.x + offset.z * course.z;
            float3 onLine = holder.position.Value + course * along;

            return new float3(onLine.x, point.y, onLine.z);
        }

        private static float3 CourseFrom(float3 from, float3 to)
        {
            float3 offset = new float3(to.x - from.x, 0f, to.z - from.z);

            return math.normalizesafe(offset, new float3(0f, 0f, 1f));
        }

        private bool IsStillHolding(GameEntity holder)
        {
            if (LivingEntityFinder.IsLiving(holder) == false || holder.hasCombatActionState == false)
                return false;

            CombatActionState action = holder.combatActionState.Value;
            bool isSameAction = action.ActionId != (ushort)CombatActionId.None
                && action.ActionInstanceId == holder.holdingBody.ActionInstanceId
                && CombatActionStateMachine.IsStaggered(action) == false;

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
