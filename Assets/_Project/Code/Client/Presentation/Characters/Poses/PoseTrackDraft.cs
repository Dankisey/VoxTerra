using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class PoseTrackDraft
    {
        private const float HALF = 0.5f;

        private readonly CreatureBone[] _bones =
        {
            CreatureBone.Hips, CreatureBone.Spine, CreatureBone.Chest, CreatureBone.Neck, CreatureBone.Head,
            CreatureBone.LeftHand, CreatureBone.RightHand, CreatureBone.LeftFoot, CreatureBone.RightFoot
        };

        private readonly PosePointSpaceResolver _pointSpaces;
        private readonly PosePartSample[] _first;
        private readonly PosePartSample[] _second;
        private readonly PosePartSample[] _samples;
        private readonly Vector3[] _sourcePoints;
        private readonly Quaternion[] _sourceRotations;
        private readonly Vector3[] _placedSourcePoints;
        private readonly Quaternion[] _placedSourceRotations;
        private readonly bool[] _hasPlacedBones;

        private PoseTrackDraftContext _context;
        private Quaternion _bodyRotation;
        private Quaternion _desiredBodyRotation;
        private PosePartSample _placedHips;
        private PoseBodyCorrection _bodyCorrection;
        private bool _hasFrame;
        private bool _hasReportedMissingTrack;
        private bool _hasReportedBrokenBlend;
        private readonly FootReach _footReach;
        private readonly PosePartGeometryFactory _posePartGeometryFactory;
        private readonly PoseTrackSampler _poseTrackSampler;
        private readonly WallLimbReach _wallLimbReach;

        public PoseTrackDraft(
            FootReach footReachDependency,
            PosePartGeometryFactory posePartGeometryFactoryDependency,
            PoseTrackSampler poseTrackSamplerDependency,
            WallLimbReach wallLimbReachDependency
        )
        {
            _footReach = footReachDependency;
            _posePartGeometryFactory = posePartGeometryFactoryDependency;
            _poseTrackSampler = poseTrackSamplerDependency;
            _wallLimbReach = wallLimbReachDependency;
            _sourcePoints = new Vector3[_bones.Length];
            _sourceRotations = new Quaternion[_bones.Length];
            _placedSourcePoints = new Vector3[_bones.Length];
            _placedSourceRotations = new Quaternion[_bones.Length];
            _hasPlacedBones = new bool[_bones.Length];
            _pointSpaces = new PosePointSpaceResolver(footReachDependency: _footReach, wallLimbReachDependency: _wallLimbReach);
            _first = new PosePartSample[_poseTrackSampler.PartCount];
            _second = new PosePartSample[_poseTrackSampler.PartCount];
            _samples = new PosePartSample[_poseTrackSampler.PartCount];
        }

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

            _poseTrackSampler.Sample(first, context.PhaseShare, context.Clocks, _first);
            _poseTrackSampler.Sample(second, context.PhaseShare, context.Clocks, _second);

            if (_hasReportedBrokenBlend == false && HasBrokenBlend())
            {
                Debug.LogError("The cyclic pose blends parts with incompatible anchor, frame, units or reach rules.");
                _hasReportedBrokenBlend = true;
            }

            _poseTrackSampler.Blend(_first, _second, context.Blend, _samples);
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
            PosePartGeometry geometry = sample.IsPosed ? sample.Geometry : _posePartGeometryFactory.Of(motion);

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
            Quaternion torsoTurn = TorsoTurnOf(torso);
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

            Quaternion turn = TorsoTurnOf(torso);
            CapturePlacedBase(CreatureBone.Spine, torso);
            CapturePlacedBase(CreatureBone.Chest, torso);
            Turn(CreatureBone.Spine, turn, torso);
            Turn(CreatureBone.Chest, turn, torso);
        }

        private Quaternion TorsoTurnOf(in PosePartSample torso)
        {
            return _bodyRotation * Quaternion.Euler(torso.LeanDegrees, torso.TwistDegrees, 0f) * SpineRollOf(torso);
        }

        // Roll turns the body around its own spine after lean, so a swimmer lying flat rolls side to side.
        private Quaternion SpineRollOf(in PosePartSample body)
        {
            return Quaternion.AngleAxis(body.RollDegrees, Vector3.up);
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
            ) * SpineRollOf(_placedHips);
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
            PosePointSpaceContext context = new PosePointSpaceContext(
                _context,
                _bodyRotation,
                _desiredBodyRotation,
                _bodyCorrection,
                _sourcePoints,
                _sourceRotations,
                _placedSourcePoints,
                _placedSourceRotations,
                IndexOf(bone)
            );

            return _pointSpaces.TryResolve(context, geometry, bone, usesPlacedBase, key, fromKeyPoint, out space);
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

        private int IndexOf(CreatureBone bone)
        {
            for (int index = 0; index < _bones.Length; index++)
            {
                if (_bones[index] == bone)
                    return index;
            }

            return -1;
        }

        private bool TryGetBone(PosePart part, out CreatureBone bone)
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
