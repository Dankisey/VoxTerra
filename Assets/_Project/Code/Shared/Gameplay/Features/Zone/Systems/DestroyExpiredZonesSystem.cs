using System.Collections.Generic;
using _Project.Code.Shared.EntitasCore;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Zone.Systems
{
    /// <summary>Убирает зоны, у которых кончился срок жизни.</summary>
    /// <remarks>
    /// Отдельной системой, а не проверкой внутри эмиссии: зона без эффектов тоже обязана
    /// исчезать, а зона, простоявшая свой срок молча, иначе жила бы вечно.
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
            List<GameEntity> zones = _zones.GetEntities(_buffer);
            uint tick = (uint)_game.simulationTick.Value;

            for (int index = 0; index < zones.Count; index++)
            {
                if (tick >= zones[index].zone.ExpiresAtTick)
                    zones[index].Destroy();
            }
        }
    }
}
