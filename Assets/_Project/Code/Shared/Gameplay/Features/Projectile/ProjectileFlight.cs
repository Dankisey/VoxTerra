using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public sealed class ProjectileFlight
    {
        private const bool IS_HISTORICALLY_VALIDATED = true;
        private const bool IS_PRESENT_HIT = false;

        private const float NO_ZONE_BONUS = 1f;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalogData _definitions;
        private readonly ProjectileTargetFinder _targetFinder;
        private readonly ProjectileParry _parry;
        private readonly ClaimedAimPoint _claimedAimPoint;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatAimRayCast _combatAimRayCast;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly LookDirection _lookDirection;
        private readonly ParryWindowRules _parryWindowRules;
        private readonly PlayerInteraction _playerInteraction;
        private readonly ProjectileDamage _projectileDamage;
        private readonly ProjectileFall _projectileFall;
        private readonly ProjectileImpactEmitter _projectileImpactEmitter;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        private readonly ProjectileMotion _projectileMotion;
        private readonly ProjectilePredictionKey _projectilePredictionKey;
        private readonly StatusRemover _statusRemover;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly MovementStep _movementStep;

        public ProjectileFlight(GameContext game, IWorld world, CombatCatalog catalog,
            ClaimedAimPoint claimedAimPointDependency,
            CombatAimOrigin combatAimOriginDependency,
            CombatAimRayCast combatAimRayCastDependency,
            CombatHitQuery combatHitQueryDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            CombatPoseGeometry combatPoseGeometryDependency,
            CombatPoseReader combatPoseReaderDependency,
            LookDirection lookDirectionDependency,
            ParryWindowRules parryWindowRulesDependency,
            PlayerInteraction playerInteractionDependency,
            ProjectileDamage projectileDamageDependency,
            ProjectileFall projectileFallDependency,
            ProjectileImpactEmitter projectileImpactEmitterDependency,
            ProjectileLaunchCreator projectileLaunchCreatorDependency,
            ProjectileMotion projectileMotionDependency,
            ProjectilePredictionKey projectilePredictionKeyDependency,
            StatusRemover statusRemoverDependency,
            CombatActionStateMachine combatActionStateMachine,
            MovementStep movementStep
        )
        {
            _movementStep = movementStep;
            _combatActionStateMachine = combatActionStateMachine;
            _claimedAimPoint = claimedAimPointDependency;
            _combatAimOrigin = combatAimOriginDependency;
            _combatAimRayCast = combatAimRayCastDependency;
            _combatHitQuery = combatHitQueryDependency;
            _combatInvulnerability = combatInvulnerabilityDependency;
            _combatPoseGeometry = combatPoseGeometryDependency;
            _combatPoseReader = combatPoseReaderDependency;
            _lookDirection = lookDirectionDependency;
            _parryWindowRules = parryWindowRulesDependency;
            _playerInteraction = playerInteractionDependency;
            _projectileDamage = projectileDamageDependency;
            _projectileFall = projectileFallDependency;
            _projectileImpactEmitter = projectileImpactEmitterDependency;
            _projectileLaunchCreator = projectileLaunchCreatorDependency;
            _projectileMotion = projectileMotionDependency;
            _projectilePredictionKey = projectilePredictionKeyDependency;
            _statusRemover = statusRemoverDependency;
            _game = game;
            _world = world;
            _definitions = catalog.Definitions;
            _targetFinder = new ProjectileTargetFinder(catalog.Definitions,
                combatHitQueryDependency: _combatHitQuery,
                combatInvulnerabilityDependency: _combatInvulnerability,
                combatPoseGeometryDependency: _combatPoseGeometry,
                combatPoseReaderDependency: _combatPoseReader
            );
            _parry = new ProjectileParry(game, world, catalog,
                claimedAimPointDependency: _claimedAimPoint,
                combatAimOriginDependency: _combatAimOrigin,
                combatAimRayCastDependency: _combatAimRayCast,
                lookDirectionDependency: _lookDirection,
                parryWindowRulesDependency: _parryWindowRules,
                playerInteractionDependency: _playerInteraction,
                projectileLaunchCreatorDependency: _projectileLaunchCreator,
                projectilePredictionKeyDependency: _projectilePredictionKey,
                statusRemoverDependency: _statusRemover,
                combatActionStateMachine: _combatActionStateMachine,
                movementStep: _movementStep
            );
        }

        public bool TryFlyAtPresent(GameEntity projectile, ProjectileDefinition definition, List<GameEntity> targets, uint tick)
        {
            return TryFly(projectile, definition, targets, new CombatPoseTime(tick), IS_PRESENT_HIT);
        }

        public void CatchUp(
            GameEntity projectile,
            ProjectileDefinition definition,
            List<GameEntity> targets,
            ICombatHistory history,
            uint fromTick,
            uint currentTick
        )
        {
            for (uint tick = fromTick; tick < currentTick; tick++)
            {
                CombatPoseTime time = new CombatPoseTime(history, currentTick, tick);
                bool isStillFlying = TryFly(projectile, definition, targets, time, IS_HISTORICALLY_VALIDATED);

                if (isStillFlying == false)
                    return;
            }
        }

        private bool TryFly(
            GameEntity projectile,
            ProjectileDefinition definition,
            List<GameEntity> targets,
            CombatPoseTime time,
            bool isHistoricallyValidated
        )
        {
            uint tick = time.Tick;
            bool isExpired = tick >= projectile.projectile.LifetimeEndsAtTick;

            if (isExpired)
            {
                projectile.Destroy();

                return false;
            }

            float3 position = projectile.position.Value;
            float3 velocity = projectile.velocity.Value;
            bool isInWater = _projectileMotion.IsInWater(_world, position);
            bool isFalling = _projectileFall.IsFallingAt(definition, projectile, tick, isInWater);
            int substeps = _projectileMotion.BeginSubsteps(definition, isInWater, isFalling, ref velocity, out float substepTickFraction);

            for (int index = 0; index < substeps; index++)
            {
                float3 substep = _projectileMotion.CalculateSubstep(_world, position, definition, ref velocity, substepTickFraction);
                float substepDistance = math.length(substep);
                float3 start = position;
                bool hasMovedFreely = _projectileMotion.TryMoveFreely(_world, ref position, substep, substepDistance);

                ProjectileHit hit = default(ProjectileHit);
                bool hasHitBody = definition.HitsCharacters
                    && TryFindTarget(projectile, definition, start, position, targets, time, out hit);

                if (hasHitBody)
                {
                    if (_parry.TryReflect(projectile, hit.Target, definition, hit.ContactPoint, velocity))
                        return false;

                    StopWithImpact(projectile, definition, hit.Target.networkId.Value, hit.ContactPoint, velocity, hit.TargetPose, hit.ZoneDamageMultiplier, isHistoricallyValidated);

                    return false;
                }

                if (hasMovedFreely == false)
                {
                    StopWithImpact(projectile, definition, ProjectileImpactEmitter.NO_TARGET, position, velocity, RigidTransform.identity, NO_ZONE_BONUS, isHistoricallyValidated);

                    return false;
                }
            }

            projectile.ReplacePosition(position);
            projectile.ReplaceVelocity(velocity);

            return true;
        }

        private bool TryFindTarget(
            GameEntity projectile,
            ProjectileDefinition definition,
            float3 start,
            float3 end,
            List<GameEntity> targets,
            CombatPoseTime time,
            out ProjectileHit hit
        )
        {
            uint sourceNetworkId = projectile.projectile.SourceNetworkId;

            return time.IsPresent
                ? _targetFinder.TryFindAtPresent(start, end, definition.Radius, sourceNetworkId, targets, time.Tick, out hit)
                : _targetFinder.TryFindInPast(start, end, definition.Radius, sourceNetworkId, targets, time.History, time.ServerTick, time.Tick, out hit);
        }

        private void StopWithImpact(
            GameEntity projectile,
            ProjectileDefinition definition,
            uint targetNetworkId,
            float3 position,
            float3 velocity,
            RigidTransform surfacePose,
            float zoneDamageMultiplier,
            bool isHistoricallyValidated
        )
        {
            projectile.ReplacePosition(position);
            projectile.ReplaceVelocity(velocity);
            float speedShare = _projectileDamage.SpeedShareOf(projectile.projectile.LaunchSpeed, velocity);
            float damageMultiplier = projectile.projectile.DamageMultiplier * speedShare * zoneDamageMultiplier;
            uint batchId = _projectileImpactEmitter.Emit(
                _game,
                _definitions,
                projectile.projectile,
                damageMultiplier,
                definition,
                targetNetworkId,
                position,
                velocity,
                isHistoricallyValidated,
                default(WeakSpotJudge).IsWeakSpot(zoneDamageMultiplier)
            );

            projectile.AddProjectileImpact(batchId);

            uint tick = (uint)_game.simulationTick.Value;
            quaternion inverse = math.inverse(surfacePose.rot);
            float3 localPosition = math.mul(inverse, position - surfacePose.pos);
            float3 localDirection = math.mul(inverse, math.normalizesafe(velocity, new float3(0f, 0f, 1f)));
            projectile.AddProjectileResting(tick + (uint)definition.RestTicks, targetNetworkId, localPosition, localDirection);
        }
    }
}
