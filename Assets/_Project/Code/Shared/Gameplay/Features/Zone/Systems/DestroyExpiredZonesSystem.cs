using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Zone.Systems
{
    /// <remarks>
    /// Отдельной системой, а не проверкой внутри срабатывания: зона без эффектов тоже обязана
    /// исчезать, иначе простоявшая свой срок молча жила бы вечно.
    /// </remarks>
    public sealed class DestroyExpiredZonesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly GameContext _game;
        private readonly IGroup<GameEntity> _zones;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);

        public DestroyExpiredZonesSystem(Contexts contexts)
        {
            _game = contexts.game;
            _zones = _game.GetGroup(GameMatcher.Zone);
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;

            foreach (GameEntity zone in _zones.GetEntities(_buffer))
            {
                bool hasExpired = tick >= zone.zone.ExpiresAtTick;

                if (hasExpired)
                    zone.Destroy();
            }
        }
    }
}
