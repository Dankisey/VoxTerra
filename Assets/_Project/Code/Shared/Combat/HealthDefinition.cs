using System;
using _Project.Code.Shared.EntitasCore;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Серверно разделяемые базовые числа здоровья, смерти и возрождения.</summary>
    [Serializable]
    public sealed class HealthDefinition
    {
        public const float DEFAULT_MAX_HEALTH = 100f;
        public const float DEFAULT_REGEN_PER_TICK = 1f / SimulationTime.TICK_RATE;
        public const int DEFAULT_REGEN_DELAY_TICKS = 90;
        public const int DEFAULT_RESPAWN_TICKS = 90;
        public const int DEFAULT_SPAWN_PROTECTION_TICKS = 60;

        private static readonly HealthDefinition DefaultDefinition = new HealthDefinition();

        [Tooltip("Full health pool of a player.")]
        [SerializeField, Min(1f)] private float _maxHealth = DEFAULT_MAX_HEALTH;

        [Tooltip("Health regained per tick once regeneration resumes.")]
        [SerializeField, Min(0f)] private float _regenPerTick = DEFAULT_REGEN_PER_TICK;

        [Tooltip("Ticks after taking damage during which health does not regenerate at all.")]
        [SerializeField, Min(0)] private int _regenDelayTicks = DEFAULT_REGEN_DELAY_TICKS;

        [Tooltip("Ticks a dead player waits before respawning.")]
        [SerializeField, Min(0)] private int _respawnTicks = DEFAULT_RESPAWN_TICKS;

        [Tooltip("Ticks after appearing in the world during which the player cannot be hurt.")]
        [SerializeField, Min(0)] private int _spawnProtectionTicks = DEFAULT_SPAWN_PROTECTION_TICKS;

        public float MaxHealth => _maxHealth;
        public float RegenPerTick => _regenPerTick;
        public int RegenDelayTicks => _regenDelayTicks;
        public int RespawnTicks => _respawnTicks;
        public int SpawnProtectionTicks => _spawnProtectionTicks;

        public static HealthDefinition Default => DefaultDefinition;
    }
}
