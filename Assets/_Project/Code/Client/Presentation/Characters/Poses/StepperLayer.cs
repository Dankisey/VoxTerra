using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Стопы там, где их держит шагатель; в рывке задняя отстаёт.</summary>
    /// <remarks>Курс стопы — от шагателя, а не от корпуса: опорная стопа держит курс, с которым встала, иначе выглядит приклеенной.</remarks>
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

        /// <param name="rotation">Поворот тела с доворотом в стойку лучника: стопы считаются в нём.</param>
        public void Advance(in HumanoidPoseInput input, float3 root, quaternion rotation, in CharacterProportions body, IWorld world)
        {
            float deltaTime = input.Clock.DeltaTime;

            if (input.IsSteppingUp)
            {
                _feet.UpdateSteppingUp(root, rotation, body, input.StepUpDirection, deltaTime, world, _settings);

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
