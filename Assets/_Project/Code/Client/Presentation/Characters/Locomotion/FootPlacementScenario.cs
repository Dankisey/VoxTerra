using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal abstract class FootPlacementScenario : IPoseLayer
    {
        private readonly FootPlacementMemory _memory;
        private readonly BonePlacement _bonePlacement;
        private readonly DodgePose _dodgePose;

        protected FootPlacementScenario(FootPlacementMemory memory, BonePlacement bonePlacementDependency, DodgePose dodgePoseDependency)
        {
            _bonePlacement = bonePlacementDependency;
            _dodgePose = dodgePoseDependency;
            _memory = memory;
        }

        public PoseLayerKind Kind => PoseLayerKind.Stepper;

        public abstract FootPlacementMode Mode { get; }

        public abstract void Advance(in FootPlacementFrame frame);

        public virtual bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            int leg = _memory.LegOf(bone);

            if (leg < 0)
                return false;

            FootState foot = _memory.StateOf(leg);
            float3 position = foot.Rendered;

            if (frame.HasHumanoidPose)
            {
                float dodgeTrail = frame.Settings.Pose.DodgeFootTrail * frame.Body.Scale;
                position = _dodgePose.TrailingFoot(foot.Rendered, frame.Input.Action.DodgeYaw, frame.DodgePoseShare, dodgeTrail);
            }

            bool pivotsOnTheToe = frame.HasHumanoidPose && foot.Mode == FootMode.Planted;

            if (pivotsOnTheToe)
                position.y += SoleLiftOf(foot.Pitch, frame.Body.Scale, frame.Settings.Legs);

            Quaternion rotation = _bonePlacement.TargetRotationOf(frame.Rig, bone, foot.RenderedYaw, foot.Pitch);
            target = new BoneTarget((Vector3)position, true, rotation, true, BoneTarget.FULL_WEIGHT, false);

            return true;
        }

        // A heel raised toe-down pivots on the tip of the sole, so the ankle rises and the toe stays on the ground.
        private float SoleLiftOf(float pitch, float scale, LegAnimationSettings legs)
        {
            if (pitch <= 0f)
                return 0f;

            float toeDrop = legs.ToeLength * math.sin(pitch) - legs.SoleDepth * (1f - math.cos(pitch));

            return math.max(toeDrop, 0f) * scale;
        }
    }
}
