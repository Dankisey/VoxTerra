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

        [Tooltip("Full health pool of a player.")]
        [SerializeField, Min(1f)] private float _maxHealth = DEFAULT_MAX_HEALTH;

        [Tooltip("Health regained per tick once regeneration resumes.")]
        [SerializeField, Min(0f)] private float _regenPerTick = DEFAULT_REGEN_PER_TICK;

        [Tooltip("Ticks after taking damage during which health does not regenerate at all.")]
        [SerializeField, Min(0)] private int _regenDelayTicks = DEFAULT_REGEN_DELAY_TICKS;

        [Tooltip("Ticks a dead player waits before respawning.")]
        [SerializeField, Min(0)] private int _respawnTicks = DEFAULT_RESPAWN_TICKS;

        [Tooltip("Status put on a player who appears or respawns in the world. Its duration is how long the player cannot be hurt. Empty means no protection.")]
        [SerializeField] private StatusDefinition _spawnProtectionStatus;

        public float MaxHealth => _maxHealth;
        public float RegenPerTick => _regenPerTick;
        public int RegenDelayTicks => _regenDelayTicks;
        public int RespawnTicks => _respawnTicks;
        public StatusDefinition SpawnProtectionStatus => _spawnProtectionStatus;

        /// <summary>Новый экземпляр со значениями по умолчанию.</summary>
        /// <remarks>
        /// Каждый раз новый, а не общий: Unity загружает сериализованный блок каталога прямо
        /// в объект из инициализатора поля, и общий экземпляр получал чужие ссылки на статусы.
        /// </remarks>
        public static HealthDefinition Default => new HealthDefinition();

        public HealthDefinition WithSpawnProtectionStatus(StatusDefinition spawnProtectionStatus)
        {
            _spawnProtectionStatus = spawnProtectionStatus;

            return this;
        }
    }
}
