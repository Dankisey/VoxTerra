using System.Collections.Generic;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Одна игровая способность: как выбирает цель и что с ней делает.</summary>
    /// <remarks>
    /// Новая способность собирается конфигом: targeting из готового набора и список атомарных
    /// эффектов. Новый runtime-класс появляется только под принципиально новый способ выбрать
    /// цель или под новый эффект — не под новую комбинацию старых.
    ///
    /// <b>Ограничителей ровно два: заряды и откат.</b> Ресурса способностей в игре нет,
    /// и заводить его не надо: если задаче нужен счётчик, он почти всегда выражается зарядами.
    /// </remarks>
    [CreateAssetMenu(fileName = "Ability", menuName = "CubePG/Combat/Ability")]
    public sealed class AbilityDefinition : CombatDefinition
    {
        private const int DEFAULT_WINDUP_TICKS = 3;
        private const int DEFAULT_ACTIVE_TICKS = 1;
        private const int DEFAULT_RECOVERY_TICKS = 6;
        private const int NO_COOLDOWN_TICKS = 0;
        private const int SINGLE_CHARGE = 1;

        [Tooltip("Ticks before one spent charge comes back. Zero means the ability is always ready.")]
        [Min(0)] [SerializeField] private int _cooldownTicks;

        [Tooltip("How many uses are stored up. One is an ordinary ability with no reserve; the cooldown returns one charge at a time.")]
        [Min(1)] [SerializeField] private int _maxCharges = SINGLE_CHARGE;

        [Tooltip("Ticks of wind up before the ability takes effect.")]
        [Min(0)] [SerializeField] private int _windupTicks = DEFAULT_WINDUP_TICKS;

        [Tooltip("Ticks during which the ability picks targets and fires its effects.")]
        [Min(0)] [SerializeField] private int _activeTicks = DEFAULT_ACTIVE_TICKS;

        [Tooltip("Ticks of recovery before the character can act again.")]
        [Min(0)] [SerializeField] private int _recoveryTicks = DEFAULT_RECOVERY_TICKS;

        [Tooltip("How the ability picks what it affects.")]
        [SerializeReference, ReferencePicker] private CombatTargetingData _targeting;

        [Tooltip("What the ability does to everything it picked, in order.")]
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _effects = new List<CombatEffectData>();

        [Tooltip("Push the ability gives to the caster. Leave the speed at zero for an ability that does not move anyone.")]
        [SerializeField] private AbilitySelfImpulse _selfImpulse = new AbilitySelfImpulse();

        public int CooldownTicks => _cooldownTicks;

        /// <summary>Сколько применений копится про запас. Единица — обычная способность без запаса.</summary>
        /// <remarks>
        /// Откат восстанавливает <b>один</b> заряд, а не весь запас: иначе способность
        /// с тремя зарядами отличалась бы от способности с одним только силой залпа.
        /// </remarks>
        public int MaxCharges => _maxCharges < SINGLE_CHARGE ? SINGLE_CHARGE : _maxCharges;

        public int WindupTicks => _windupTicks;
        public int ActiveTicks => _activeTicks;
        public int RecoveryTicks => _recoveryTicks;
        public CombatTargetingData Targeting => _targeting;
        public IReadOnlyList<CombatEffectData> Effects => _effects;

        /// <summary>Толчок, который способность даёт самому исполнителю.</summary>
        /// <remarks>
        /// Живёт полем, а не эффектом, потому что его обязан предсказывать владелец:
        /// эффект приехал бы с reconcile спустя ping и выглядел телепортом. Разбор —
        /// в <see cref="AbilitySelfImpulse"/>.
        /// </remarks>
        public AbilitySelfImpulse SelfImpulse => _selfImpulse ?? (_selfImpulse = new AbilitySelfImpulse());

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        public static AbilityDefinition Create(
            ushort id,
            CombatTargetingData targeting,
            params CombatEffectData[] effects
        )
        {
            return Create(id, NO_COOLDOWN_TICKS, SINGLE_CHARGE, targeting, effects);
        }

        /// <summary>Собирает определение в памяти с откатом и запасом зарядов.</summary>
        public static AbilityDefinition Create(
            ushort id,
            int cooldownTicks,
            int maxCharges,
            CombatTargetingData targeting,
            params CombatEffectData[] effects
        )
        {
            return Create(
                id,
                cooldownTicks,
                maxCharges,
                DEFAULT_WINDUP_TICKS,
                DEFAULT_ACTIVE_TICKS,
                DEFAULT_RECOVERY_TICKS,
                targeting,
                effects
            );
        }

        /// <summary>Собирает определение в памяти со всеми фазами.</summary>
        public static AbilityDefinition Create(
            ushort id,
            int cooldownTicks,
            int maxCharges,
            int windupTicks,
            int activeTicks,
            int recoveryTicks,
            CombatTargetingData targeting,
            params CombatEffectData[] effects
        )
        {
            AbilityDefinition definition = CreateInstance<AbilityDefinition>();
            definition.SetId(id);
            definition._cooldownTicks = cooldownTicks;
            definition._maxCharges = maxCharges < SINGLE_CHARGE ? SINGLE_CHARGE : maxCharges;
            definition._windupTicks = windupTicks;
            definition._activeTicks = activeTicks;
            definition._recoveryTicks = recoveryTicks;
            definition._targeting = targeting;
            definition._effects = new List<CombatEffectData>(effects);

            return definition;
        }

        /// <summary>Собирает определение, которое вдобавок двигает самого исполнителя.</summary>
        public static AbilityDefinition Create(
            ushort id,
            int cooldownTicks,
            int maxCharges,
            int windupTicks,
            int activeTicks,
            int recoveryTicks,
            AbilitySelfImpulse selfImpulse,
            CombatTargetingData targeting,
            params CombatEffectData[] effects
        )
        {
            AbilityDefinition definition = Create(
                id,
                cooldownTicks,
                maxCharges,
                windupTicks,
                activeTicks,
                recoveryTicks,
                targeting,
                effects
            );

            definition._selfImpulse = selfImpulse;

            return definition;
        }
    }
}
