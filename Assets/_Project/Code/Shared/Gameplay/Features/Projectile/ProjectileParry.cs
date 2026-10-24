using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public sealed class ProjectileParry
    {
        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalogData _definitions;
        private readonly CombatAimParams _aim;
        private readonly ParryGuard _guard;
        private readonly ClaimedAimPoint _claimedAimPoint;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatAimRayCast _combatAimRayCast;
        private readonly LookDirection _lookDirection;
        private readonly ParryWindowRules _parryWindowRules;
        private readonly PlayerInteraction _playerInteraction;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        private readonly ProjectilePredictionKey _projectilePredictionKey;
        private readonly StatusRemover _statusRemover;
        private readonly MovementStep _movementStep;
        private readonly CombatActionStateMachine _combatActionStateMachine;

        public ProjectileParry(GameContext game, IWorld world, CombatCatalog catalog,
            ClaimedAimPoint claimedAimPointDependency,
            CombatAimOrigin combatAimOriginDependency,
            CombatAimRayCast combatAimRayCastDependency,
            LookDirection lookDirectionDependency,
            ParryWindowRules parryWindowRulesDependency,
            PlayerInteraction playerInteractionDependency,
            ProjectileLaunchCreator projectileLaunchCreatorDependency,
            ProjectilePredictionKey projectilePredictionKeyDependency,
            StatusRemover statusRemoverDependency,
            MovementStep movementStep,
            CombatActionStateMachine combatActionStateMachine
        )
        {
            _combatActionStateMachine = combatActionStateMachine;
            _movementStep = movementStep;
            _claimedAimPoint = claimedAimPointDependency;
            _combatAimOrigin = combatAimOriginDependency;
            _combatAimRayCast = combatAimRayCastDependency;
            _lookDirection = lookDirectionDependency;
            _parryWindowRules = parryWindowRulesDependency;
            _playerInteraction = playerInteractionDependency;
            _projectileLaunchCreator = projectileLaunchCreatorDependency;
            _projectilePredictionKey = projectilePredictionKeyDependency;
            _statusRemover = statusRemoverDependency;
            _game = game;
            _world = world;
            _definitions = catalog.Definitions;
            _aim = catalog.Aim;
            _guard = new ParryGuard(_definitions,
                parryWindowRulesDependency: _parryWindowRules,
                statusRemoverDependency: _statusRemover,
                combatActionStateMachine: _combatActionStateMachine
            );
        }

        public bool TryReflect(GameEntity projectile, GameEntity target, ProjectileDefinition definition, float3 position, float3 velocity)
        {
            GameEntity source = _game.GetEntityWithNetworkId(projectile.projectile.SourceNetworkId);
            bool canReflect = HasDirectDamage(definition) && _playerInteraction.CanDamage(source, target);

            if (canReflect == false)
                return false;

            uint tick = (uint)_game.simulationTick.Value;

            if (_guard.TryCatch(target, tick, tick, out _) == false)
                return false;

            projectile.ReplacePosition(position);
            projectile.ReplaceVelocity(velocity);
            _game.CreateEntity().AddProjectileParriedEvent(target.networkId.Value, projectile.projectile.SourceNetworkId, position, tick);
            ReflectCaught(projectile, target);

            return true;
        }

        public void ReflectCaught(GameEntity projectile, GameEntity target)
        {
            uint tick = (uint)_game.simulationTick.Value;
            ProjectileComponent original = projectile.projectile;
            ProjectileDefinition definition = _definitions.ProjectileById(original.DefinitionId);
            float3 velocity = ReflectedVelocityOf(projectile, target, definition, tick);
            GameEntity reflected = _game.CreateEntity();
            reflected.AddPosition(projectile.position.Value);
            reflected.AddVelocity(velocity);
            reflected.isProjectileReflected = true;
            reflected.AddProjectile(
                original.DefinitionId,
                target.networkId.Value,
                _projectilePredictionKey.Unpredicted(reflected.creationIndex),
                tick,
                original.LifetimeEndsAtTick,
                original.DamageMultiplier,
                original.LaunchSpeed
            );
            projectile.Destroy();
        }

        private float3 ReflectedVelocityOf(GameEntity projectile, GameEntity target, ProjectileDefinition definition, uint tick)
        {
            float speed = math.length(projectile.velocity.Value) * definition.ParrySpeedShare;
            uint remainingTicks = projectile.projectile.LifetimeEndsAtTick > tick
                ? projectile.projectile.LifetimeEndsAtTick - tick
                : 0u;
            float remainingDistance = speed * remainingTicks * SimulationTime.TICK_DELTA;
            InputCommand input = InputOf(target);
            float3 origin = _combatAimOrigin.Of(target.position.Value, _aim, input);
            float3 direction = _lookDirection.Of(input.Yaw, input.Pitch);
            CombatAimRay ray = new CombatAimRay(origin, direction);
            float3 contact = projectile.position.Value;

            float fromCameraToContact = math.max(0f, math.dot(contact - origin, direction));
            float3 point = _claimedAimPoint.Resolve(_world, ray, remainingDistance + fromCameraToContact, input.AimPoint);
            float pointDistance = math.dot(point - origin, direction);
            float blockDistance = _combatAimRayCast.DistanceToFirstBlock(_world, ray, pointDistance);
            float3 aimPoint = origin + direction * blockDistance;

            return _projectileLaunchCreator.Toward(contact, aimPoint, direction, speed).Velocity;
        }

        private InputCommand InputOf(GameEntity target)
        {
            if (target.hasInput)
                return target.input.Value;

            float yaw = target.hasRotation ? _movementStep.YawOf(target.rotation.Value) : 0f;

            return new InputCommand { Yaw = yaw };
        }

        private bool HasDirectDamage(ProjectileDefinition definition)
        {
            foreach (CombatEffectData effect in definition.ImpactEffects)
            {
                if (effect is DamageCombatEffectData damage && damage.IsIndirect == false)
                    return true;
            }

            return false;
        }
    }
}
