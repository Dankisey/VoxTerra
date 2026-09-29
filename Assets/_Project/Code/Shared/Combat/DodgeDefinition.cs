using System;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Числа скользящего рывка из серверно разделяемого боевого каталога.</summary>
    [Serializable]
    public sealed class DodgeDefinition
    {
        public const int DEFAULT_DURATION_TICKS = 12;
        public const int DEFAULT_IFRAME_START_TICK = 1;
        public const float DEFAULT_SPEED = 12f;
        public const float DEFAULT_STAMINA_MAX = 100f;
        public const float DEFAULT_STAMINA_COST = 30f;
        public const float DEFAULT_STAMINA_REGEN_PER_TICK = 2f;
        public const int DEFAULT_STAMINA_REGEN_BLOCK_TICKS = 15;

        [Tooltip("How long the dodge lasts, in ticks. Ordinary input cannot cut it short.")]
        [SerializeField, Min(0)] private int _durationTicks = DEFAULT_DURATION_TICKS;

        [Tooltip("Tick of the dodge, counted from its start, on which the dodge frames status goes on. Later than the start on purpose: the dodge must be committed to, not free.")]
        [SerializeField, Min(0)] private int _iframeStartTick = DEFAULT_IFRAME_START_TICK;

        [Tooltip("Status the dodge puts on the character at the tick above. Its duration is how long the character cannot be hurt. Empty means the dodge has no invulnerability.")]
        [SerializeField] private StatusDefinition _iframeStatus;

        [Tooltip("Speed of the dodge in meters per second. Ordinary movement input does not overwrite it.")]
        [SerializeField, Min(0f)] private float _speed = DEFAULT_SPEED;

        [Tooltip("Full stamina pool.")]
        [SerializeField, Min(0f)] private float _staminaMax = DEFAULT_STAMINA_MAX;

        [Tooltip("Stamina one dodge costs.")]
        [SerializeField, Min(0f)] private float _staminaCost = DEFAULT_STAMINA_COST;

        [Tooltip("Stamina regained per tick once regeneration resumes.")]
        [SerializeField, Min(0f)] private float _staminaRegenPerTick = DEFAULT_STAMINA_REGEN_PER_TICK;

        [Tooltip("Ticks after a dodge during which stamina does not regenerate at all.")]
        [SerializeField, Min(0)] private int _staminaRegenBlockTicks = DEFAULT_STAMINA_REGEN_BLOCK_TICKS;

        public int DurationTicks => _durationTicks;
        public int IframeStartTick => _iframeStartTick;
        public StatusDefinition IframeStatus => _iframeStatus;
        public float Speed => _speed;
        public float StaminaMax => _staminaMax;
        public float StaminaCost => _staminaCost;
        public float StaminaRegenPerTick => _staminaRegenPerTick;
        public int StaminaRegenBlockTicks => _staminaRegenBlockTicks;

        /// <summary>Новый экземпляр со значениями по умолчанию.</summary>
        /// <remarks>
        /// Каждый раз новый, а не общий: Unity загружает сериализованный блок каталога прямо
        /// в объект из инициализатора поля, и общий экземпляр получал чужие ссылки на статусы.
        /// </remarks>
        public static DodgeDefinition Default => new DodgeDefinition();

        public DodgeDefinition WithIframeStatus(StatusDefinition iframeStatus)
        {
            _iframeStatus = iframeStatus;

            return this;
        }
    }
}
