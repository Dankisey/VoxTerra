using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <remarks>
    /// В клиенте, потому что это только картинка: серверные числа мобов живут в своём ассете
    /// в <c>Shared</c>. Настройки анимации свои: шагатель читает только ноги, а ноги у зверя другие.
    /// </remarks>
    [CreateAssetMenu(fileName = "CreatureSpecies", menuName = "CubePG/Creatures/Creature Species")]
    public sealed class CreatureSpecies : ScriptableObject
    {
        [Tooltip("Name for the inspector and for debug output. Does not affect the game.")]
        [SerializeField] private string _speciesName;

        [Tooltip("Rig description: which bone of the model fills which slot and which limbs there are.")]
        [SerializeField] private CreatureRigDefinition _rig;

        [Tooltip("Rig model without meshes. Body parts are hung on its bones at runtime.")]
        [SerializeField] private GameObject _model;

        [Tooltip("Animation settings. The stepper reads only the legs part.")]
        [SerializeField] private CharacterAnimationSettings _animation;

        [Tooltip("Gaits from the slowest to the fastest. Legs go in the order of the rig limbs.")]
        [SerializeField] private GaitSet _gaits = new GaitSet();

        [Tooltip("Pose layers from lowest to highest priority. Each creature layer must appear once. Changing their order changes the pose.")]
        [SerializeField] private PoseLayerKind[] _layerOrder = DefaultLayerOrder();

        [Tooltip("How the wings flap and how the body holds in flight. Empty for a creature without wings.")]
        [SerializeField] private WingAnimationSettings _wings;

        [Tooltip("Body parts hung on the bones.")]
        [SerializeField] private List<CreaturePart> _parts = new List<CreaturePart>();

        [Header("Body size")]
        [Tooltip("How far the body reaches in front of the root, in meters. The tip of the head.")]
        [SerializeField] private float _bodyFront = 1.1f;

        [Tooltip("How far the body reaches behind the root, in meters. Negative, the end of the torso.")]
        [SerializeField] private float _bodyBack = -0.7f;

        [Tooltip("Half the width of the body, in meters.")]
        [Min(0f)]
        [SerializeField] private float _bodyHalfWidth = 0.25f;

        [Header("Mouth")]
        [Tooltip("How far the lower jaw opens with every breath at rest, in degrees. Only a creature with a jaw bone breathes. Keep it small: the mouth reads shut.")]
        [Range(0f, 10f)]
        [SerializeField] private float _jawBreathDegrees = 2f;

        [Tooltip("Length of one breath, in seconds.")]
        [Min(0.1f)]
        [SerializeField] private float _breathSeconds = 2.4f;

        [Header("Tail")]
        [Tooltip("How the tail moves. Only a creature with a tail bone reads it.")]
        [SerializeField] private TailAnimationSettings _tail = new TailAnimationSettings();

        [Header("Idle motion")]
        [Tooltip("Breathing, slow weight shifts and head and tail motion while standing. Disabled until enabled for this species.")]
        [SerializeField] private CreatureIdleAnimationSettings _idle = new CreatureIdleAnimationSettings();

        [Header("Swimming")]
        [Tooltip("Nose up, front paws paddling in circles and hind paws pushing back while the creature swims.")]
        [SerializeField] private CreatureSwimSettings _swim = new CreatureSwimSettings();

        [Header("Flying stagger")]
        [Tooltip("Folded wings, falling tilt and a low grounded pose. Only winged creatures read it.")]
        [SerializeField] private FlyingCreatureStaggerSettings _flyingStagger = new FlyingCreatureStaggerSettings();

        public string SpeciesName => _speciesName;
        public CreatureRigDefinition Rig => _rig;
        public GameObject Model => _model;
        public CharacterAnimationSettings Animation => _animation;
        public GaitSet Gaits => _gaits;
        public PoseLayerKind[] LayerOrder => _layerOrder;
        public WingAnimationSettings Wings => _wings;
        public FlyingCreatureStaggerSettings FlyingStagger => _flyingStagger;
        public IReadOnlyList<CreaturePart> Parts => _parts;

        /// <summary>Край тела спереди: под ним передний пояс ищет опору, чтобы голова не въезжала в уступ.</summary>
        public float BodyFront => _bodyFront;

        /// <summary>Край тела сзади. Отрицательное число.</summary>
        public float BodyBack => _bodyBack;

        public float BodyHalfWidth => _bodyHalfWidth;

        public float JawBreathDegrees => _jawBreathDegrees;

        public float BreathSeconds => _breathSeconds;

        /// <summary>Как ходит хвост. Читает только существо с костью хвоста.</summary>
        public TailAnimationSettings Tail => _tail;

        /// <summary>Спокойное движение стоящего существа. Другие виды включают его явно.</summary>
        public CreatureIdleAnimationSettings Idle => _idle;

        /// <summary>Как существо плывёт. Читает тот, кого симуляция отмечает плывущим.</summary>
        public CreatureSwimSettings Swim => _swim;

        public static PoseLayerKind[] DefaultLayerOrder()
        {
            return new[]
            {
                PoseLayerKind.BodyMotion,
                PoseLayerKind.Tail,
                PoseLayerKind.Strike,
                PoseLayerKind.Idle,
                PoseLayerKind.StaggerHead,
                PoseLayerKind.Stepper,
                PoseLayerKind.Swim
            };
        }

        public static PoseLayerKind[] DefaultWingLayerOrder()
        {
            return new[]
            {
                PoseLayerKind.BodyMotion, PoseLayerKind.Flight, PoseLayerKind.Wings,
                PoseLayerKind.FlyingStagger, PoseLayerKind.Tail, PoseLayerKind.Strike,
                PoseLayerKind.Idle, PoseLayerKind.StaggerHead, PoseLayerKind.GroundClearance,
                PoseLayerKind.Stepper, PoseLayerKind.Swim, PoseLayerKind.GroundSupport,
                PoseLayerKind.TransitionClearance
            };
        }

        /// <summary>Только для авторинга: задаёт то, что выводится из модели.</summary>
        public void ApplyBodyForAuthoring(
            string speciesName,
            CreatureRigDefinition rig,
            GameObject model,
            IEnumerable<CreaturePart> parts,
            float bodyFront,
            float bodyBack,
            float bodyHalfWidth
        )
        {
            _speciesName = speciesName;
            _rig = rig;
            _model = model;
            _parts = new List<CreaturePart>(parts);
            _bodyFront = bodyFront;
            _bodyBack = bodyBack;
            _bodyHalfWidth = bodyHalfWidth;
        }

        /// <summary>Только для авторинга нового вида.</summary>
        public void ApplyMotionForAuthoring(CharacterAnimationSettings animation, GaitSet gaits)
        {
            _animation = animation;
            _gaits = gaits;
        }
    }
}
