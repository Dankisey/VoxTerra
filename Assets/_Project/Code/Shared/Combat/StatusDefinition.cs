using System.Collections.Generic;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Что делает повторное наложение того же статуса.</summary>
    /// <remarks>
    /// <see cref="ExtendDuration"/> прибавляет свою длительность к оставшемуся сроку, а не начинает
    /// срок заново. Новые значения добавляются в конец: номер значения входит в хэш контента.
    /// </remarks>
    public enum StatusStackPolicy : byte
    {
        RefreshDuration,
        AddStack,
        ReplaceStronger,
        ExtendDuration
    }

    /// <summary>Считается ли стопка общей или отдельной на каждый источник.</summary>
    public enum StatusStackScope : byte
    {
        Global,
        PerSource
    }

    /// <summary>Контейнер эффектов, которые живут на цели заданное число тиков.</summary>
    /// <remarks>
    /// Всё, что длится, — статус: баффы статов, неуязвимость, невидимость, окно парирования.
    /// Эффекты внутри двух видов: периодические срабатывают раз в период, длящиеся действуют,
    /// пока статус висит. Наборы статусов ограничены (<see cref="CombatRuntimeLimits"/>), потому
    /// что целиком входят в состояние: снапшот обязан сниматься без коллекций переменной длины.
    /// </remarks>
    [CreateAssetMenu(fileName = "Status", menuName = "CubePG/Combat/Status")]
    public sealed class StatusDefinition : CombatDefinition
    {
        private const int SINGLE_STACK = 1;
        private const int SINGLE_SOURCE = 1;
        private const bool REMOVED_ON_DEATH = true;
        private const int NOT_FOUND = -1;

        [Tooltip("How long the status lasts, in ticks.")]
        [Min(0)] [SerializeField] private int _durationTicks;

        [Tooltip("How many stacks of the same status may be held at once.")]
        [Min(1)] [SerializeField] private int _maxStacks = SINGLE_STACK;

        [Tooltip("What happens when the same status is applied again.")]
        [SerializeField] private StatusStackPolicy _stackPolicy;

        [Tooltip("Whether stacks are shared by every source or counted per source.")]
        [SerializeField] private StatusStackScope _stackScope;

        [Tooltip("Whether the status is dropped when the target dies.")]
        [SerializeField] private bool _removeOnDeath = REMOVED_ON_DEATH;

        [Tooltip("How many separate sources may hold this status on one target at once.")]
        [Min(1)] [SerializeField] private int _maximumSourceInstances = SINGLE_SOURCE;

        [Tooltip("How often the periodic effects below fire, in ticks.")]
        [Min(1)] [SerializeField] private int _periodTicks = 1;

        [Tooltip("Effects fired on every period, stronger with every stack. Leave empty for a status that only carries lasting effects.")]
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _periodicEffects = new List<CombatEffectData>();

        [Tooltip("Effects that hold for as long as the status is on the target: stat changes, invulnerability, invisibility, a parry window, lifesteal.")]
        [SerializeReference, ReferencePicker] private List<LastingEffectData> _lastingEffects = new List<LastingEffectData>();

        public int DurationTicks => _durationTicks;
        public int MaxStacks => _maxStacks;
        public StatusStackPolicy StackPolicy => _stackPolicy;
        public StatusStackScope StackScope => _stackScope;
        public bool RemoveOnDeath => _removeOnDeath;
        public int MaximumSourceInstances => _maximumSourceInstances;
        public int PeriodTicks => _periodTicks;
        public IReadOnlyList<CombatEffectData> PeriodicEffects => _periodicEffects;
        public IReadOnlyList<LastingEffectData> LastingEffects => _lastingEffects;

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        /// <remarks>Остальные поля задаются цепочкой <c>With…</c>; не заданное остаётся по умолчанию.</remarks>
        public static StatusDefinition Create(
            ushort id,
            int durationTicks,
            int periodTicks,
            params CombatEffectData[] periodicEffects
        )
        {
            StatusDefinition definition = CreateInstance<StatusDefinition>();
            definition.SetId(id);
            definition._durationTicks = durationTicks;
            definition._periodTicks = periodTicks;
            definition._periodicEffects = new List<CombatEffectData>(periodicEffects);

            return definition;
        }

        /// <summary>Лежит ли в статусе длящийся эффект этого вида.</summary>
        public bool Carries<T>() where T : LastingEffectData
        {
            return TryGetLastingEffect(out T _);
        }

        /// <summary>Первый длящийся эффект этого вида; вида может не быть вовсе.</summary>
        public bool TryGetLastingEffect<T>(out T effect) where T : LastingEffectData
        {
            int index = IndexOfLastingEffect<T>();
            effect = index == NOT_FOUND ? null : (T)_lastingEffects[index];

            return effect != null;
        }

        public StatusDefinition WithLastingEffects(params LastingEffectData[] lastingEffects)
        {
            _lastingEffects = new List<LastingEffectData>(lastingEffects);

            return this;
        }

        public StatusDefinition WithMaxStacks(int maxStacks)
        {
            _maxStacks = maxStacks;

            return this;
        }

        public StatusDefinition WithStackPolicy(StatusStackPolicy stackPolicy)
        {
            _stackPolicy = stackPolicy;

            return this;
        }

        public StatusDefinition WithStackScope(StatusStackScope stackScope)
        {
            _stackScope = stackScope;

            return this;
        }

        public StatusDefinition WithRemoveOnDeath(bool removeOnDeath)
        {
            _removeOnDeath = removeOnDeath;

            return this;
        }

        public StatusDefinition WithMaximumSourceInstances(int maximumSourceInstances)
        {
            _maximumSourceInstances = maximumSourceInstances;

            return this;
        }

        private int IndexOfLastingEffect<T>() where T : LastingEffectData
        {
            for (int index = 0; index < _lastingEffects.Count; index++)
            {
                if (_lastingEffects[index] is T)
                    return index;
            }

            return NOT_FOUND;
        }
    }
}
