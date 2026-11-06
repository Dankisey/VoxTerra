using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class StepperLayer : IPoseLayer
    {
        private readonly FootPlacement _feet;
        private readonly CharacterAnimationSettings _settings;

        public StepperLayer(FootPlacement feet, CharacterAnimationSettings settings)
        {
            _feet = feet;
            _settings = settings;
        }

        public PoseLayerKind Kind => PoseLayerKind.Stepper;

        public void Advance(in HumanoidPoseInput input, float3 root, quaternion rotation, bool isInStance, in CharacterProportions body, IWorld world, StepUpSmoothing stepUp)
        {
            float deltaTime = input.Clock.DeltaTime;
            bool hasOwnHeading = input.HasOwnHeading || isInStance;
            _feet.UpdateRunShare(input.IsRunning, deltaTime, _settings);
            _feet.UpdateOwnHeading(hasOwnHeading);

            if (stepUp.IsSteppingUp)
            {
                _feet.UpdateSteppingUp(root, rotation, body, stepUp.Direction, deltaTime, world, _settings);

                return;
            }

            _feet.Update(root, rotation, body, input.IsGrounded, deltaTime, world, _settings);
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            return _feet.TryGetTarget(bone, frame, out target);
        }
    }
}
