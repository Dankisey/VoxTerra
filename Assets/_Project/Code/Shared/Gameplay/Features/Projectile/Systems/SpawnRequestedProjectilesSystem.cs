using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    /// <summary>Создаёт снаряд по эффекту <c>SpawnProjectile</c> любой способности.</summary>
    /// <remarks>
    /// Лук сюда не ходит: у него своя система, потому что стрела откатывается к тику выпуска
    /// и догоняется по истории. Способности стреляют из текущего тика, и им хватает обычного
    /// спавна — вся разница лежит в данных, а не в отдельном классе на каждое оружие.
    /// </remarks>
    public sealed class SpawnRequestedProjectilesSystem : IteratingSystem
    {
        private const float LAUNCH_HEIGHT_RATIO = 0.65f;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;

        public SpawnRequestedProjectilesSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.ProjectileSpawnRequest)
        {
            _game = contexts.game;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            ProjectileSpawnRequestComponent request = entity.projectileSpawnRequest;
            ProjectileDefinition definition = _catalog.Definitions.ProjectileById(request.DefinitionId);

            if (definition == null || math.lengthsq(request.Direction) <= math.EPSILON)
                return;

            GameEntity source = request.SourceNetworkId == 0u
                ? null
                : _game.GetEntityWithNetworkId(request.SourceNetworkId);
            float3 position = LaunchPositionOf(source, request.Origin);
            uint tick = (uint)_game.simulationTick.Value;

            GameEntity projectile = _game.CreateEntity();
            projectile.AddPosition(position);
            projectile.AddVelocity(math.normalize(request.Direction) * definition.Speed);
            projectile.AddProjectile(
                definition.Id,
                request.SourceNetworkId,
                0u,
                tick,
                tick + (uint)definition.LifetimeTicks,
                math.max(request.DamageMultiplier, 0f));
        }

        private static float3 LaunchPositionOf(GameEntity source, float3 origin)
        {
            if (source == null || source.hasCapsuleShape == false)
                return origin;

            return origin + new float3(0f, source.capsuleShape.Height * LAUNCH_HEIGHT_RATIO, 0f);
        }
    }
}
