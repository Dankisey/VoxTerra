using System;
using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Ищет пачку путей заданиями Burst на всех ядрах и ждёт их до возврата.</summary>
    /// <remarks>
    /// Запросы пачки с одной клеткой цели и одинаковым телом — стая: первый из них вожак, его путь считается
    /// полностью, остальные ищут только дорогу до его следа. Поэтому две волны: вожаки параллельно, затем
    /// последователи параллельно. Ждать обе волны обязательно: пока задание читает хранилище чанков, мир
    /// менять нельзя, а правит его главный поток между тиками. Нативная память поисков живёт всю сессию.
    /// </remarks>
    public sealed class ParallelPathfinder : IDisposable
    {
        private const int NO_LEADER = -1;

        private readonly List<PathSearchSlot> _slots = new List<PathSearchSlot>();
        private readonly List<int> _leaders = new List<int>();
        private readonly ChunkStore _store;
        private readonly BlockPropertyTables _blockTables;
        private readonly PathGraph _graph;

        public ParallelPathfinder(ChunkStore store, BlockPropertyTables blockTables, PathGraph graph)
        {
            _store = store;
            _blockTables = blockTables;
            _graph = graph;
        }

        /// <summary>Ищет все пути пачки; итог запроса — по его номеру в пачке.</summary>
        public void FindAll(IReadOnlyList<PathQuery> queries)
        {
            EnsureSlots(queries.Count);
            FindLeaders(queries);

            ChunkBlockReader blocks = new ChunkBlockReader(_store.CreateView(), _blockTables.IsSolid);
            PathGraphView graph = _graph.View;
            RunLeaders(queries, blocks, graph);
            RunFollowers(queries, blocks, graph);
        }

        /// <summary>Один путь сразу — для тестов и разовых вопросов.</summary>
        public void Find(PathQuery query, PathSearchResult result)
        {
            FindAll(new[] { query });
            CopyTo(0, result);
        }

        public PathSearchSummary SummaryAt(int index)
        {
            return _slots[index].Summary;
        }

        public PathWaypoint[] WaypointsAt(int index)
        {
            return _slots[index].WaypointsToArray();
        }

        public void CopyTo(int index, PathSearchResult result)
        {
            _slots[index].CopyTo(result);
        }

        public void Dispose()
        {
            foreach (PathSearchSlot slot in _slots)
                slot.Dispose();

            _slots.Clear();
        }

        /// <remarks>Вожак запроса — более ранний вожак пачки с той же клеткой цели и тем же телом; иначе он вожак сам.</remarks>
        private void FindLeaders(IReadOnlyList<PathQuery> queries)
        {
            _leaders.Clear();

            for (int index = 0; index < queries.Count; index++)
            {
                int leader = NO_LEADER;

                for (int earlier = 0; earlier < index && leader == NO_LEADER; earlier++)
                {
                    bool isEarlierLeader = _leaders[earlier] == NO_LEADER;

                    if (isEarlierLeader && IsSameGroup(queries[earlier], queries[index]))
                        leader = earlier;
                }

                _leaders.Add(leader);
            }
        }

        private void RunLeaders(IReadOnlyList<PathQuery> queries, ChunkBlockReader blocks, PathGraphView graph)
        {
            NativeList<JobHandle> handles = new NativeList<JobHandle>(queries.Count, Allocator.Temp);

            for (int index = 0; index < queries.Count; index++)
            {
                if (_leaders[index] == NO_LEADER)
                {
                    int bodyClassIndex = _graph.BodyClassIndexOf(queries[index].Agent);
                    handles.Add(_slots[index].CreateJob(blocks, graph, bodyClassIndex, queries[index]).Schedule());
                }
            }

            JobHandle.CompleteAll(handles.AsArray());
            handles.Dispose();
        }

        private void RunFollowers(IReadOnlyList<PathQuery> queries, ChunkBlockReader blocks, PathGraphView graph)
        {
            NativeList<JobHandle> handles = new NativeList<JobHandle>(queries.Count, Allocator.Temp);

            for (int index = 0; index < queries.Count; index++)
            {
                if (_leaders[index] == NO_LEADER)
                    _slots[index].IndexTrail();
            }

            for (int index = 0; index < queries.Count; index++)
            {
                int leader = _leaders[index];

                if (leader != NO_LEADER)
                {
                    int bodyClassIndex = _graph.BodyClassIndexOf(queries[index].Agent);
                    handles.Add(_slots[index].CreateJobFollowing(blocks, graph, bodyClassIndex, queries[index], _slots[leader]).Schedule());
                }
            }

            JobHandle.CompleteAll(handles.AsArray());
            handles.Dispose();
        }

        private void EnsureSlots(int count)
        {
            while (_slots.Count < count)
                _slots.Add(new PathSearchSlot());
        }

        private static bool IsSameGroup(PathQuery first, PathQuery second)
        {
            int width = first.Agent.Width;
            bool isSameBody = first.Agent.Equals(second.Agent);
            int3 firstGoal = PathFootprint.CellOf(first.GoalFeet, width);
            int3 secondGoal = PathFootprint.CellOf(second.GoalFeet, width);

            return isSameBody && math.all(firstGoal == secondGoal);
        }
    }
}
