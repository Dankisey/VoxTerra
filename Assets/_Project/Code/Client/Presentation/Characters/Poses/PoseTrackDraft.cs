using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Общая постановка дорожки поверх позы под слоем: точная выборка, смесь, якоря и ограничения без кадровых аллокаций.</summary>
    public sealed class PoseTrackDraft
    {
        private const float HALF = 0.5f;
        private const float MIN_AXIS_LENGTH_SQUARED = 1e-8f;
        private static readonly CreatureBone[] _bones =
        {
            CreatureBone.Hips, CreatureBone.Spine, CreatureBone.Chest, CreatureBone.Neck, CreatureBone.Head,
            CreatureBone.LeftHand, CreatureBone.RightHand, CreatureBone.LeftFoot, CreatureBone.RightFoot
        };

        private readonly PosePartSample[] _first = new PosePartSample[PoseTrackSampler.PartCount];
        private readonly PosePartSample[] _second = new PosePartSample[PoseTrackSampler.PartCount];
        private readonly PosePartSample[] _samples = new PosePartSample[PoseTrackSampler.PartCount];
        private readonly Vector3[] _sourcePoints = new Vector3[_bones.Length];
        private readonly Quaternion[] _sourceRotations = new Quaternion[_bones.Length];
        private readonly Vector3[] _placedSourcePoints = new Vector3[_bones.Length];
        private readonly Quaternion[] _placedSourceRotations = new Quaternion[_bones.Length];
        private readonly bool[] _hasPlacedBones = new bool[_bones.Length];

        private PoseTrackDraftContext _context;
        private Quaternion _bodyRotation;
        private Quaternion _desiredBodyRotation;
        private PosePartSample _placedHips;
        private PoseBodyCorrection _bodyCorrection;
        private bool _hasFrame;
        private bool _hasReportedMissingTrack;
        private bool _hasReportedBrokenBlend;
        private bool _hasReportedMissingAnchor;
        private bool _hasReportedCollapsedAxis;

        public IReadOnlyList<CreatureBone> PlacedBones => _bones;

        public void PlaceOver(in PoseTrackDraftContext context)
        {
            Prepare(context);
            PlaceBody(default);
            PlaceHead();
            PlaceLimbs();
        }

        public void Prepare(in PoseTrackDraftContext context)
        {
            _context = context;
            _hasFrame = false;
            Array.Clear(_hasPlacedBones, 0, _hasPlacedBones.Length);

            if (context.Track == null
                || context.Track.TryGetPhase(context.FirstPhase, out PoseTrackPhase first) == false
                || context.Track.TryGetPhase(context.SecondPhase, out PoseTrackPhase second) == false)
            {
                if (_hasReportedMissingTrack == false)
                {
                    Debug.LogError("A cyclic pose has no track or its selected phases are missing.");
                    _hasReportedMissingTrack = true;
                }

                return;
            }

            PoseTrackSampler.Sample(first, context.PhaseShare, context.Clocks, _first);
            PoseTrackSampler.Sample(second, context.PhaseShare, context.Clocks, _second);

            if (_hasReportedBrokenBlend == false && HasBrokenBlend())
            {
                Debug.LogError("The cyclic pose blends parts with incompatible anchor, frame, units or reach rules.");
                _hasReportedBrokenBlend = true;
            }

            PoseTrackSampler.Blend(_first, _second, context.Blend, _samples);
            CapturePose(context.Frame.Rig);
            _placedHips = _samples[(int)PosePart.Hips];
            _bodyCorrection = default;
            RefreshBodyRotation();
            _hasFrame = true;
        }

        public PosePartSample SampleOf(PosePart part)
        {
            return _hasFrame ? _samples[(int)part] : default;
        }

        public Vector3 BeneathPointOf(CreatureBone bone)
        {
            int index = IndexOf(bone);

            if (index < 0)
                throw new ArgumentOutOfRangeException(nameof(bone), bone, "The draft has no source for this bone");

            return _sourcePoints[index];
        }

        public void PlaceBody(in PoseBodyCorrection correction)
        {
            if (_hasFrame == false)
                return;

            _bodyCorrection = correction;
            PosePartSample hips = _samples[(int)PosePart.Hips];
            _placedHips = hips.WithLeanDegrees(hips.LeanDegrees + correction.LeanDeltaDegrees);
            RestoreBodyBeneath();
            RefreshBodyRotation();

            PlacePoint(PosePart.Hips, CreatureBone.Hips);
            PlaceTorso();
        }

        public void PlaceLimbs()
        {
            if (_hasFrame == false)
                return;

            PlacePoint(PosePart.LeftHand, CreatureBone.LeftHand);
            PlacePoint(PosePart.RightHand, CreatureBone.RightHand);
            PlacePoint(PosePart.LeftFoot, CreatureBone.LeftFoot);
            PlacePoint(PosePart.RightFoot, CreatureBone.RightFoot);
        }

        public bool TryGetPointSpace(PosePartMotion motion, out PoseAnchorSpace space)
        {
            return TryGetPointSpace(motion, PoseTrackKey.From, out space);
        }

        public bool TryGetPointSpace(PosePartMotion motion, PoseTrackKey key, out PoseAnchorSpace space)
        {
            if (_hasFrame == false || motion == null || TryGetBone(motion.Part, out CreatureBone bone) == false)
            {
                space = default(PoseAnchorSpace);

                return false;
            }

            PosePartSample sample = _samples[(int)motion.Part];
            PosePartGeometry geometry = sample.IsPosed ? sample.Geometry : PosePartGeometry.Of(motion);

            return TryGetSpace(geometry, bone, sample.UsesPlacedBase, key, motion.From.Point, out space);
        }

        public bool TryGetPointTarget(PosePart part, out PosePointTarget target)
        {
            target = default;

            if (_hasFrame == false || TryGetBone(part, out CreatureBone bone) == false)
                return false;

            PosePartSample sample = SampleForPlacement(part);

            if (sample.IsPosed == false || TryGetSpace(sample.Geometry, bone, sample.UsesPlacedBase, PoseTrackKey.From, sample.FromPoint, out PoseAnchorSpace space) == false)
                return false;

            target = space.PointTargetOf(sample);

            return true;
        }

        public bool IsPosed(CreatureBone bone)
        {
            if (_hasFrame == false)
                return false;

            for (int index = 0; index < _bones.Length; index++)
            {
                if (_bones[index] == bone)
                    return _hasPlacedBones[index];
            }

            return false;
        }

        private void CapturePose(CreatureRigView rig)
        {
            for (int index = 0; index < _bones.Length; index++)
            {
                Transform bone = rig.BoneOf(_bones[index]);

                if (bone == null)
                    continue;

                _sourcePoints[index] = bone.position;
                _sourceRotations[index] = bone.rotation;
                _placedSourcePoints[index] = bone.position;
                _placedSourceRotations[index] = bone.rotation;
            }
        }

        private void PlacePoint(PosePart part, CreatureBone bone)
        {
            PosePartSample sample = SampleForPlacement(part);
            Transform transform = _context.Frame.Rig.BoneOf(bone);

            if (sample.IsPosed == false || sample.PartWeight <= 0f || transform == null)
                return;

            CapturePlacedBase(bone, sample);

            if (TryGetSpace(sample.Geometry, bone, sample.UsesPlacedBase, PoseTrackKey.From, sample.FromPoint, out PoseAnchorSpace space) == false)
                return;

            transform.SetPositionAndRotation(space.PointOf(sample), space.RotationOf(sample));
            _hasPlacedBones[IndexOf(bone)] = true;
        }

        public void PlaceHead()
        {
            if (_hasFrame == false)
                return;

            CreatureRigView rig = _context.Frame.Rig;
            PosePartSample torso = _samples[(int)PosePart.Torso];
            PosePartSample head = _samples[(int)PosePart.Head];
            Quaternion torsoTurn = _bodyRotation * Quaternion.Euler(torso.LeanDegrees, torso.TwistDegrees, 0f);
            float headInput = head.Geometry.LeanInputShare;
            Quaternion headTurn = _context.PoseRotation * Quaternion.Euler(head.LeanDegrees + _context.BodyLeanDegrees * headInput, head.TwistDegrees, 0f);

            if (head.IsPosed)
            {
                CapturePlacedBase(CreatureBone.Head, head);

                if (head.Geometry.HeadMode == PoseHeadMode.HeadAndNeck)
                {
                    CapturePlacedBase(CreatureBone.Neck, head);
                    Quaternion sourceChest = _sourceRotations[IndexOf(CreatureBone.Chest)] * Quaternion.Inverse(rig.RestRotationOf(CreatureBone.Chest));
                    Quaternion neckChest = torso.IsPosed ? Quaternion.Slerp(sourceChest, torsoTurn, torso.PartWeight) : sourceChest;
                    Turn(CreatureBone.Neck, Quaternion.Slerp(neckChest, headTurn, HALF), head);
                }

                Turn(CreatureBone.Head, headTurn, head);
            }
        }

        private void PlaceTorso()
        {
            PosePartSample torso = _samples[(int)PosePart.Torso];

            if (torso.IsPosed == false)
                return;

            Quaternion turn = _bodyRotation * Quaternion.Euler(torso.LeanDegrees, torso.TwistDegrees, 0f);
            CapturePlacedBase(CreatureBone.Spine, torso);
            CapturePlacedBase(CreatureBone.Chest, torso);
            Turn(CreatureBone.Spine, turn, torso);
            Turn(CreatureBone.Chest, turn, torso);
        }

        private PosePartSample SampleForPlacement(PosePart part)
        {
            return part == PosePart.Hips ? _placedHips : _samples[(int)part];
        }

        private void RefreshBodyRotation()
        {
            float inputShare = _placedHips.Geometry.LeanInputShare;
            Quaternion desired = _context.PoseRotation * Quaternion.Euler(
                _placedHips.LeanDegrees + _context.BodyLeanDegrees * inputShare, _placedHips.TwistDegrees, 0f
            );
            _desiredBodyRotation = desired;
            Quaternion source = _sourceRotations[0] * Quaternion.Inverse(_context.Frame.Rig.RestRotationOf(CreatureBone.Hips));
            _bodyRotation = _placedHips.IsPosed ? Quaternion.Slerp(source, desired, _placedHips.PartWeight) : source;
        }

        private void RestoreBodyBeneath()
        {
            RestoreBeneath(CreatureBone.Hips);
            RestoreBeneath(CreatureBone.Spine);
            RestoreBeneath(CreatureBone.Chest);
        }

        private void RestoreBeneath(CreatureBone bone)
        {
            int index = IndexOf(bone);
            Transform transform = _context.Frame.Rig.BoneOf(bone);
            _hasPlacedBones[index] = false;

            if (transform != null)
                transform.SetPositionAndRotation(_sourcePoints[index], _sourceRotations[index]);
        }

        private void Turn(CreatureBone bone, Quaternion turn, in PosePartSample sample)
        {
            if (sample.PartWeight <= 0f)
                return;

            CreatureRigView rig = _context.Frame.Rig;
            Transform transform = rig.BoneOf(bone);

            if (transform == null)
                return;

            int index = IndexOf(bone);
            Quaternion source = sample.UsesPlacedBase ? _placedSourceRotations[index] : _sourceRotations[index];
            transform.rotation = Quaternion.Slerp(source, turn * rig.RestRotationOf(bone), _context.BodyWeight * sample.PartWeight);
            _hasPlacedBones[index] = true;
        }

        private void CapturePlacedBase(CreatureBone bone, in PosePartSample sample)
        {
            if (sample.UsesPlacedBase == false)
                return;

            Transform transform = _context.Frame.Rig.BoneOf(bone);

            if (transform == null)
                return;

            int index = IndexOf(bone);
            _placedSourcePoints[index] = transform.position;
            _placedSourceRotations[index] = transform.rotation;
        }

        private bool TryGetSpace(in PosePartGeometry geometry, CreatureBone bone, bool usesPlacedBase, PoseTrackKey key, Vector3 fromKeyPoint, out PoseAnchorSpace space)
        {
            bool needsGrips = geometry.Anchor == PoseAnchor.GliderBar || geometry.ToAnchor == PoseAnchor.GliderBar;

            if (needsGrips && _context.HasGliderGrips == false)
            {
                if (_hasReportedMissingAnchor == false)
                {
                    Debug.LogError("The pose asks for a glider bar, but its owner provides no grip anchors.");
                    _hasReportedMissingAnchor = true;
                }

                space = default;

                return false;
            }

            PoseFrame frame = _context.Frame;
            CreatureRigView rig = frame.Rig;
            Transform transform = rig.BoneOf(bone);

            if (transform == null)
            {
                space = default(PoseAnchorSpace);

                return false;
            }

            bool isFoot = bone == CreatureBone.LeftFoot || bone == CreatureBone.RightFoot;
            Quaternion rotation = bone == CreatureBone.Hips && geometry.PointFrame == PosePointFrame.Body
                ? _desiredBodyRotation : RotationOf(geometry.PointFrame);
            bool hasFrom = TryGetAnchor(geometry.Anchor, bone, out PoseAnchorPoint from);
            bool hasTo = TryGetAnchor(geometry.ToAnchor, bone, out PoseAnchorPoint to);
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
                from = new PoseAnchorPoint(from.Position + _bodyCorrection.WorldOffset, from.ToSurface, from.HasContact);
                to = new PoseAnchorPoint(to.Position + _bodyCorrection.WorldOffset, to.ToSurface, to.HasContact);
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

                Vector3 y = axisY.normalized * frame.Body.LegReach;
                Vector3 x = rotation * Vector3.right * frame.Body.StanceHalfWidth;
                Vector3 z = rotation * Vector3.forward * frame.Body.Scale;
                matrix.SetColumn(0, new Vector4(x.x, x.y, x.z, 0f));
                matrix.SetColumn(1, new Vector4(y.x, y.y, y.z, 0f));
                matrix.SetColumn(2, new Vector4(z.x, z.y, z.z, 0f));
            }

            Vector3 joint = JointOf(bone);
            float handReach = _context.HandReach > 0f ? _context.HandReach : frame.Body.ArmReach;
            float naturalReach = isFoot ? frame.Body.LegReach : handReach;
            float reach = geometry.ReachDistance > 0f ? geometry.ReachDistance * frame.Body.Scale : naturalReach;
            Vector3 pivot = geometry.Pivot == PosePointPivot.Ankle ? new Vector3(0f, frame.Body.AnkleHeight, -geometry.AnkleBack * frame.Body.Scale) : Vector3.zero;
            int index = IndexOf(bone);
            float weight = isFoot ? _context.LegsWeight : _context.BodyWeight;
            Quaternion boneRotation = RotationOf(geometry.RotationFrame);
            Vector3 sourcePoint = usesPlacedBase ? _placedSourcePoints[index] : _sourcePoints[index];
            Quaternion sourceRotation = usesPlacedBase ? _placedSourceRotations[index] : _sourceRotations[index];
            space = new PoseAnchorSpace(
                matrix, boneRotation, rig.RestRotationOf(bone), sourcePoint, sourceRotation,
                joint, pivot, reach, weight, _context.LegsWeight, frame.Body.Scale, _context.BodyLeanDegrees, geometry.ReachMode,
                from, to, geometry.FromFallback, key, fromKeyPoint
            );

            return true;
        }

        private bool HasBrokenBlend()
        {
            for (int index = 0; index < _first.Length; index++)
            {
                PosePartSample first = _first[index];
                PosePartSample second = _second[index];
                bool both = first.IsPosed && second.IsPosed;
                bool compatible = first.Geometry.CanBlendWith(second.Geometry)
                    && first.Space == second.Space && first.HasReachLimit == second.HasReachLimit
                    && first.KeepsWalkerStance == second.KeepsWalkerStance;

                if (both && compatible == false)
                    return true;
            }

            return false;
        }

        private Quaternion RotationOf(PosePointFrame pointFrame)
        {
            if (pointFrame == PosePointFrame.Body)
                return _bodyRotation;

            if (pointFrame == PosePointFrame.PlacedHips)
            {
                CreatureRigView rig = _context.Frame.Rig;
                Transform hips = rig.BoneOf(CreatureBone.Hips);

                return hips.rotation * Quaternion.Inverse(rig.RestRotationOf(CreatureBone.Hips));
            }

            return _context.PoseRotation;
        }

        private bool TryGetAnchor(PoseAnchor anchor, CreatureBone bone, out PoseAnchorPoint point)
        {
            CreatureRigView rig = _context.Frame.Rig;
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
                    Vector3 pivot = rig.transform.TransformPoint(_context.BodyPivot);
                    Vector3 restOffset = rig.RestPositionOf(CreatureBone.Hips) - _context.BodyPivot;
                    position = pivot + _desiredBodyRotation * (restOffset * rig.transform.lossyScale.y);

                    break;

                case PoseAnchor.GliderBar:
                    position = bone == CreatureBone.LeftHand ? _context.GliderLeftGrip : _context.GliderRightGrip;

                    break;

                case PoseAnchor.ExternalFrom:
                case PoseAnchor.ExternalTo:
                    PoseTrackKey key = anchor == PoseAnchor.ExternalFrom ? PoseTrackKey.From : PoseTrackKey.To;
                    PosePart part = PartOf(bone);
                    point = default;

                    return _context.AnchorPoints != null && _context.AnchorPoints.TryGet(part, key, out point);

                default:
                    position = rig.transform.position;

                    break;
            }

            point = new PoseAnchorPoint(position, Vector3.zero);

            return true;
        }

        private Vector3 JointOf(CreatureBone bone)
        {
            CreatureRigView rig = _context.Frame.Rig;

            if (bone == CreatureBone.LeftFoot || bone == CreatureBone.RightFoot)
                return rig.BoneOf(CreatureBone.Hips).position;

            CreatureBone shoulder = bone == CreatureBone.LeftHand ? CreatureBone.LeftUpperArm : CreatureBone.RightUpperArm;
            Transform transform = rig.BoneOf(shoulder);

            return transform == null ? rig.transform.position : transform.position;
        }

        private static int IndexOf(CreatureBone bone)
        {
            for (int index = 0; index < _bones.Length; index++)
            {
                if (_bones[index] == bone)
                    return index;
            }

            return -1;
        }

        private static PosePart PartOf(CreatureBone bone)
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

        private static bool TryGetBone(PosePart part, out CreatureBone bone)
        {
            bone = part switch
            {
                PosePart.Hips => CreatureBone.Hips,
                PosePart.LeftHand => CreatureBone.LeftHand,
                PosePart.RightHand => CreatureBone.RightHand,
                PosePart.LeftFoot => CreatureBone.LeftFoot,
                PosePart.RightFoot => CreatureBone.RightFoot,
                _ => CreatureBone.None
            };

            return bone != CreatureBone.None;
        }
    }
}
