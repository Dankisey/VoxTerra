using System;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    internal sealed class PosePointSpaceResolver
    {
        private const float MIN_AXIS_LENGTH_SQUARED = 1e-8f;

        private bool _hasReportedMissingAnchor;
        private bool _hasReportedCollapsedAxis;
        private readonly FootReach _footReach;
        private readonly WallLimbReach _wallLimbReach;

        public PosePointSpaceResolver(FootReach footReachDependency, WallLimbReach wallLimbReachDependency)
        {
            _footReach = footReachDependency;
            _wallLimbReach = wallLimbReachDependency;
        }

        public bool TryResolve(in PosePointSpaceContext context, in PosePartGeometry geometry, CreatureBone bone, bool usesPlacedBase, PoseTrackKey key, Vector3 fromKeyPoint, out PoseAnchorSpace space)
        {
            bool needsGrips = geometry.Anchor == PoseAnchor.GliderBar || geometry.ToAnchor == PoseAnchor.GliderBar;

            if (needsGrips && context.Draft.HasGliderGrips == false)
            {
                if (_hasReportedMissingAnchor == false)
                {
                    Debug.LogError("The pose asks for a glider bar, but its owner provides no grip anchors.");
                    _hasReportedMissingAnchor = true;
                }

                space = default;

                return false;
            }

            PoseFrame frame = context.Draft.Frame;
            CreatureRigView rig = frame.Rig;
            Transform transform = rig.BoneOf(bone);

            if (transform == null)
            {
                space = default(PoseAnchorSpace);

                return false;
            }

            bool isFoot = bone == CreatureBone.LeftFoot || bone == CreatureBone.RightFoot;
            Quaternion rotation = bone == CreatureBone.Hips && geometry.PointFrame == PosePointFrame.Body
                ? context.DesiredBodyRotation : RotationOf(context, geometry.PointFrame);
            bool hasFrom = TryGetAnchor(context, geometry.Anchor, bone, out PoseAnchorPoint from);
            bool hasTo = TryGetAnchor(context, geometry.ToAnchor, bone, out PoseAnchorPoint to);
            bool missingContact = from.HasContact == false && geometry.FromFallback == PosePointFallback.Reject;
            bool needsSurface = geometry.ReachMode == PoseReachMode.SurfaceTarget;
            bool missingSurface = needsSurface && (from.ToSurface.sqrMagnitude < MIN_AXIS_LENGTH_SQUARED || to.ToSurface.sqrMagnitude < MIN_AXIS_LENGTH_SQUARED);
            bool missingAnchor = hasFrom == false || hasTo == false || missingContact || to.HasContact == false || missingSurface;

            if (missingAnchor)
            {
                if (_hasReportedMissingAnchor == false)
                {
                    Debug.LogError("The pose has an undefined endpoint anchor, contact or surface normal.");
                    _hasReportedMissingAnchor = true;
                }

                space = default;

                return false;
            }

            if (bone == CreatureBone.Hips)
            {
                from = new PoseAnchorPoint(from.Position + context.BodyCorrection.WorldOffset, from.ToSurface, from.HasContact);
                to = new PoseAnchorPoint(to.Position + context.BodyCorrection.WorldOffset, to.ToSurface, to.HasContact);
            }

            Matrix4x4 matrix = Matrix4x4.TRS(from.Position, rotation, Vector3.one * frame.Body.Scale);

            if (geometry.PointScale == PosePointScale.Leg)
            {
                Vector3 axisY = rotation * geometry.AxisY + Vector3.down * geometry.GravityY;

                if (axisY.sqrMagnitude < MIN_AXIS_LENGTH_SQUARED)
                {
                    if (_hasReportedCollapsedAxis == false)
                    {
                        Debug.LogError("The pose has a leg point frame with no vertical axis.");
                        _hasReportedCollapsedAxis = true;
                    }

                    space = default;

                    return false;
                }

                Vector3 y = axisY.normalized * frame.Body.LegDrop;
                Vector3 x = rotation * Vector3.right * frame.Body.StanceHalfWidth;
                Vector3 z = rotation * Vector3.forward * frame.Body.Scale;
                matrix.SetColumn(0, new Vector4(x.x, x.y, x.z, 0f));
                matrix.SetColumn(1, new Vector4(y.x, y.y, y.z, 0f));
                matrix.SetColumn(2, new Vector4(z.x, z.y, z.z, 0f));
            }

            Vector3 joint = JointOf(context, bone);
            float handReach = context.Draft.HandReach > 0f ? context.Draft.HandReach : frame.Body.ArmReach;
            bool isOnWall = geometry.Anchor == PoseAnchor.ExternalFrom || geometry.Anchor == PoseAnchor.ExternalTo;
            bool keepsWithinStandingLeg = isFoot && isOnWall == false;
            float legReach = keepsWithinStandingLeg ? frame.Body.LegDrop : frame.Body.LegReach;
            float naturalReach = isFoot ? legReach : handReach;
            float reach = geometry.ReachDistance > 0f ? geometry.ReachDistance * frame.Body.Scale : naturalReach;
            Vector3 pivot = geometry.Pivot == PosePointPivot.Ankle ? new Vector3(0f, frame.Body.AnkleHeight, -geometry.AnkleBack * frame.Body.Scale) : Vector3.zero;
            int index = context.BoneIndex;
            float weight = isFoot ? context.Draft.LegsWeight : context.Draft.BodyWeight;
            Quaternion boneRotation = RotationOf(context, geometry.RotationFrame);
            Vector3 sourcePoint = usesPlacedBase ? context.PlacedSourcePoints[index] : context.SourcePoints[index];
            Quaternion sourceRotation = usesPlacedBase ? context.PlacedSourceRotations[index] : context.SourceRotations[index];
            space = new PoseAnchorSpace(
                pointMatrix: matrix,
                rotation: boneRotation,
                restRotation: rig.RestRotationOf(bone), sourcePoint: sourcePoint,
                sourceRotation: sourceRotation,
                joint: joint,
                pivot: pivot, reach: reach, weight: weight,
                legsWeight: context.Draft.LegsWeight,
                scale: frame.Body.Scale,
                leanInput: context.Draft.BodyLeanDegrees,
                reachMode: geometry.ReachMode,
                fromAnchor: from,
                toAnchor: to,
                fromFallback: geometry.FromFallback, key: key, fromKeyPoint: fromKeyPoint,
                footReachDependency: _footReach,
                wallLimbReachDependency: _wallLimbReach,
                keepsResultWithinReach: keepsWithinStandingLeg
            );

            return true;
        }

        private Quaternion RotationOf(in PosePointSpaceContext context, PosePointFrame pointFrame)
        {
            if (pointFrame == PosePointFrame.Body)
                return context.BodyRotation;

            if (pointFrame == PosePointFrame.PlacedHips)
            {
                CreatureRigView rig = context.Draft.Frame.Rig;
                Transform hips = rig.BoneOf(CreatureBone.Hips);

                return hips.rotation * Quaternion.Inverse(rig.RestRotationOf(CreatureBone.Hips));
            }

            return context.Draft.PoseRotation;
        }

        private bool TryGetAnchor(in PosePointSpaceContext context, PoseAnchor anchor, CreatureBone bone, out PoseAnchorPoint point)
        {
            CreatureRigView rig = context.Draft.Frame.Rig;
            Vector3 position;

            switch (anchor)
            {
                case PoseAnchor.Shoulder:
                    CreatureBone shoulder = bone == CreatureBone.LeftHand ? CreatureBone.LeftUpperArm : CreatureBone.RightUpperArm;
                    Transform joint = rig.BoneOf(shoulder);

                    if (joint == null)
                    {
                        point = default;

                        return false;
                    }

                    position = joint.position;

                    break;

                case PoseAnchor.Hips:
                    position = rig.BoneOf(CreatureBone.Hips).position;

                    break;

                case PoseAnchor.BodyPivot:
                    Vector3 pivot = rig.transform.TransformPoint(context.Draft.BodyPivot);
                    Vector3 restOffset = rig.RestPositionOf(CreatureBone.Hips) - context.Draft.BodyPivot;
                    position = pivot + context.DesiredBodyRotation * (restOffset * rig.transform.lossyScale.y);

                    break;

                case PoseAnchor.GliderBar:
                    position = bone == CreatureBone.LeftHand ? context.Draft.GliderLeftGrip : context.Draft.GliderRightGrip;

                    break;

                case PoseAnchor.ExternalFrom:
                case PoseAnchor.ExternalTo:
                    PoseTrackKey key = anchor == PoseAnchor.ExternalFrom ? PoseTrackKey.From : PoseTrackKey.To;
                    PosePart part = PartOf(bone);
                    point = default;

                    return context.Draft.AnchorPoints != null && context.Draft.AnchorPoints.TryGet(part, key, out point);

                default:
                    position = rig.transform.position;

                    break;
            }

            point = new PoseAnchorPoint(position, Vector3.zero);

            return true;
        }

        private Vector3 JointOf(in PosePointSpaceContext context, CreatureBone bone)
        {
            CreatureRigView rig = context.Draft.Frame.Rig;

            if (bone == CreatureBone.LeftFoot || bone == CreatureBone.RightFoot)
                return rig.BoneOf(CreatureBone.Hips).position;

            CreatureBone shoulder = bone == CreatureBone.LeftHand ? CreatureBone.LeftUpperArm : CreatureBone.RightUpperArm;
            Transform transform = rig.BoneOf(shoulder);

            return transform == null ? rig.transform.position : transform.position;
        }

        private PosePart PartOf(CreatureBone bone)
        {
            return bone switch
            {
                CreatureBone.Hips => PosePart.Hips,
                CreatureBone.LeftHand => PosePart.LeftHand,
                CreatureBone.RightHand => PosePart.RightHand,
                CreatureBone.LeftFoot => PosePart.LeftFoot,
                CreatureBone.RightFoot => PosePart.RightFoot,
                _ => throw new ArgumentOutOfRangeException(nameof(bone), bone, "The bone is not a point part")
            };
        }
    }
}
