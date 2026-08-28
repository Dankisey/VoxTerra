using System;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Общий ресурс способностей: потолок, задержка и скорость восстановления.</summary>
    /// <remarks>
    /// Ресурс один на все способности сознательно: в M5 классов ещё нет, а способ наполнения
    /// у будущих классов будет задаваться конфигом, а не отдельным кодом на каждый класс.
    /// </remarks>
    [Serializable]
    public sealed class AbilityResourceDefinition
    {
        private static readonly AbilityResourceDefinition DefaultDefinition = new AbilityResourceDefinition();

        public const float DEFAULT_MAX = 100f;
        public const float DEFAULT_REGEN_PER_TICK = 0.5f;
        public const int DEFAULT_REGEN_DELAY_TICKS = 30;

        [SerializeField, Min(1f)] private float _max = DEFAULT_MAX;
        [SerializeField, Min(0f)] private float _regenPerTick = DEFAULT_REGEN_PER_TICK;
        [SerializeField, Min(0)] private int _regenDelayTicks = DEFAULT_REGEN_DELAY_TICKS;

        public float Max => _max;
        public float RegenPerTick => _regenPerTick;
        public int RegenDelayTicks => _regenDelayTicks;

        public static AbilityResourceDefinition Default => DefaultDefinition;
    }
}
