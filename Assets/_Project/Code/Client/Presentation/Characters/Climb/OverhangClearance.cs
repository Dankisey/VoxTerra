using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    public sealed class OverhangClearance
    {
        public const float NO_WEIGHT = 0f;
        public const float FULL_WEIGHT = 1f;
        public const float SLIP_CEILING_CLEARANCE = 0.1f;
        public const float CEILING_SEARCH_MARGIN = 0.1f;
        public const float BODY_HALF_DEPTH = 0.25f;
        private readonly VoxelRaycast _voxelRaycast;
        public OverhangClearance(VoxelRaycast voxelRaycastDependency)
        {
            _voxelRaycast = voxelRaycastDependency;
        }

        internal float SlipLiftOf(in ClimbPoseFrame frame, float leanBackDegrees, Vector3 hips)
        {
            if (frame.Climb.Mode != ClimbMode.Slipping)
                return 0f;
            CharacterProportions body = frame.Body;
            float lean = leanBackDegrees * Mathf.Deg2Rad;
            float lipBottom = frame.Climb.TransitionFrom.y + frame.Height;
            float headTopAboveHips = (CharacterRigConstants.RIG_HEIGHT * body.Scale - body.HipHeight) * Mathf.Cos(lean);
            float chestAboveHips = BODY_HALF_DEPTH * body.Scale * Mathf.Sin(lean);
            float highestTop = Mathf.Max(headTopAboveHips, chestAboveHips);
            float highestHips = lipBottom - SLIP_CEILING_CLEARANCE * body.Scale - highestTop;
            return Mathf.Max(0f, highestHips - hips.y);
        }

        internal float LipOutShareOf(in ClimbPoseFrame frame)
        {
            if (frame.Climb.Mode != ClimbMode.PassingOverhang)
                return NO_WEIGHT;
            LipEnds(frame.Climb, out Vector3 underLip, out Vector3 onLipFace);
            float across = HorizontalDistance(underLip, onLipFace);
            return across > 0f ? Mathf.Clamp01(HorizontalDistance(underLip, frame.Root) / across) : FULL_WEIGHT;
        }

        internal void KeepHeadUnderCeiling(in ClimbPoseFrame frame)
        {
            CreatureRigView rig = frame.Rig;
            Transform head = rig.BoneOf(CreatureBone.Head);
            Transform hips = rig.BoneOf(CreatureBone.Hips);
            bool hasBones = head != null && hips != null && frame.World != null;
            if (hasBones == false)
                return;
            float scale = frame.Body.Scale;
            float headSize = (CharacterRigConstants.RIG_HEIGHT - rig.RestPositionOf(CreatureBone.Head).y) * scale;
            Vector3 headUp = head.rotation * Quaternion.Inverse(rig.RestRotationOf(CreatureBone.Head)) * Vector3.up;
            float headTopRise = Mathf.Max(0f, headUp.y * headSize);
            float searchHeight = headTopRise + SLIP_CEILING_CLEARANCE * scale + CEILING_SEARCH_MARGIN;
            bool hasCeiling = _voxelRaycast.TryFirstSolid(frame.World, head.position, Vector3.up, searchHeight, out float ceilingDistance);
            if (hasCeiling == false)
                return;
            float sink = headTopRise + SLIP_CEILING_CLEARANCE * scale - ceilingDistance;
            if (sink > 0f)
                hips.position -= Vector3.up * sink;
        }

        public void LipEnds(ClimbState climb, out Vector3 underLip, out Vector3 onLipFace)
        {
            bool isGoingUp = climb.TransitionTo.y >= climb.TransitionFrom.y;
            underLip = isGoingUp ? climb.TransitionFrom : climb.TransitionTo;
            onLipFace = isGoingUp ? climb.TransitionTo : climb.TransitionFrom;
        }

        private float HorizontalDistance(Vector3 from, Vector3 to)
        {
            return Vector2.Distance(new Vector2(from.x, from.z), new Vector2(to.x, to.z));
        }
    }
}
