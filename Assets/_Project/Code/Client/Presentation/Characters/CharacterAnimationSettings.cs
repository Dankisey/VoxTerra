using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    [CreateAssetMenu(fileName = "CharacterAnimationSettings", menuName = "VoxTerra/Characters/Animation/Character Animation")]
    public sealed class CharacterAnimationSettings : ScriptableObject
    {
        internal const string LEGS_FIELD = nameof(_legs);
        internal const string ARMS_FIELD = nameof(_arms);
        internal const string BODY_FIELD = nameof(_body);
        internal const string POSE_FIELD = nameof(_pose);

        [Tooltip("Stance, steps, foot swing, ground search and toe angle.")]
        [SerializeField] private LegAnimationSettings _legs;

        [Tooltip("Hand pose while standing, while running and while airborne.")]
        [SerializeField] private ArmAnimationSettings _arms;

        [Tooltip("Torso sway and lean, head aim, breathing and landing crouch.")]
        [SerializeField] private BodyAnimationSettings _body;

        [Tooltip("Dodge pose, strike release and archer stance.")]
        [SerializeField] private CombatPoseSettings _pose;

        [Tooltip("Pose layers from the lowest to the highest priority. For each bone the higher layer wins: at full weight the lower layers are not asked at all, at part weight they show through. Each layer must be listed once. Changing the order changes how the character looks.")]
        [SerializeField] private PoseLayerKind[] _layerOrder = new HumanoidLayerOrderFactory().DefaultLayerOrder();

        public LegAnimationSettings Legs => _legs;
        public ArmAnimationSettings Arms => _arms;
        public BodyAnimationSettings Body => _body;
        public CombatPoseSettings Pose => _pose;

        public PoseLayerKind[] LayerOrder => _layerOrder;

        internal void Configure(LegAnimationSettings legs, ArmAnimationSettings arms, BodyAnimationSettings body, CombatPoseSettings pose)
        {
            _legs = legs;
            _arms = arms;
            _body = body;
            _pose = pose;
        }
    }
}
