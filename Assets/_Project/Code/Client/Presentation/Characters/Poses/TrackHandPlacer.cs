using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Кисти по дорожке: по стороне или по роли, с оружием так, как его держат.</summary>
    /// <remarks>
    /// Клинок и лук держатся по-разному: клинок — по своему направлению и крену, лук — вдоль выстрела по натяжению,
    /// а вторая кисть тогда тянет тетиву на нок стрелы.
    /// </remarks>
    public sealed class TrackHandPlacer
    {
        private const float LEFT = -1f;
        private const float RIGHT = 1f;

        private readonly SampledTrack _track;
        private readonly TrackPointFinder _points;

        public TrackHandPlacer(SampledTrack track, TrackPointFinder points)
        {
            _track = track;
            _points = points;
        }

        /// <returns><c>false</c> и для костей не кистей: их ставят другие.</returns>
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

        /// <remarks>Модель смотрит вверх по своей Y; крен вокруг клинка разворачивает лезвие, иначе катана резала бы плашмя.</remarks>
        private static Quaternion BladeTurnOf(in PosePartSample sample)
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
            bool hasNoWeapon = isByRole && grip == PoseTrackGrip.NoHands;

            if (sample.IsPosed == false || hasNoWeapon)
                return false;

            if (part == PosePart.FreeHand && grip == PoseTrackGrip.Bow)
            {
                target = StringHandTarget(bone, frame);

                return true;
            }

            Vector3 point = _points.PointOf(sample, side, frame);
            Transform shoulder = frame.Rig.BoneOf(upperArm);

            if (sample.HasReachLimit && shoulder != null)
                point = (Vector3)FootStepper.WithinJointReach(point, shoulder.position, frame.Body.ArmReach);

            target = BoneTarget.Place(point, HandRotationOf(bone, part, sample, frame), _track.Weight);

            return true;
        }

        /// <summary>Часть, которая ведёт кисть: по стороне, если дорожка их называет, иначе по роли.</summary>
        private PosePart HandPartOf(CreatureBone hand)
        {
            PosePart bySide = hand == CreatureBone.LeftHand ? PosePart.LeftHand : PosePart.RightHand;

            if (_track.Of(bySide).IsPosed)
                return bySide;

            return hand == _track.Hands.WeaponHand ? PosePart.WeaponHand : PosePart.FreeHand;
        }

        /// <remarks>Пустая кисть доворачивается по телу: послушная невидимому оружию, она проворачивалась вокруг себя.</remarks>
        private Quaternion HandRotationOf(CreatureBone bone, PosePart part, in PosePartSample sample, in PoseFrame frame)
        {
            PoseTrackHands hands = _track.Hands;
            bool isWeaponHand = part == PosePart.WeaponHand;
            Quaternion weapon;

            if (isWeaponHand && hands.Grip == PoseTrackGrip.Blade)
                weapon = frame.RigTransform.rotation * BladeTurnOf(sample);
            else if (isWeaponHand && hands.Grip == PoseTrackGrip.Bow)
                weapon = _points.AimRotationOf(frame) * (Quaternion)BowMotion.WeaponRotation(_track.BowShape());
            else
                return PartTurn.InBody(frame, PartTurn.Of(sample, PartTurn.WHOLE), bone);

            return weapon * Quaternion.Inverse(hands.WeaponPlacement) * frame.Rig.RestRotationOf(bone);
        }

        /// <remarks>
        /// Авторская точка тянущей кисти задаёт только длину и сторону натяжения: стрела обязана проходить через
        /// середину лука, поэтому кисть встаёт на нок, отложенный назад по линии выстрела.
        /// </remarks>
        private BoneTarget StringHandTarget(CreatureBone bone, in PoseFrame frame)
        {
            BowSample shape = _track.BowShape();
            Quaternion aimRotation = _points.AimRotationOf(frame);
            Vector3 nock = _points.AimedPoint(frame.PosePoint((Vector3)BowMotion.ArrowNock(shape)), frame);
            Vector3 shot = aimRotation * (Vector3)BowMotion.AimDirection(shape);
            Vector3 bowUp = aimRotation * (Vector3)shape.BowUp;
            Quaternion rotation = Quaternion.LookRotation(shot, bowUp) * frame.Rig.RestRotationOf(bone);

            return BoneTarget.Place(nock, rotation, _track.Weight);
        }
    }
}
