using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Настройки процедурной анимации персонажа, разложенные по четырём частям тела.
    /// </summary>
    /// <remarks>
    /// Сам ассет чисел не держит — он только называет четыре других. Так сделано потому,
    /// что в одном списке из восьмидесяти полей нельзя было найти нужное: ноги, руки, корпус
    /// и боевые позы правятся в разное время и разными людьми, а лежали вперемешку.
    ///
    /// Точка внедрения при этом осталась одна: инсталлер биндит этот ассет, а код спрашивает
    /// у него нужную часть — <c>settings.Legs.MaxStepsPerSecond</c>. Разложить четыре ссылки
    /// по контейнеру отдельно можно, но тогда каждый новый потребитель обязан помнить, какие
    /// именно части ему нужны, и список аргументов растёт на ровном месте.
    ///
    /// Числа ощущений подобраны и приняты пользователем; причины правок и закрывающие
    /// регрессии — в <c>.claude/docs/locomotion-debug-log.md</c>.
    /// </remarks>
    [CreateAssetMenu(fileName = "CharacterAnimationSettings", menuName = "CubePG/Characters/Animation/Character Animation")]
    public sealed class CharacterAnimationSettings : ScriptableObject
    {
        [Tooltip("Stance, steps, foot swing, ground search and toe angle.")]
        [SerializeField] private LegAnimationSettings _legs;

        [Tooltip("Hand pose while standing, while running and while airborne.")]
        [SerializeField] private ArmAnimationSettings _arms;

        [Tooltip("Torso sway and lean, head aim, breathing and landing crouch.")]
        [SerializeField] private BodyAnimationSettings _body;

        [Tooltip("Dodge pose, strike release, archer stance and animation clip timing.")]
        [SerializeField] private CombatPoseSettings _pose;

        /// <summary>Собирает набор со значениями по умолчанию. Только для тестов и авторинга.</summary>
        /// <remarks>
        /// В игре части приезжают ссылками из ассета, и пустая ссылка означает недоделанный
        /// конфиг, а не «возьми умолчания». Подставлять их молча нельзя: тогда персонаж
        /// поедет на числах из кода, а человек будет искать, почему инспектор ни на что
        /// не влияет.
        /// </remarks>
        public static CharacterAnimationSettings CreateDefault()
        {
            CharacterAnimationSettings settings = CreateInstance<CharacterAnimationSettings>();
            settings._legs = CreateInstance<LegAnimationSettings>();
            settings._arms = CreateInstance<ArmAnimationSettings>();
            settings._body = CreateInstance<BodyAnimationSettings>();
            settings._pose = CreateInstance<CombatPoseSettings>();

            return settings;
        }

        /// <summary>Ноги и стопы.</summary>
        public LegAnimationSettings Legs => _legs;

        /// <summary>Руки и кисти.</summary>
        public ArmAnimationSettings Arms => _arms;

        /// <summary>Корпус, голова, дыхание и присед.</summary>
        public BodyAnimationSettings Body => _body;

        /// <summary>Боевые позы и клипы.</summary>
        public CombatPoseSettings Pose => _pose;
    }
}
