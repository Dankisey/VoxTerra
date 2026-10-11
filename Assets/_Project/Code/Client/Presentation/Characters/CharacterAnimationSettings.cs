using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <remarks>
    /// Чисел сам ассет не держит, а ссылается на ассеты частей тела: все поля одним списком нечитаемы. Здесь только
    /// порядок слоёв позы — он общий для всех частей.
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

        [Tooltip("Dodge pose, strike release and archer stance.")]
        [SerializeField] private CombatPoseSettings _pose;

        [Tooltip("Pose layers from the lowest to the highest priority. For each bone the higher layer wins: at full weight the lower layers are not asked at all, at part weight they show through. Each layer must be listed once. Changing the order changes how the character looks.")]
        [SerializeField] private HumanoidPoseLayerKind[] _layerOrder = DefaultLayerOrder();

        public LegAnimationSettings Legs => _legs;
        public ArmAnimationSettings Arms => _arms;
        public BodyAnimationSettings Body => _body;
        public CombatPoseSettings Pose => _pose;

        /// <summary>Слои позы снизу вверх по приоритету.</summary>
        public HumanoidPoseLayerKind[] LayerOrder => _layerOrder;

        /// <summary>Набор со значениями по умолчанию — только для тестов и авторинга.</summary>
        /// <remarks>
        /// В игре пустая ссылка — недоделанный конфиг, а не «возьми умолчания»: подставь их молча,
        /// и человек будет искать, почему инспектор ни на что не влияет.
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

        /// <summary>Перечислен ли каждый слой ровно один раз.</summary>
        public static bool IsCompleteLayerOrder(HumanoidPoseLayerKind[] order)
        {
            int kindCount = Enum.GetValues(typeof(HumanoidPoseLayerKind)).Length;

            if (order == null || order.Length != kindCount)
                return false;

            HashSet<HumanoidPoseLayerKind> seen = new HashSet<HumanoidPoseLayerKind>();

            foreach (HumanoidPoseLayerKind kind in order)
            {
                bool isKnown = Enum.IsDefined(typeof(HumanoidPoseLayerKind), kind);

                if (isKnown == false || seen.Add(kind) == false)
                    return false;
            }

            return true;
        }

        public static HumanoidPoseLayerKind[] DefaultLayerOrder()
        {
            return new[]
            {
                HumanoidPoseLayerKind.Stepper,
                HumanoidPoseLayerKind.BodyMotion,
                HumanoidPoseLayerKind.Strike,
                HumanoidPoseLayerKind.OffHand,
                HumanoidPoseLayerKind.Bow,
                HumanoidPoseLayerKind.DamageLean,
                HumanoidPoseLayerKind.Climb,
                HumanoidPoseLayerKind.Swim,
                HumanoidPoseLayerKind.Glide,
                HumanoidPoseLayerKind.StaggerSeat,
                HumanoidPoseLayerKind.StaggerHead
            };
        }
    }
}
