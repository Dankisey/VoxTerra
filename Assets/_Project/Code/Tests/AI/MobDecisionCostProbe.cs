using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Entitas.VisualDebugging.Unity;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;

namespace _Project.Code.Tests.AI
{
    [Explicit("Measurement, run manually")]
    public sealed class MobDecisionCostProbe
    {
        private const string MOB_SYSTEM_NAME_PART = "Mob";
        private const string PACK_SYSTEM_NAME_PART = "Pack";
        private const int SEED = 7;
        private const int AGGRESSIVE_COUNT = 12;
        private const float AGGRESSIVE_RING_RADIUS = 7f;
        private const int CALM_COLUMNS = 4;
        private const int CALM_ROWS = 7;
        private const float CALM_FIRST_X = 30f;
        private const float CALM_FIRST_Z = -18f;
        private const float CALM_SPACING_X = 4f;
        private const float CALM_SPACING_Z = 6f;
        private const int WARMUP_TICKS = 60;
        private const int MEASURED_TICKS = 300;
        private const uint HASH_SEED = 2166136261u;
        private const uint HASH_PRIME = 16777619u;

        [Test]
        public void FortyWolvesWithTwelveInCombat_ReportTheCostOfAiSystems()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            scene.SpawnDurablePlayer(new float3(0f, MobTestScene.GROUND, 0f));
            List<GameEntity> wolves = SpawnWolves(scene);

            scene.RunTicks(WARMUP_TICKS);
            ResetDurations(scene.Simulation.Root);

            Stopwatch stopwatch = Stopwatch.StartNew();
            double worstTickMilliseconds = 0d;
            long heapGrowthBytes = 0L;
            int ticksWithCollection = 0;

            for (int tick = 0; tick < MEASURED_TICKS; tick++)
            {
                int collectionsBefore = GC.CollectionCount(0);
                long usedBefore = Profiler.GetMonoUsedSizeLong();
                long tickStart = stopwatch.ElapsedTicks;
                scene.RunTicks(1);
                double tickMilliseconds = (stopwatch.ElapsedTicks - tickStart) * 1000d / Stopwatch.Frequency;
                long usedAfter = Profiler.GetMonoUsedSizeLong();
                bool hasCollected = GC.CollectionCount(0) != collectionsBefore;
                worstTickMilliseconds = math.max(worstTickMilliseconds, tickMilliseconds);

                if (hasCollected)
                    ticksWithCollection++;
                else
                    heapGrowthBytes += math.max(0L, usedAfter - usedBefore);
            }

            stopwatch.Stop();
            string report = ReportOf(scene, wolves, stopwatch.Elapsed.TotalMilliseconds, worstTickMilliseconds, heapGrowthBytes, ticksWithCollection);
            Debug.Log(report);
            TestContext.WriteLine(report);
        }

        private List<GameEntity> SpawnWolves(MobTestScene scene)
        {
            List<GameEntity> wolves = new List<GameEntity>();

            for (int index = 0; index < AGGRESSIVE_COUNT; index++)
            {
                float angle = 2f * math.PI * index / AGGRESSIVE_COUNT;
                float3 offset = new float3(math.sin(angle), 0f, math.cos(angle)) * AGGRESSIVE_RING_RADIUS;
                float yawTowardThePlayer = angle + math.PI;
                wolves.Add(scene.SpawnWolf(new float3(offset.x, MobTestScene.GROUND, offset.z), yawTowardThePlayer));
            }

            for (int column = 0; column < CALM_COLUMNS; column++)
            {
                for (int row = 0; row < CALM_ROWS; row++)
                {
                    float3 feet = new float3(
                        CALM_FIRST_X + column * CALM_SPACING_X,
                        MobTestScene.GROUND,
                        CALM_FIRST_Z + row * CALM_SPACING_Z
                    );
                    float yawAwayFromThePlayer = math.PI * 0.5f;
                    wolves.Add(scene.SpawnWolf(feet, yawAwayFromThePlayer));
                }
            }

            return wolves;
        }

        private void ResetDurations(DebugSystems systems)
        {
            systems.ResetDurations();

            foreach (SystemInfo info in systems.executeSystemInfos)
            {
                if (info.system is DebugSystems nested)
                    ResetDurations(nested);
            }
        }

        private string ReportOf(
            MobTestScene scene,
            List<GameEntity> wolves,
            double totalMilliseconds,
            double worstTickMilliseconds,
            long heapGrowthBytes,
            int ticksWithCollection
        )
        {
            int inCombat = 0;

            foreach (GameEntity wolf in wolves)
            {
                if (wolf.isEnabled && wolf.hasMobTarget)
                    inCombat++;
            }

            StringBuilder report = new StringBuilder();
            report.AppendLine($"[MobDecisionCostProbe] wolves {wolves.Count}, with target {inCombat}, ticks {MEASURED_TICKS}, outcome {OutcomeHashOf(wolves):X8}");
            report.AppendLine($"tick avg {totalMilliseconds / MEASURED_TICKS:F4} ms, worst {worstTickMilliseconds:F4} ms, heap growth {heapGrowthBytes} bytes, ticks with GC {ticksWithCollection}");
            AppendAiSystems(scene.Simulation.Root, report);

            return report.ToString();
        }

        private uint OutcomeHashOf(List<GameEntity> wolves)
        {
            uint hash = HASH_SEED;

            foreach (GameEntity wolf in wolves)
            {
                bool isAlive = wolf.isEnabled;
                hash = Mix(hash, isAlive ? 1u : 0u);

                if (isAlive == false)
                    continue;

                float3 position = wolf.position.Value;
                hash = Mix(hash, math.asuint(position.x));
                hash = Mix(hash, math.asuint(position.y));
                hash = Mix(hash, math.asuint(position.z));
                hash = Mix(hash, wolf.mobPackId.Value);
                hash = Mix(hash, (uint)wolf.mobBehaviourState.StateIndex);
                hash = Mix(hash, wolf.hasMobTarget ? wolf.mobTarget.NetworkId : 0u);
                hash = Mix(hash, wolf.hasPackAttackPermission ? wolf.packAttackPermission.GrantedAtTick : 0u);
            }

            return hash;
        }

        private uint Mix(uint hash, uint value)
        {
            return (hash ^ value) * HASH_PRIME;
        }

        private void AppendAiSystems(DebugSystems systems, StringBuilder report)
        {
            foreach (SystemInfo info in systems.executeSystemInfos)
            {
                if (info.system is DebugSystems nested)
                {
                    AppendAiSystems(nested, report);

                    continue;
                }

                string name = info.systemName;
                bool isAiSystem = name.Contains(MOB_SYSTEM_NAME_PART) || name.Contains(PACK_SYSTEM_NAME_PART);

                if (isAiSystem)
                    report.AppendLine($"{name}: {info.accumulatedExecutionDuration / MEASURED_TICKS:F4} ms");
            }
        }
    }
}
