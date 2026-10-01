using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Server.Features.Mobs.Systems
{
    /// <summary>Убирает мёртвое существо у всех, когда оно отлежало своё.</summary>
    /// <remarks>
    /// Возрождения у существа нет: смерть видна зрителям, пока тело лежит, а потом сервер
    /// уничтожает и сущность, и сетевой объект. Срок — в настройках, в тиках от смерти.
    /// </remarks>
    public sealed class DespawnDeadMobsSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly MobFactory _mobs;
        private readonly MobSettings _settings;

        public DespawnDeadMobsSystem(Contexts contexts, MobFactory mobs, MobSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.Dead, GameMatcher.DeathTick, GameMatcher.NetworkId))
        {
            _game = contexts.game;
            _mobs = mobs;
            _settings = settings;
        }

        protected override void Execute(GameEntity entity)
        {
            uint tick = (uint)_game.simulationTick.Value;
            uint disappearsAtTick = entity.deathTick.Value + (uint)_settings.CorpseTicks;

            if (tick >= disappearsAtTick)
                _mobs.Destroy(entity);
        }
    }
}
