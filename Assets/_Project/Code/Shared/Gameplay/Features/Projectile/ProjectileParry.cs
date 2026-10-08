using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Отражает снаряд по текущему прицелу защитника, снижая скорость и сохраняя оставшийся срок полёта.</summary>
    public sealed class ProjectileParry
    {
        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalogData _definitions;
        private readonly CombatAimParams _aim;
        private readonly ParryGuard _guard;

        public ProjectileParry(GameContext game, IWorld world, CombatCatalog catalog)
        {
            _game = game;
            _world = world;
            _definitions = catalog.Definitions;
            _aim = catalog.Aim;
            _guard = new ParryGuard(_definitions);
        }

        public bool TryReflect(GameEntity projectile, GameEntity target, ProjectileDefinition definition, float3 position, float3 velocity)
        {
            GameEntity source = _game.GetEntityWithNetworkId(projectile.projectile.SourceNetworkId);
            bool canReflect = HasDirectDamage(definition) && PlayerInteraction.CanDamage(source, target);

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

        /// <summary>Отражение уже пойманного фильтром урона контакта, если окно открылось в текущем тике.</summary>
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
                ProjectilePredictionKey.Unpredicted(reflected.creationIndex),
                tick,
                original.LifetimeEndsAtTick,
                original.DamageMultiplier,
                original.LaunchSpeed
            );
            projectile.Destroy();
        }

        /// <remarks>
        /// То же правило вылета, что у любого снаряда (пользователь, 2026-10-08): из контакта прямо в проверенную
        /// точку прицела защитника, дальше обычная тяжесть, без подъёма на дугу. Луч ограничен тем, сколько стрела
        /// ещё пролетит за остаток срока.
        /// </remarks>
        private float3 ReflectedVelocityOf(GameEntity projectile, GameEntity target, ProjectileDefinition definition, uint tick)
        {
            float speed = math.length(projectile.velocity.Value) * definition.ParrySpeedShare;
            uint remainingTicks = projectile.projectile.LifetimeEndsAtTick > tick
                ? projectile.projectile.LifetimeEndsAtTick - tick
                : 0u;
            float remainingDistance = speed * remainingTicks * SimulationTime.TICK_DELTA;
            InputCommand input = InputOf(target);
            float3 origin = CombatAimOrigin.Of(target.position.Value, _aim, input);
            float3 direction = LookDirection.Of(input.Yaw, input.Pitch);
            CombatAimRay ray = new CombatAimRay(origin, direction);
            float3 contact = projectile.position.Value;

            // Дальность начинается у контакта: вынесенная назад камера не должна выбирать точку позади медленной стрелы.
            float fromCameraToContact = math.max(0f, math.dot(contact - origin, direction));
            float3 point = ClaimedAimPoint.Resolve(_world, ray, remainingDistance + fromCameraToContact, input.AimPoint);
            float pointDistance = math.dot(point - origin, direction);
            float blockDistance = CombatAimRayCast.DistanceToFirstBlock(_world, ray, pointDistance);
            float3 aimPoint = origin + direction * blockDistance;

            return ProjectileLaunch.Toward(contact, aimPoint, direction, speed).Velocity;
        }

        private static InputCommand InputOf(GameEntity target)
        {
            if (target.hasInput)
                return target.input.Value;

            // Без команды (например, у моба) взгляд берётся из нынешнего тела, а не из курса чужой стрелы.
            float yaw = target.hasRotation ? MovementStep.YawOf(target.rotation.Value) : 0f;

            return new InputCommand { Yaw = yaw };
        }

        private static bool HasDirectDamage(ProjectileDefinition definition)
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
