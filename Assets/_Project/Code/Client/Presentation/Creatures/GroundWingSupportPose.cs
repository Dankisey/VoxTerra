using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    public sealed class GroundWingSupportPose
    {
        private const int SHOULDER = 0;
        private const int ELBOW = 1;
        private const int WRIST = 2;
        private const int WING_BONES = 3;
        private const float MIN_LENGTH = 0.0001f;

        public void PlaceOver(CreatureBody body, bool isGrounded)
        {
            float weight = body.FlyingStagger.GroundWeight;
            bool canApply = body.HasWings && weight > 0f;

            if (canApply == false)
                return;

            foreach (CreatureLimb limb in body.Rig.Definition.Limbs)
            {
                bool isWing = limb.Kind == CreatureLimbKind.Wing && limb.Bones.Length == WING_BONES;

                if (isWing)
                    SupportWing(body, limb, weight);
            }

            if (isGrounded)
            {
                foreach (CreatureBone footBone in body.FootBones)
                    SettleFoot(body, footBone, weight);
            }
        }

        public bool IsSupportPart(CreatureBody body, Transform part)
        {
            foreach (CreatureLimb limb in body.Rig.Definition.Limbs)
            {
                bool isWing = limb.Kind == CreatureLimbKind.Wing;
                Transform wingRoot = isWing ? body.Rig.BoneOf(limb.Root) : null;

                if (wingRoot != null && part.IsChildOf(wingRoot))
                    return true;
            }

            foreach (CreatureBone footBone in body.FootBones)
            {
                Transform foot = body.Rig.BoneOf(footBone);

                if (foot != null && part.IsChildOf(foot))
                    return true;
            }

            return false;
        }

        private void SupportWing(CreatureBody body, CreatureLimb wing, float weight)
        {
            CreatureBone shoulderBone = wing.Bones[SHOULDER];
            CreatureBone elbowBone = wing.Bones[ELBOW];
            CreatureBone wristBone = wing.Bones[WRIST];
            Transform shoulder = body.Rig.BoneOf(shoulderBone);
            Transform elbow = body.Rig.BoneOf(elbowBone);
            Transform wrist = body.Rig.BoneOf(wristBone);
            bool hasBones = shoulder != null && elbow != null && wrist != null;

            if (hasBones == false)
                return;

            Transform root = body.Rig.transform;
            Quaternion shoulderBefore = shoulder.rotation;
            Quaternion elbowBefore = elbow.rotation;
            Quaternion wristBefore = wrist.rotation;
            Quaternion flatHand = root.rotation * body.Rig.RestRotationOf(wristBone);
            float outward = wing.Side == CreatureBodySide.Left ? -1f : 1f;
            float span = body.Species.FlyingStagger.GroundWristHalfSpan;
            Vector3 shoulderRest = body.Rig.RestPositionOf(shoulderBone);
            Vector3 upperRest = body.Rig.RestPositionOf(elbowBone) - shoulderRest;
            Vector3 lowerRest = body.Rig.RestPositionOf(wristBone) - body.Rig.RestPositionOf(elbowBone);
            Vector3 target = root.TransformPoint(new Vector3(outward * span, 0f, shoulderRest.z));

            wrist.rotation = flatHand;
            float handBottom = LowestPartOf(body, wrist);
            target.y = body.Root.transform.position.y - (handBottom - wrist.position.y);
            wrist.rotation = wristBefore;
            Vector3 desiredElbow = ElbowAbove(shoulder.position, target, root.TransformVector(upperRest).magnitude, root.TransformVector(lowerRest).magnitude, root.up);
            Quaternion shoulderTurn = Quaternion.FromToRotation(root.TransformDirection(upperRest), desiredElbow - shoulder.position);
            Quaternion elbowTurn = Quaternion.FromToRotation(root.TransformDirection(lowerRest), target - desiredElbow);
            Quaternion desiredShoulder = shoulderTurn * root.rotation * body.Rig.RestRotationOf(shoulderBone);
            Quaternion desiredForearm = elbowTurn * root.rotation * body.Rig.RestRotationOf(elbowBone);

            shoulder.rotation = Quaternion.Slerp(shoulderBefore, desiredShoulder, weight);
            elbow.rotation = Quaternion.Slerp(elbowBefore, desiredForearm, weight);
            wrist.rotation = Quaternion.Slerp(wristBefore, flatHand, weight);
        }

        private Vector3 ElbowAbove(Vector3 shoulder, Vector3 wrist, float upperLength, float lowerLength, Vector3 up)
        {
            Vector3 towardWrist = wrist - shoulder;
            float measuredDistance = towardWrist.magnitude;
            float minimumReach = Mathf.Abs(upperLength - lowerLength) + MIN_LENGTH;
            float maximumReach = upperLength + lowerLength - MIN_LENGTH;
            float distance = Mathf.Clamp(measuredDistance, minimumReach, maximumReach);
            Vector3 direction = towardWrist / Mathf.Max(measuredDistance, MIN_LENGTH);
            Vector3 bend = Vector3.ProjectOnPlane(up, direction).normalized;
            float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (distance + distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));

            return shoulder + direction * along + bend * height;
        }

        private void SettleFoot(CreatureBody body, CreatureBone bone, float weight)
        {
            Transform foot = body.Rig.BoneOf(bone);

            if (foot == null)
                return;

            float lowest = LowestPartOf(body, foot);
            float lift = body.Root.transform.position.y - lowest;

            foot.position += Vector3.up * (lift * weight);
        }

        private float LowestPartOf(CreatureBody body, Transform bone)
        {
            float lowest = float.MaxValue;

            IReadOnlyList<MeshRenderer> renderers = body.Renderers;

            for (int i = 0; i < renderers.Count; i++)
            {
                MeshRenderer renderer = renderers[i];
                bool isOwnPart = renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy
                    && renderer.transform.IsChildOf(bone);

                if (isOwnPart)
                    lowest = Mathf.Min(lowest, renderer.bounds.min.y);
            }

            return lowest == float.MaxValue ? bone.position.y : lowest;
        }
    }
}
