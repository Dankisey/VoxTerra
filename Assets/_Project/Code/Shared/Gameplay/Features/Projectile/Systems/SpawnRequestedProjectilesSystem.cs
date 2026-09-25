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

        /// <summary>Ближе этого точка прицела считается несчитанной.</summary>
        private const float MIN_AIM_DISTANCE_SQUARED = 0.01f;

        /// <summary>Насколько точка обязана лежать впереди, чтобы считаться прицелом.</summary>
        private const float MIN_AIM_FORWARD_DOT = 0.1f;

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
            projectile.AddVelocity(VelocityOf(request, definition, position));
            projectile.AddProjectile(
                definition.Id,
                request.SourceNetworkId,
                0u,
                tick,
                tick + (uint)definition.LifetimeTicks,
                math.max(request.DamageMultiplier, 0f));
        }

        /// <summary>
        /// Скорость снаряда: он летит из руки в точку прицела, а не вдоль взгляда.
        /// </summary>
        /// <remarks>
        /// Точку считает targeting способности тем же лучом из середины камеры, которым
        /// нарисовано перекрестие, и кладёт её в <c>Origin</c> запроса. Лететь «туда же, куда
        /// смотрит камера» нельзя: камера стоит у плеча и выше руки, и снаряд уходил левее
        /// и ниже перекрестия ровно на её смещение.
        ///
        /// <b>Точка годится не всякая.</b> Targeting, который её не считал, кладёт в запрос
        /// позицию самого исполнителя: у способности на себя это ступни, то есть метр под
        /// рукой, — и снаряд, честно нацеленный туда, уходит в землю. Поэтому точка
        /// принимается, только если она лежит впереди по направлению запроса; иначе остаётся
        /// само направление.
        /// </remarks>
        private static float3 VelocityOf(
            ProjectileSpawnRequestComponent request,
            ProjectileDefinition definition,
            float3 launchPosition)
        {
            float3 direction = math.normalize(request.Direction);
            float3 offset = request.Origin - launchPosition;
            float length = math.length(offset);

            if (length * length <= MIN_AIM_DISTANCE_SQUARED)
                return direction * definition.Speed;

            if (math.dot(offset / length, direction) < MIN_AIM_FORWARD_DOT)
                return direction * definition.Speed;

            return ProjectileAim.VelocityToward(launchPosition, request.Origin, definition.Speed, definition.Gravity);
        }

        /// <summary>Снаряд вылетает из груди того, кто его выпустил, а не из точки прицела.</summary>
        /// <remarks>
        /// Точку берём у самого источника, а не из запроса: <c>Origin</c> запроса приходит
        /// из targeting способности, и у направленного targeting это точка в нескольких
        /// метрах впереди — брошенный нож рождался бы уже за спиной у цели. Точка запроса
        /// остаётся запасной на случай, когда источника в мире больше нет.
        /// </remarks>
        private static float3 LaunchPositionOf(GameEntity source, float3 origin)
        {
            if (source == null)
                return origin;

            float3 feet = source.hasPosition ? source.position.Value : origin;

            return source.hasCapsuleShape
                ? feet + new float3(0f, source.capsuleShape.Height * LAUNCH_HEIGHT_RATIO, 0f)
                : feet;
        }
    }
}
