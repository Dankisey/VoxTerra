using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using Entitas;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.BodyThrow.Systems
{
    /// <summary>Ведёт полёт брошенного тела: бьёт первого задетого врага и кончает полёт на земле или в воде.</summary>
    /// <remarks>
    /// Тело само летит обычным движением; здесь только суд. Путь тика — шар в середине тела против зон врагов тем же
    /// поиском, что у снарядов: отрезок от места до движения этого тика к нынешнему. Попав, тело гасит свой ход
    /// встречным толчком и падает рядом с целью. Своих оно пролетает. Приземление — набор эффектов самому себе:
    /// от своего урона существо не обидится на бросившего.
    /// </remarks>
    public sealed class FlyThrownBodiesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const float FULL_POTENCY = 1f;
        private const float MIDDLE_HEIGHT_SHARE = 0.5f;

        /// <summary>Тело, которое так и не коснулось земли, — застряло; полёт снимается без эффектов.</summary>
        private const uint MAX_FLIGHT_TICKS = 300u;

        private readonly GameContext _game;
        private readonly CombatCatalogData _definitions;
        private readonly ProjectileTargetFinder _targetFinder;
        private readonly IGroup<GameEntity> _bodies;
        private readonly IGroup<GameEntity> _targets;
        private readonly List<GameEntity> _bodyBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _enemies = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public FlyThrownBodiesSystem(Contexts contexts, CombatCatalog catalog)
        {
            _game = contexts.game;
            _definitions = catalog.Definitions;
            _targetFinder = new ProjectileTargetFinder(catalog.Definitions);
            _bodies = _game.GetGroup(GameMatcher.AllOf(GameMatcher.ThrownBody, GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.Velocity, GameMatcher.CapsuleShape));
            _targets = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Health).NoneOf(GameMatcher.Dead));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> bodies = _bodies.GetEntities(_bodyBuffer);
            bodies.Sort(_byNetworkId);

            foreach (GameEntity body in bodies)
                Fly(body, tick);
        }

        private void Fly(GameEntity body, uint tick)
        {
            ThrownBodyComponent thrown = body.thrownBody;
            bool isOver = LivingEntityFinder.IsLiving(body) == false || tick > thrown.LaunchedAtTick + MAX_FLIGHT_TICKS;

            if (isOver)
            {
                body.RemoveThrownBody();

                return;
            }

            // Толчок броска движение отработает только в следующем тике: до него тело ещё в руке.
            if (tick <= thrown.LaunchedAtTick)
                return;

            if (thrown.HasHit == false)
                HitFirstEnemyOnTheWay(body, tick);

            bool hasLeftTheHand = tick > thrown.LaunchedAtTick + 1u;
            bool hasLanded = hasLeftTheHand && (body.isGrounded || body.isSwimming);

            if (hasLanded == false)
                return;

            EmitToSelf(body, body.thrownBody.LandingEffectSetId, tick);
            body.RemoveThrownBody();
        }

        private void HitFirstEnemyOnTheWay(GameEntity body, uint tick)
        {
            ThrownBodyComponent thrown = body.thrownBody;
            GameEntity thrower = _game.GetEntityWithNetworkId(thrown.ThrowerNetworkId);
            GameEntity side = thrower ?? body;
            float radius = body.capsuleShape.Height * MIDDLE_HEIGHT_SHARE;
            float3 middle = new float3(0f, radius, 0f);
            float3 velocity = body.velocity.Value;
            float3 end = body.position.Value + middle;
            float3 start = end - velocity * SimulationTime.TICK_DELTA;

            if (_targetFinder.TryFindAtPresent(start, end, radius, body.networkId.Value, EnemiesOf(side), tick, out ProjectileHit hit) == false)
                return;

            float3 flight = math.normalizesafe(new float3(velocity.x, 0f, velocity.z));
            uint sourceId = thrower != null ? thrower.networkId.Value : body.networkId.Value;
            EffectSetDefinition hitEffects = FindEffectSet(thrown.HitEffectSetId);

            if (hitEffects != null)
            {
                CombatEffectContext context = new CombatEffectContext(
                    sourceId,
                    CombatSourceKind.ThrownBody,
                    hitEffects.Id,
                    CombatEffectEmitter.NextBatchId(_game),
                    tick,
                    FULL_POTENCY,
                    start,
                    flight
                );

                CombatEffectEmitter.Emit(_game, _definitions, hitEffects.Effects, context, hit.Target.networkId.Value);
            }

            body.ReplaceThrownBody(thrown.ThrowerNetworkId, thrown.HitEffectSetId, thrown.LandingEffectSetId, thrown.LaunchedAtTick, true);
            StopFlightAlongGround(body);
        }

        /// <remarks>Встречный толчок самому себе: ход по земле кончается, вертикаль остаётся тяжести.</remarks>
        private void StopFlightAlongGround(GameEntity body)
        {
            float3 pending = body.hasPendingImpulse ? body.pendingImpulse.Value : float3.zero;
            float3 horizontal = new float3(pending.x, 0f, pending.z);
            float force = math.length(horizontal);

            if (force <= 0f)
                return;

            uint self = body.networkId.Value;
            _game.CreateEntity().AddKnockbackRequest(self, self, -horizontal / force, force);
        }

        private List<GameEntity> EnemiesOf(GameEntity side)
        {
            List<GameEntity> targets = _targets.GetEntities(_targetBuffer);
            targets.Sort(_byNetworkId);
            _enemies.Clear();

            foreach (GameEntity target in targets)
            {
                if (TeamRelation.AreEnemies(side, target))
                    _enemies.Add(target);
            }

            return _enemies;
        }

        private void EmitToSelf(GameEntity body, ushort effectSetId, uint tick)
        {
            EffectSetDefinition effects = FindEffectSet(effectSetId);

            if (effects == null)
                return;

            uint self = body.networkId.Value;
            CombatEffectContext context = new CombatEffectContext(
                self,
                CombatSourceKind.EffectSet,
                effects.Id,
                CombatEffectEmitter.NextBatchId(_game),
                tick,
                FULL_POTENCY,
                body.position.Value,
                math.forward(body.hasRotation ? body.rotation.Value : quaternion.identity)
            );

            CombatEffectEmitter.Emit(_game, _definitions, effects.Effects, context, self);
        }

        private EffectSetDefinition FindEffectSet(ushort id)
        {
            EffectSetDefinition effects = _definitions.EffectSetById(id);

            if (effects == null)
                Debug.LogError($"Набора эффектов {id} для брошенного тела нет в боевом каталоге");

            return effects;
        }
    }
}
