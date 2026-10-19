using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    /// <summary>Плотность лагерей, размещение мобов и сроки восстановления в целых тиках.</summary>
    [Serializable]
    public sealed class MobSpawnSettings
    {
        private const float DEFAULT_CAMP_CHANCE = 1f / 16f;
        private const float DEFAULT_MOB_SPACING = 3f;
        private const int DEFAULT_RESPAWN_TICKS = 27000;
        private const float DEFAULT_WANDERER_CHANCE = 1f / 128f;
        private const float DEFAULT_MIN_WANDERER_DISTANCE = 24f;
        private const float DEFAULT_VIEW_ANGLE_DEGREES = 160f;
        private const int DEFAULT_CHECK_INTERVAL_TICKS = 30;
        private const int DEFAULT_MAX_SPAWNS_PER_CHECK = 2;

        [Tooltip("Enable seed-based camps and rare wanderers. Debug spawning remains separate.")]
        [SerializeField] private bool _enabled = true;

        [Tooltip("Chance of one camp in each horizontal chunk column. The seed chooses its presence once, independently from load order.")]
        [Range(0f, 1f)] [SerializeField] private float _campChance = DEFAULT_CAMP_CHANCE;

        [Tooltip("Camps the world picks from by their weight. Each camp keeps its creatures as one group with its own attack queue.")]
        [SerializeField] private List<MobCampDefinition> _camps = new List<MobCampDefinition>();

        [Tooltip("Kinds a rare wanderer picks from by weight. Keep leaders out: they belong to camps.")]
        [SerializeField] private List<MobSpeciesChance> _wanderers = new List<MobSpeciesChance>();

        [Tooltip("Distance between neighboring camp slots, in meters. A free supported volume is still required.")]
        [Min(0.1f)] [SerializeField] private float _mobSpacing = DEFAULT_MOB_SPACING;

        [Tooltip("Shared camp countdown, reset by each death and paused near players. 30 ticks are one second; 27000 ticks are 15 minutes.")]
        [Min(1)] [SerializeField] private int _respawnTicks = DEFAULT_RESPAWN_TICKS;

        [Tooltip("Chance of one rare wanderer slot in each horizontal chunk column.")]
        [Range(0f, 1f)] [SerializeField] private float _wandererChance = DEFAULT_WANDERER_CHANCE;

        [Tooltip("Wanderers never appear closer than this horizontal distance to any player, in meters.")]
        [Min(0f)] [SerializeField] private float _minWandererDistance = DEFAULT_MIN_WANDERER_DISTANCE;

        [Tooltip("Player view cone that prevents a wanderer appearing inside it. The server also checks unobstructed sight.")]
        [Range(0f, 360f)] [SerializeField] private float _viewAngleDegrees = DEFAULT_VIEW_ANGLE_DEGREES;

        [Tooltip("Ticks between spawn checks. 30 ticks are one second.")]
        [Min(1)] [SerializeField] private int _checkIntervalTicks = DEFAULT_CHECK_INTERVAL_TICKS;

        [Tooltip("Spawn budget per check. One whole camp may exceed it so its creatures appear together.")]
        [Min(1)] [SerializeField] private int _maxSpawnsPerCheck = DEFAULT_MAX_SPAWNS_PER_CHECK;

        public bool IsEnabled => _enabled;
        public float CampChance => _campChance;
        public IReadOnlyList<MobCampDefinition> Camps => _camps;
        public IReadOnlyList<MobSpeciesChance> Wanderers => _wanderers;
        public float MobSpacing => _mobSpacing;
        public int RespawnTicks => _respawnTicks;
        public float WandererChance => _wandererChance;
        public float MinWandererDistance => _minWandererDistance;
        public float ViewAngleDegrees => _viewAngleDegrees;
        public int CheckIntervalTicks => _checkIntervalTicks;
        public int MaxSpawnsPerCheck => _maxSpawnsPerCheck;

        public MobSpawnSettings WithEnabled(bool isEnabled)
        {
            _enabled = isEnabled;

            return this;
        }

        public MobSpawnSettings WithCampChance(float campChance)
        {
            _campChance = campChance;

            return this;
        }

        public MobSpawnSettings WithCamps(params MobCampDefinition[] camps)
        {
            _camps = new List<MobCampDefinition>(camps);

            return this;
        }

        public MobSpawnSettings WithWanderers(params MobSpeciesChance[] wanderers)
        {
            _wanderers = new List<MobSpeciesChance>(wanderers);

            return this;
        }

        /// <remarks>Вид, который уже есть в списке, не добавляется второй раз.</remarks>
        public void AddWandererIfMissingForAuthoring(MobSpeciesChance chance)
        {
            foreach (MobSpeciesChance existing in _wanderers)
            {
                if (existing != null && existing.Species == chance.Species)
                    return;
            }

            _wanderers.Add(chance);
        }

        public void AddCampForAuthoring(MobCampDefinition camp)
        {
            if (camp != null && _camps.Contains(camp) == false)
                _camps.Add(camp);
        }

        public MobSpawnSettings WithMobSpacing(float mobSpacing)
        {
            _mobSpacing = mobSpacing;

            return this;
        }

        public MobSpawnSettings WithRespawnTicks(int respawnTicks)
        {
            _respawnTicks = respawnTicks;

            return this;
        }

        public MobSpawnSettings WithWandererChance(float wandererChance)
        {
            _wandererChance = wandererChance;

            return this;
        }

        public MobSpawnSettings WithMinWandererDistance(float minWandererDistance)
        {
            _minWandererDistance = minWandererDistance;

            return this;
        }

        public MobSpawnSettings WithViewAngleDegrees(float viewAngleDegrees)
        {
            _viewAngleDegrees = viewAngleDegrees;

            return this;
        }

        public MobSpawnSettings WithCheckIntervalTicks(int checkIntervalTicks)
        {
            _checkIntervalTicks = checkIntervalTicks;

            return this;
        }

        public MobSpawnSettings WithMaxSpawnsPerCheck(int maxSpawnsPerCheck)
        {
            _maxSpawnsPerCheck = maxSpawnsPerCheck;

            return this;
        }
    }
}
