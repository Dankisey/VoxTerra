using System.Collections.Generic;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Правила хранения одинакового статуса.</summary>
    public enum StatusStackPolicy : byte
    {
        RefreshDuration,
        AddStack,
        ReplaceStronger
    }

    /// <summary>Считается ли стопка общей или отдельной на каждый источник.</summary>
    public enum StatusStackScope : byte
    {
        Global,
        PerSource
    }

    /// <summary>Периодический или временный эффект, висящий на цели.</summary>
    /// <remarks>
    /// Наборы статусов ограничены (<see cref="CombatRuntimeLimits"/>), потому что целиком
    /// входят в состояние: снапшот обязан сниматься и восстанавливаться без коллекций
    /// переменной длины.
    /// </remarks>
    [CreateAssetMenu(fileName = "Status", menuName = "CubePG/Combat/Status")]
    public sealed class StatusDefinition : CombatDefinition
    {
        [Tooltip("Animation the presentation plays while this status is on a target.")]
        [SerializeField] private CombatAnimationDefinition _animation;

        [Tooltip("How long the status lasts, in ticks.")]
        [Min(0)] [SerializeField] private int _durationTicks;

        [Tooltip("How many stacks of the same status may be held at once.")]
        [Min(1)] [SerializeField] private int _maxStacks = 1;

        [Tooltip("What happens when the same status is applied again.")]
        [SerializeField] private StatusStackPolicy _stackPolicy;

        [Tooltip("Whether stacks are shared by every source or counted per source.")]
        [SerializeField] private StatusStackScope _stackScope;

        [Tooltip("Whether the status is dropped when the target dies.")]
        [SerializeField] private bool _removeOnDeath;

        [Tooltip("How many separate sources may hold this status on one target at once.")]
        [Min(1)] [SerializeField] private int _maximumSourceInstances = 1;

        [Tooltip("How often the periodic effects below fire, in ticks.")]
        [Min(1)] [SerializeField] private int _periodTicks = 1;

        [Tooltip("Effects fired on every period. Leave empty for a status that only carries stat modifiers.")]
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _periodicEffects = new List<CombatEffectData>();

        /// <summary>Движение, которое отображение показывает на этот статус.</summary>
        public CombatAnimationDefinition Animation => _animation;

        public int DurationTicks => _durationTicks;
        public int MaxStacks => _maxStacks;
        public StatusStackPolicy StackPolicy => _stackPolicy;
        public StatusStackScope StackScope => _stackScope;
        public bool RemoveOnDeath => _removeOnDeath;
        public int MaximumSourceInstances => _maximumSourceInstances;
        public int PeriodTicks => _periodTicks;
        public IReadOnlyList<CombatEffectData> PeriodicEffects => _periodicEffects;

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        public static StatusDefinition Create(
            ushort id,
            CombatAnimationDefinition animation,
            int durationTicks,
            int periodTicks,
            params CombatEffectData[] periodicEffects)
        {
            return Create(
                id,
                animation,
                durationTicks,
                periodTicks,
                1,
                StatusStackPolicy.RefreshDuration,
                StatusStackScope.Global,
                true,
                1,
                periodicEffects);
        }

        /// <summary>Собирает определение в памяти со всеми правилами стопки.</summary>
        public static StatusDefinition Create(
            ushort id,
            CombatAnimationDefinition animation,
            int durationTicks,
            int periodTicks,
            int maxStacks,
            StatusStackPolicy stackPolicy,
            StatusStackScope stackScope,
            bool removeOnDeath,
            int maximumSourceInstances,
            params CombatEffectData[] periodicEffects)
        {
            StatusDefinition definition = CreateInstance<StatusDefinition>();
            definition.SetId(id);
            definition._animation = animation;
            definition._durationTicks = durationTicks;
            definition._periodTicks = periodTicks;
            definition._maxStacks = maxStacks;
            definition._stackPolicy = stackPolicy;
            definition._stackScope = stackScope;
            definition._removeOnDeath = removeOnDeath;
            definition._maximumSourceInstances = maximumSourceInstances;
            definition._periodicEffects = new List<CombatEffectData>(periodicEffects);

            return definition;
        }
    }
}
