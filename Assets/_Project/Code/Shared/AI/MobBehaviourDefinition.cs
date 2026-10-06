using System.Collections.Generic;
using _Project.Code.Shared.AI.Activities;
using UnityEngine;

namespace _Project.Code.Shared.AI
{
    /// <summary>Поведение вида существа: как оно видит, сколько помнит врага и граф состояний.</summary>
    /// <remarks>
    /// Весь граф вида — в одном ассете (решение пользователя 2026-10-05): файл «поведение волка»
    /// показывает само поведение сверху вниз. Переходы ссылаются на состояния устойчивыми ключами,
    /// поэтому переименование и перестановка состояний ссылок не ломают. Первое состояние — начальное.
    /// Лагерный моб или бродячий — решает спавн, а не этот ассет: без дома условия про дом не срабатывают.
    /// </remarks>
    [CreateAssetMenu(fileName = "MobBehaviour", menuName = "CubePG/Mobs/Mob Behaviour")]
    public sealed class MobBehaviourDefinition : ScriptableObject
    {
        public const int NO_STATE = -1;

        private const float DEFAULT_SIGHT_DISTANCE = 16f;
        private const float DEFAULT_SIGHT_ANGLE_DEGREES = 120f;
        private const float DEFAULT_CHASE_DISTANCE = 96f;
        private const int DEFAULT_FORGET_TARGET_AFTER_TICKS = 300;
        private const int DEFAULT_TRACK_LOST_TARGET_TICKS = 90;

        [Header("Senses")]
        [Tooltip("How far the creature first notices an enemy, in meters.")]
        [Min(0f)] [SerializeField] private float _sightDistance = DEFAULT_SIGHT_DISTANCE;

        [Tooltip("Full width of the view in front of the creature, in degrees. An enemy outside it is not seen, so one can sneak up from behind. 360 sees all around.")]
        [Range(0f, 360f)] [SerializeField] private float _sightAngleDegrees = DEFAULT_SIGHT_ANGLE_DEGREES;

        [Header("Memory")]
        [Tooltip("How far the creature keeps hunting a known enemy, in blocks along the ground. Height difference does not count. A visible enemy within this distance is still checked by sight rays.")]
        [Min(0f)] [SerializeField] private float _chaseDistance = DEFAULT_CHASE_DISTANCE;

        [Tooltip("How long the creature keeps hunting an enemy it lost from sight, in ticks. 30 ticks are one second. After the tracking time below it goes to the last place it knew and searches there.")]
        [Min(0)] [SerializeField] private int _forgetTargetAfterTicks = DEFAULT_FORGET_TARGET_AFTER_TICKS;

        [Tooltip("For how long after losing sight the creature still knows where the enemy really is, in ticks, and follows them. Without it, stepping behind a corner shakes it off at once.")]
        [Min(0)] [SerializeField] private int _trackLostTargetTicks = DEFAULT_TRACK_LOST_TARGET_TICKS;

        [Header("States")]
        [Tooltip("Every state of the behaviour. The first one is where a new creature starts.")]
        [SerializeField] private List<MobStateData> _states = new List<MobStateData>();

        private Dictionary<string, int> _indexByKey;

        public float SightDistance => _sightDistance;
        public float SightAngleDegrees => _sightAngleDegrees;
        public float ChaseDistance => _chaseDistance;
        public int ForgetTargetAfterTicks => _forgetTargetAfterTicks;
        public int TrackLostTargetTicks => _trackLostTargetTicks;
        public IReadOnlyList<MobStateData> States => _states;
        public int StateCount => _states.Count;

        /// <summary>Самая дальняя настроенная атака графа; ноль, если граф не содержит атак.</summary>
        public float AttackReach
        {
            get
            {
                float reach = 0f;

                foreach (MobStateData state in _states)
                {
                    if (state?.Activity is AttackActivityData attack)
                        reach = Mathf.Max(reach, attack.Reach);
                }

                return reach;
            }
        }

        public MobStateData StateAt(int index)
        {
            return _states[index];
        }

        public bool HasState(int index)
        {
            return index >= 0 && index < _states.Count;
        }

        /// <summary>Номер состояния с этим ключом в нынешнем списке или <see cref="NO_STATE"/>.</summary>
        public int IndexOfKey(string key)
        {
            if (string.IsNullOrEmpty(key))
                return NO_STATE;

            _indexByKey ??= BuildIndex();

            return _indexByKey.TryGetValue(key, out int index) ? index : NO_STATE;
        }

        /// <summary>Поведение, собранное кодом. Для авторинга и тестов.</summary>
        public static MobBehaviourDefinition Create(params MobStateData[] states)
        {
            MobBehaviourDefinition behaviour = CreateInstance<MobBehaviourDefinition>();
            behaviour._states = new List<MobStateData>(states);

            return behaviour;
        }

        public MobBehaviourDefinition WithSight(float distance, float angleDegrees)
        {
            _sightDistance = distance;
            _sightAngleDegrees = angleDegrees;

            return this;
        }

        public MobBehaviourDefinition WithChaseDistance(float distance)
        {
            _chaseDistance = distance;

            return this;
        }

        public MobBehaviourDefinition WithForgetTargetAfterTicks(int ticks)
        {
            _forgetTargetAfterTicks = ticks;

            return this;
        }

        public MobBehaviourDefinition WithTrackLostTargetTicks(int ticks)
        {
            _trackLostTargetTicks = ticks;

            return this;
        }

        /// <summary>Заменяет весь список состояний. Только для авторинга.</summary>
        public void ApplyStatesForAuthoring(List<MobStateData> states)
        {
            _states = states;
            _indexByKey = null;
        }

        /// <remarks>
        /// Правка в инспекторе меняет список: старый индекс ключей больше не верен. Новое состояние
        /// инспектор создаёт копией последнего, с тем же ключом, — копия получает свой.
        /// </remarks>
        private void OnValidate()
        {
#if UNITY_EDITOR
            AssignMissingKeys();
#endif
            _indexByKey = null;
        }

#if UNITY_EDITOR
        private void AssignMissingKeys()
        {
            HashSet<string> keys = new HashSet<string>();

            foreach (MobStateData state in _states)
            {
                if (state == null)
                    continue;

                bool needsKey = string.IsNullOrEmpty(state.Key) || keys.Contains(state.Key);

                if (needsKey)
                    state.AssignKeyForAuthoring(System.Guid.NewGuid().ToString("N"));

                keys.Add(state.Key);
            }
        }
#endif

        private Dictionary<string, int> BuildIndex()
        {
            Dictionary<string, int> index = new Dictionary<string, int>();

            for (int i = 0; i < _states.Count; i++)
            {
                string key = _states[i]?.Key;

                if (string.IsNullOrEmpty(key) == false)
                    index.TryAdd(key, i);
            }

            return index;
        }
    }
}
