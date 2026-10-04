using System;
using System.Collections.Generic;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Navigation.Systems
{
    /// <summary>Ищет пути по запросам, не больше заданного числа за тик; остальные запросы ждут.</summary>
    /// <remarks>
    /// Порядок — сначала старшие запросы, при равном тике по <c>NetworkId</c>: от него зависит, кто ждёт,
    /// а порядок создания Entitas для этого не годится. Найденный путь заменяет прежний; запрос снимается.
    /// </remarks>
    public sealed class FindRequestedPathsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<PathWaypoint> _waypoints = new List<PathWaypoint>();
        private readonly Comparison<GameEntity> _oldestFirst = CompareRequests;
        private readonly VoxelPathfinder _pathfinder = new VoxelPathfinder();
        private readonly PathSearchResult _result = new PathSearchResult();
        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly PathSearchSettings _settings;
        private readonly IGroup<GameEntity> _requests;

        public FindRequestedPathsSystem(Contexts contexts, IWorld world, PathSearchSettings settings)
        {
            _game = contexts.game;
            _world = world;
            _settings = settings;
            _requests = _game.GetGroup(GameMatcher.AllOf(
                    GameMatcher.FindPathSelfRequest,
                    GameMatcher.PathAgent,
                    GameMatcher.Position,
                    GameMatcher.NetworkId
                )
            );
        }

        public void Execute()
        {
            List<GameEntity> requesters = _requests.GetEntities(_buffer);

            if (requesters.Count == 0)
                return;

            requesters.Sort(_oldestFirst);
            int searches = Math.Min(requesters.Count, _settings.SearchesPerTick);
            uint tick = (uint)_game.simulationTick.Value;

            for (int index = 0; index < searches; index++)
                FindPath(requesters[index], tick);
        }

        private void FindPath(GameEntity entity, uint tick)
        {
            FindPathSelfRequestComponent request = entity.findPathSelfRequest;
            PathAgent agent = entity.pathAgent.Value;
            PathQuery query = PathQuery.Create(agent, entity.position.Value, request.Goal, _settings.MaxVisitedNodes);

            _pathfinder.Find(_world, query, _result);
            PathSmoother.Smooth(_world, agent, _result, _waypoints);

            entity.ReplacePath(
                _waypoints.ToArray(),
                request.Goal,
                _result.ReachesGoal,
                _result.Failure,
                _result.VisitedNodes,
                tick
            );
            entity.RemoveFindPathSelfRequest();
        }

        private static int CompareRequests(GameEntity left, GameEntity right)
        {
            int byTick = left.findPathSelfRequest.RequestedAtTick.CompareTo(right.findPathSelfRequest.RequestedAtTick);

            return byTick != 0 ? byTick : left.networkId.Value.CompareTo(right.networkId.Value);
        }
    }
}
