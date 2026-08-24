using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Streaming;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Server.World
{
    /// <summary>
    /// Центры резидентности сервера: вокруг каждого игрока мир обязан быть прогружен,
    /// иначе столкновения не по чему считать.
    /// </summary>
    /// <remarks>
    /// Мешей серверу не нужно, и это выражено флагом, а не проверкой билда: в host-билде
    /// меши всё равно нужны — их запрашивает клиентский центр. Ветвление по <c>UNITY_SERVER</c>
    /// здесь дало бы хосту два разных ответа на один и тот же вопрос.
    ///
    /// Радиус маленький и строго меньше визуального: данные нужны только там, где считается
    /// движение. Всё остальное вокруг игрока прогружает клиент, потому что смотрит дальше.
    ///
    /// На чистом клиенте источник существует, но молчит: сущностей игроков там нет — раннер
    /// систем без сервера не тикает и симуляция живёт только на сервере (инвариант 1).
    /// </remarks>
    public sealed class PlayerResidencySource : IChunkResidencySource
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly IGroup<GameEntity> _players;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly int _radiusChunks;

        public PlayerResidencySource(Contexts contexts, WorldSettings settings)
        {
            _players = contexts.game.GetGroup(GameMatcher.AllOf(GameMatcher.Player, GameMatcher.Position));
            _radiusChunks = settings.SimulationRadiusChunks;
        }

        public int RadiusChunks => _radiusChunks;

        public bool RequiresMesh => false;

        public void CollectCenters(List<float3> destination)
        {
            List<GameEntity> players = _players.GetEntities(_buffer);

            for (int i = 0; i < players.Count; i++)
                destination.Add(players[i].position.Value);
        }
    }
}
