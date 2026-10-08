using System;
using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Navigation;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Navigation.Systems
{
    /// <summary>Ищет пути по запросам, не больше заданного числа за тик; остальные запросы ждут.</summary>
    /// <remarks>
    /// Порядок — сначала старшие запросы, при равном тике по <c>NetworkId</c>: от него зависит, кто ждёт,
    /// а порядок создания Entitas для этого не годится. Сам поиск — сервис <see cref="ParallelPathfinder"/>:
    /// параллельные задания и общий след стаи — его забота, система только выбирает запросы и пишет итог.
    /// </remarks>
    public sealed class FindRequestedPathsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<PathQuery> _queries = new List<PathQuery>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _oldestFirst = CompareRequests;
        private readonly GameContext _game;
        private readonly ParallelPathfinder _pathfinder;
        private readonly PathSearchSettings _settings;
        private readonly MobSettings _mobs;
        private readonly IGroup<GameEntity> _requests;

        public FindRequestedPathsSystem(Contexts contexts, ParallelPathfinder pathfinder, PathSearchSettings settings, MobSettings mobs)
        {
            _game = contexts.game;
            _pathfinder = pathfinder;
            _settings = settings;
            _mobs = mobs;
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
            _queries.Clear();

            for (int index = 0; index < searches; index++)
                _queries.Add(QueryOf(requesters[index]));

            _pathfinder.FindAll(_queries);
            uint tick = (uint)_game.simulationTick.Value;

            for (int index = 0; index < searches; index++)
                WritePath(requesters[index], index, tick);
        }

        private PathQuery QueryOf(GameEntity entity)
        {
            PathQuery query = PathQuery.Create(entity.pathAgent.Value, entity.position.Value, entity.findPathSelfRequest.Goal, _settings.MaxVisitedNodes);

            if (entity.hasFlight == false)
                return query;

            MobSpeciesDefinition species = entity.hasMobSpeciesId ? _mobs.SpeciesById(entity.mobSpeciesId.Value) : null;

            if (species == null)
                return query.WithFlight(entity.flight.TargetHeight);

            GameEntity target = entity.hasMobTarget ? _game.GetEntityWithNetworkId(entity.mobTarget.NetworkId) : null;
            bool followsLivingTarget = target != null && target.isDead == false && target.hasPosition;

            PathQuery flightQuery = query.WithFlightNavigation(species.HoverHeight, species.FlightNavigation, followsLivingTarget);
            bool isGoalAtEnemy = followsLivingTarget && FlightGoalRules.IsGoalAtEnemy(entity, entity.findPathSelfRequest.Goal, _mobs.RepathDistance);

            return isGoalAtEnemy ? flightQuery.WithGoalAtEnemy() : flightQuery;
        }

        private void WritePath(GameEntity entity, int index, uint tick)
        {
            PathSearchSummary summary = _pathfinder.SummaryAt(index);

            entity.ReplacePath(
                _pathfinder.WaypointsAt(index),
                entity.findPathSelfRequest.Goal,
                summary.ReachesGoal,
                summary.Failure,
                summary.VisitedNodes,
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
