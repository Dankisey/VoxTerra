using System;
using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Navigation;
using Entitas;
using UnityEngine;
using _Project.Code.Shared.Gameplay.Features.Navigation;

namespace _Project.Code.Shared.Gameplay.Features.Navigation.Systems
{

    public sealed class FindRequestedPathsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _searched = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<PathQuery> _queries = new List<PathQuery>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _oldestFirst;
        private readonly GameContext _game;
        private readonly ParallelPathfinder _pathfinder;
        private readonly PathSearchSettings _settings;
        private readonly MobSettings _mobs;
        private readonly IGroup<GameEntity> _requests;
        private readonly FlightGoalRules _flightGoalRules;

        public FindRequestedPathsSystem(Contexts contexts, ParallelPathfinder pathfinder, PathSearchSettings settings, MobSettings mobs,
            FlightGoalRules flightGoalRulesDependency
        )
        {
            _oldestFirst = CompareRequests;
            _flightGoalRules = flightGoalRulesDependency;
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
            _searched.Clear();
            _queries.Clear();

            for (int index = 0; index < requesters.Count && _queries.Count < _settings.SearchesPerTick; index++)
            {
                GameEntity requester = requesters[index];

                if (TryCreateQuery(requester, out PathQuery query))
                {
                    _searched.Add(requester);
                    _queries.Add(query);
                }
                else
                {
                    requester.RemoveFindPathSelfRequest();
                }
            }

            if (_queries.Count == 0)
                return;

            _pathfinder.FindAll(_queries);
            uint tick = (uint)_game.simulationTick.Value;

            for (int index = 0; index < _searched.Count; index++)
                WritePath(_searched[index], index, tick);
        }

        private bool TryCreateQuery(GameEntity entity, out PathQuery query)
        {
            query = new PathQuery(entity.pathAgent.Value, entity.position.Value, entity.findPathSelfRequest.Goal, _settings.MaxVisitedNodes);

            if (entity.hasFlight == false)
                return true;

            MobSpeciesDefinition species = entity.hasMobSpeciesId ? _mobs.SpeciesById(entity.mobSpeciesId.Value) : null;

            if (species == null)
            {
                uint networkId = entity.networkId.Value;
                Debug.LogError($"Flyer {networkId} has no species: hover and flight heights are unknown; path search skipped");

                return false;
            }

            GameEntity target = entity.hasMobTarget ? _game.GetEntityWithNetworkId(entity.mobTarget.NetworkId) : null;
            bool followsLivingTarget = target != null && target.isDead == false && target.hasPosition;

            query = query.WithFlightNavigation(species.HoverHeight, species.FlightNavigation, followsLivingTarget);
            bool isGoalAtEnemy = followsLivingTarget && _flightGoalRules.IsGoalAtEnemy(entity, entity.findPathSelfRequest.Goal, _mobs.RepathDistance);

            if (isGoalAtEnemy)
                query = query.WithGoalAtEnemy();

            return true;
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

        private int CompareRequests(GameEntity left, GameEntity right)
        {
            int byTick = left.findPathSelfRequest.RequestedAtTick.CompareTo(right.findPathSelfRequest.RequestedAtTick);

            return byTick != 0 ? byTick : left.networkId.Value.CompareTo(right.networkId.Value);
        }
    }
}
