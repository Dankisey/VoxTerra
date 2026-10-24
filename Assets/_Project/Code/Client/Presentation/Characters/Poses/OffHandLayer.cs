using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class OffHandLayer : IPoseLayer
    {
        private readonly HumanoidPose _pose;
        private readonly StrikeLayer _strike;

        private OffHandHold _hold;
        private GripReach _reach;

        public OffHandLayer(HumanoidPose pose, StrikeLayer strike)
        {
            _pose = pose;
            _strike = strike;
        }

        private enum OffHandHold
        {
            Strike = 0,
            Grip = 1,
            Rest = 2
        }

        public PoseLayerKind Kind => PoseLayerKind.OffHand;

        public void ChooseHold(in HumanoidActionInput action, float deltaTime)
        {
            if (_strike.PosesFreeHand)
            {
                _hold = OffHandHold.Strike;
                _reach = default(GripReach);

                return;
            }

            OffHandHold previous = _hold;
            _hold = _pose.Equipment.IsTwoHandedGrip(action) ? OffHandHold.Grip : OffHandHold.Rest;

            if (_hold != OffHandHold.Grip)
            {
                _reach = default(GripReach);

                return;
            }

            bool hasReach = _pose.Equipment.TryGetStrikePose(action, out StrikeAnimation strike) && strike.GripReachSeconds > 0f;
            bool startsReaching = hasReach && previous != OffHandHold.Grip;

            if (startsReaching)
                _reach = GripReach.From(_pose.Rig, _pose.Equipment, strike);

            _reach = _reach.Advanced(deltaTime);
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            return _hold switch
            {
                OffHandHold.Grip => TryGetGripTarget(bone, frame, out target),

                OffHandHold.Rest => TryGetRestTarget(bone, frame, out target),

                _ => false
            };
        }

        private bool TryGetGripTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool hasGrip = _pose.Equipment.TryGetOffHandGrip(out WeaponGrip grip);

            if (hasGrip == false || grip.OffHandBone != bone)
                return false;

            Quaternion gripRotation = grip.Rotation * frame.Rig.RestRotationOf(bone);

            if (_reach.IsReaching == false || _reach.Bone != bone)
            {
                target = BoneTarget.Place(grip.Position, gripRotation, BoneTarget.FULL_WEIGHT);

                return true;
            }

            target = BoneTarget.Place(_reach.PositionOf(frame, grip.Position), _reach.RotationOf(frame, gripRotation), BoneTarget.FULL_WEIGHT);

            return true;
        }

        private readonly struct GripReach
        {
            private const float ARC_PEAK = 4f;

            private readonly Vector3 _startLocal;
            private readonly Quaternion _startLocalRotation;
            private readonly Vector3 _arc;
            private readonly float _seconds;
            private readonly float _elapsed;

            private GripReach(CreatureBone bone, Vector3 startLocal, Quaternion startLocalRotation, Vector3 arc, float seconds, float elapsed)
            {
                Bone = bone;
                _startLocal = startLocal;
                _startLocalRotation = startLocalRotation;
                _arc = arc;
                _seconds = seconds;
                _elapsed = elapsed;
            }

            public CreatureBone Bone { get; }

            public bool IsReaching => _seconds > 0f && _elapsed < _seconds;

            private float Share
            {
                get
                {
                    float linear = Mathf.Clamp01(_elapsed / _seconds);

                    return linear * linear * (3f - 2f * linear);
                }
            }

            public static GripReach From(CreatureRigView rig, CharacterEquipment equipment, StrikeAnimation strike)
            {
                bool hasGrip = equipment.TryGetOffHandGrip(out WeaponGrip grip);
                Transform hand = hasGrip ? rig.BoneOf(grip.OffHandBone) : null;

                if (hand == null)
                    return default(GripReach);

                Transform root = rig.transform;
                Vector3 startLocal = root.InverseTransformPoint(hand.position);
                Quaternion startLocalRotation = Quaternion.Inverse(root.rotation) * hand.rotation;

                return new GripReach(grip.OffHandBone, startLocal, startLocalRotation, strike.GripReachArc, strike.GripReachSeconds, 0f);
            }

            public GripReach Advanced(float deltaTime)
            {
                return new GripReach(Bone, _startLocal, _startLocalRotation, _arc, _seconds, _elapsed + deltaTime);
            }

            public Vector3 PositionOf(in PoseFrame frame, Vector3 gripPosition)
            {
                Transform root = frame.RigTransform;
                float share = Share;
                Vector3 gripLocal = root.InverseTransformPoint(gripPosition);
                Vector3 swing = _arc * (frame.ArmatureScale * ARC_PEAK * share * (1f - share));

                return root.TransformPoint(Vector3.Lerp(_startLocal, gripLocal, share) + swing);
            }

            public Quaternion RotationOf(in PoseFrame frame, Quaternion gripRotation)
            {
                Quaternion start = frame.RigTransform.rotation * _startLocalRotation;

                return Quaternion.Slerp(start, gripRotation, Share);
            }
        }

        private bool TryGetRestTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool hasRest = _pose.Equipment.TryGetOffHandRest(out Vector3 local, out CreatureBone restBone);

            if (hasRest == false || restBone != bone)
                return false;

            target = BoneTarget.Move(frame.PosePoint(local), BoneTarget.FULL_WEIGHT);

            return true;
        }
    }
}
