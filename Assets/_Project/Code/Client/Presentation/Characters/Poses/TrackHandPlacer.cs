using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class TrackHandPlacer
    {
        private const float LEFT = -1f;
        private const float RIGHT = 1f;

        private readonly SampledTrack _track;
        private readonly TrackPointFinder _points;
        private readonly BowMotion _bowMotion;
        private readonly FootReach _footReach;
        private readonly PartTurn _partTurn;

        public TrackHandPlacer(SampledTrack track, TrackPointFinder points,
            BowMotion bowMotionDependency,
            FootReach footReachDependency,
            PartTurn partTurnDependency
        )
        {
            _bowMotion = bowMotionDependency;
            _footReach = footReachDependency;
            _partTurn = partTurnDependency;
            _track = track;
            _points = points;
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            switch (bone)
            {
                case CreatureBone.LeftHand:
                    return TryGetHandTarget(bone, CreatureBone.LeftUpperArm, LEFT, frame, out target);

                case CreatureBone.RightHand:
                    return TryGetHandTarget(bone, CreatureBone.RightUpperArm, RIGHT, frame, out target);

                default:
                    target = default(BoneTarget);

                    return false;
            }
        }

        private Quaternion BladeTurnOf(in PosePartSample sample)
        {
            Vector3 direction = sample.WeaponDirection;
            Quaternion aim = Quaternion.FromToRotation(Vector3.up, direction);
            Quaternion roll = Quaternion.AngleAxis(sample.WeaponRollDegrees, direction);

            return roll * aim;
        }

        private bool TryGetHandTarget(CreatureBone bone, CreatureBone upperArm, float side, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            PoseTrackGrip grip = _track.Hands.Grip;
            PosePart part = HandPartOf(bone);
            PosePartSample sample = _track.Of(part);
            bool isByRole = part == PosePart.WeaponHand || part == PosePart.FreeHand;
            bool areHandRoleTargetsIgnored = isByRole && grip == PoseTrackGrip.IgnoreHandRoleTargets;

            if (sample.IsPosed == false || areHandRoleTargetsIgnored)
                return false;

            if (part == PosePart.FreeHand && grip == PoseTrackGrip.Bow)
            {
                target = StringHandTarget(bone, frame);

                return true;
            }

            Vector3 point = _points.PointOf(sample, side, frame);
            Transform shoulder = frame.Rig.BoneOf(upperArm);
            Quaternion rotation = HandRotationOf(bone, part, sample, frame);

            if (HoldsWeapon(part))
                point = WristOnWeapon(bone, point, rotation, frame);

            if (sample.HasReachLimit && shoulder != null)
                point = (Vector3)_footReach.WithinJointReach(point, shoulder.position, frame.Body.ArmReach);

            target = new BoneTarget(point, true, rotation, true, _track.Weight, false);

            return true;
        }

        private PosePart HandPartOf(CreatureBone hand)
        {
            PosePart bySide = hand == CreatureBone.LeftHand ? PosePart.LeftHand : PosePart.RightHand;

            if (_track.Of(bySide).IsPosed)
                return bySide;

            return hand == _track.Hands.WeaponHand ? PosePart.WeaponHand : PosePart.FreeHand;
        }

        private bool HoldsWeapon(PosePart part)
        {
            PoseTrackGrip grip = _track.Hands.Grip;

            return part == PosePart.WeaponHand && (grip == PoseTrackGrip.Blade || grip == PoseTrackGrip.Bow);
        }

        private Quaternion HandRotationOf(CreatureBone bone, PosePart part, in PosePartSample sample, in PoseFrame frame)
        {
            if (HoldsWeapon(part) == false)
                return _partTurn.InBody(frame, _partTurn.Of(sample, PartTurn.WHOLE), bone);

            WeaponHold hold = _track.Hands.WeaponHold;
            Quaternion weapon = _track.Hands.Grip == PoseTrackGrip.Blade
                ? frame.RigTransform.rotation * BladeTurnOf(sample)
                : _points.AimRotationOf(frame) * (Quaternion)_bowMotion.WeaponRotation(_track.BowShape());

            return hold.HandAxesFor(weapon) * frame.Rig.RestRotationOf(bone);
        }

        // Track points mark the weapon origin, so the wrist moves back by the grip point and the weapon keeps its arc.
        private Vector3 WristOnWeapon(CreatureBone bone, Vector3 weaponOrigin, Quaternion handRotation, in PoseFrame frame)
        {
            Quaternion handAxes = handRotation * Quaternion.Inverse(frame.Rig.RestRotationOf(bone));

            return _track.Hands.WeaponHold.WristFor(weaponOrigin, handAxes, HandScaleOf(bone, frame));
        }

        private float HandScaleOf(CreatureBone bone, in PoseFrame frame)
        {
            Transform hand = frame.Rig.BoneOf(bone);

            return hand != null ? hand.lossyScale.y : frame.Scale;
        }

        // Knuckles run along the string and the fingers point at the bow, so the string sits in the finger hook.
        private BoneTarget StringHandTarget(CreatureBone bone, in PoseFrame frame)
        {
            BowSample shape = _track.BowShape();
            Quaternion aimRotation = _points.AimRotationOf(frame);
            Vector3 nock = _points.AimedPoint(frame.PosePoint((Vector3)_bowMotion.ArrowNock(shape)), frame);
            Vector3 shot = aimRotation * (Vector3)_bowMotion.AimDirection(shape);
            Vector3 bowUp = aimRotation * (Vector3)shape.BowUp;
            Quaternion handAxes = Quaternion.LookRotation(bowUp, -shot);
            Vector3 hook = frame.HasHumanoidPose ? frame.Settings.Body.HandShapes.StringHookPointOf(bone) : Vector3.zero;
            Vector3 wrist = nock - handAxes * (hook * HandScaleOf(bone, frame));

            return new BoneTarget(wrist, true, handAxes * frame.Rig.RestRotationOf(bone), true, _track.Weight, false);
        }
    }
}
