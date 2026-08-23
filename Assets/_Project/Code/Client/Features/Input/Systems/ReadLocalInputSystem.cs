using System.Collections.Generic;
using _Project.Code.Shared.Net;
using Entitas;

namespace _Project.Code.Client.Features.Input.Systems
{
    /// <summary>
    /// Складывает намерение игрока в компонент сущности, которой управляет этот клиент.
    /// </summary>
    /// <remarks>
    /// Ввод читается здесь, на тике, а не в Update: симуляция обязана видеть ровно одну
    /// команду на тик, иначе при 240 кадрах игрок отдал бы восемь команд там, где сервер
    /// ждёт одну.
    ///
    /// Базовым IteratingSystem система не пользуется намеренно: команда собирается один
    /// раз за тик, а не на каждую сущность группы.
    /// </remarks>
    public sealed class ReadLocalInputSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 4;

        private readonly GameContext _game;
        private readonly IInputSource _inputSource;
        private readonly IGroup<GameEntity> _localPlayers;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);

        public ReadLocalInputSystem(Contexts contexts, IInputSource inputSource)
        {
            _game = contexts.game;
            _inputSource = inputSource;
            _localPlayers = _game.GetGroup(GameMatcher.AllOf(GameMatcher.LocalPlayer, GameMatcher.Input));
        }

        public void Execute()
        {
            List<GameEntity> localPlayers = _localPlayers.GetEntities(_buffer);

            if (localPlayers.Count == 0)
                return;

            InputCommand command = _inputSource.ReadCommand(_game.simulationTick.Value);

            for (int i = 0; i < localPlayers.Count; i++)
                localPlayers[i].ReplaceInput(command);
        }
    }
}
