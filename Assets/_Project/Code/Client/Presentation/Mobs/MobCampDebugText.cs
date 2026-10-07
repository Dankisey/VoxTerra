using System.Collections.Generic;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.World;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Состояние ближайшего лагеря из серверных компонентов, включая память после смерти всех мобов.</summary>
    public sealed class MobCampDebugText
    {
        private const int PROTECTION_MARGIN_CHUNKS = 1;
        private const int SECONDS_PER_MINUTE = 60;

        private readonly GameContext _game;
        private readonly IGroup<GameEntity> _places;
        private readonly List<GameEntity> _buffer = new();

        public MobCampDebugText(GameContext game)
        {
            _game = game;
            _places = game.GetGroup(GameMatcher.MobSpawnBounds);
        }

        public string Build(float3 position)
        {
            GameEntity closest = ClosestCamp(position);

            if (closest == null)
                return "Camp: none nearby";

            MobSpawnKey key = KeyOf(closest);
            MobSpawnBounds bounds = closest.mobSpawnBounds.Value;
            string countdown = CountdownOf(key);
            int3 min = bounds.MinChunk - PROTECTION_MARGIN_CHUNKS;
            int3 max = bounds.MaxChunk + PROTECTION_MARGIN_CHUNKS;

            return $"Camp {key.Column.x}/{key.Column.y} · seed {key.Seed}\n"
                + $"restore {countdown}\n"
                + $"protected chunks {min.x}/{min.y}/{min.z} → {max.x}/{max.y}/{max.z}";
        }

        private GameEntity ClosestCamp(float3 position)
        {
            GameEntity closest = null;
            float nearestSquared = float.MaxValue;

            foreach (GameEntity place in _places.GetEntities(_buffer))
            {
                bool hasKey = place.hasMobSpawnGroupKey || place.hasMobSpawnKey;
                bool isCamp = hasKey && KeyOf(place).Kind == MobSpawnKind.Camp;

                if (isCamp == false)
                    continue;

                MobSpawnBounds bounds = place.mobSpawnBounds.Value;
                float3 min = (float3)bounds.MinChunk * WorldConstants.CHUNK_SIZE;
                float3 max = (float3)(bounds.MaxChunk + 1) * WorldConstants.CHUNK_SIZE;
                float distanceSquared = math.lengthsq(position - math.clamp(position, min, max));
                bool isNearer = distanceSquared < nearestSquared;
                bool isSameDistanceEarlierKey = distanceSquared == nearestSquared && closest != null && KeyOf(place).CompareTo(KeyOf(closest)) < 0;
                bool canReplaceClosest = closest == null || isNearer || isSameDistanceEarlierKey;

                if (canReplaceClosest)
                {
                    closest = place;
                    nearestSquared = distanceSquared;
                }
            }

            return closest;
        }

        private string CountdownOf(MobSpawnKey key)
        {
            GameEntity group = _game.GetEntityWithMobSpawnGroupKey(key);
            bool hasCountdown = group != null && group.hasMobRespawnCountdown;

            if (hasCountdown == false)
                return "no active countdown";

            MobRespawnCountdownComponent countdown = group.mobRespawnCountdown;
            int seconds = countdown.RemainingTicks / SimulationTime.TICK_RATE;

            if (countdown.RemainingTicks % SimulationTime.TICK_RATE != 0)
                seconds++;

            int minutes = seconds / SECONDS_PER_MINUTE;
            int remainder = seconds % SECONDS_PER_MINUTE;
            string state = countdown.IsPaused ? "paused · player near" : "counting";

            return $"{minutes}:{remainder:00} · {countdown.RemainingTicks} t · {state}";
        }

        /// <remarks>Чистое чтение одного и того же ключа у живого моба и у общей памяти лагеря.</remarks>
        private static MobSpawnKey KeyOf(GameEntity place)
        {
            return place.hasMobSpawnGroupKey ? place.mobSpawnGroupKey.Value : place.mobSpawnKey.Value.ToGroupKey();
        }
    }
}
