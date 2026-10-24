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
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Shared.Gameplay.Features.BodyThrow.Systems
{
    public sealed class FlyThrownBodiesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const float FULL_POTENCY = 1f;
        private const float MIDDLE_HEIGHT_SHARE = 0.5f;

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
        private readonly CombatEffectEmitter _combatEffectEmitter;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly TeamRelation _teamRelation;

        public FlyThrownBodiesSystem(Contexts contexts, CombatCatalog catalog,
            CombatEffectEmitter combatEffectEmitterDependency,
            CombatHitQuery combatHitQueryDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            CombatPoseGeometry combatPoseGeometryDependency,
            CombatPoseReader combatPoseReaderDependency,
            LivingEntityFinder livingEntityFinderDependency,
            TeamRelation teamRelationDependency
        )
        {
            _combatEffectEmitter = combatEffectEmitterDependency;
            _combatHitQuery = combatHitQueryDependency;
            _combatInvulnerability = combatInvulnerabilityDependency;
            _combatPoseGeometry = combatPoseGeometryDependency;
            _combatPoseReader = combatPoseReaderDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _teamRelation = teamRelationDependency;
            _game = contexts.game;
            _definitions = catalog.Definitions;
            _targetFinder = new ProjectileTargetFinder(catalog.Definitions,
                combatHitQueryDependency: _combatHitQuery,
                combatInvulnerabilityDependency: _combatInvulnerability,
                combatPoseGeometryDependency: _combatPoseGeometry,
                combatPoseReaderDependency: _combatPoseReader
            );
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
            bool isOver = _livingEntityFinder.IsLiving(body) == false || tick > thrown.LaunchedAtTick + MAX_FLIGHT_TICKS;

            if (isOver)
            {
                body.RemoveThrownBody();

                return;
            }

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
                    _combatEffectEmitter.NextBatchId(_game),
                    tick,
                    FULL_POTENCY,
                    start,
                    flight
                );
                _combatEffectEmitter.Emit(_game, _definitions, hitEffects.Effects, context, hit.Target.networkId.Value);
            }

            body.ReplaceThrownBody(thrown.ThrowerNetworkId, thrown.HitEffectSetId, thrown.LandingEffectSetId, thrown.LaunchedAtTick, true);
            StopFlightAlongGround(body);
        }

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
                if (_teamRelation.AreEnemies(side, target))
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
                _combatEffectEmitter.NextBatchId(_game),
                tick,
                FULL_POTENCY,
                body.position.Value,
                math.forward(body.hasRotation ? body.rotation.Value : quaternion.identity)
            );
            _combatEffectEmitter.Emit(_game, _definitions, effects.Effects, context, self);
        }

        private EffectSetDefinition FindEffectSet(ushort id)
        {
            EffectSetDefinition effects = _definitions.EffectSetById(id);

            if (effects == null)
                Debug.LogError($"Thrown body effect set {id} is missing from the combat catalog");

            return effects;
        }
    }
}
