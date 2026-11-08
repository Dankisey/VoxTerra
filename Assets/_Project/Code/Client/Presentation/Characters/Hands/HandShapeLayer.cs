using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Hands
{
    // Curls finger bones around the palm's forward axis. Palm axes are the rig axes the hand part was authored in.
    public sealed class HandShapeLayer : IPoseLayer
    {
        private const float LEFT_CURL_SIGN = 1f;
        private const float RIGHT_CURL_SIGN = -1f;
        private const int THUMB = 0;
        private const int INDEX = 1;
        private const int MIDDLE = 2;
        private const int PROXIMAL = 0;

        private readonly CreatureBone[][] _leftFingers =
        {
            new[] { CreatureBone.LeftThumbProximal, CreatureBone.LeftThumbDistal },
            new[] { CreatureBone.LeftIndexProximal, CreatureBone.LeftIndexIntermediate, CreatureBone.LeftIndexDistal },
            new[] { CreatureBone.LeftMiddleProximal, CreatureBone.LeftMiddleIntermediate, CreatureBone.LeftMiddleDistal },
            new[] { CreatureBone.LeftLittleProximal, CreatureBone.LeftLittleIntermediate, CreatureBone.LeftLittleDistal }
        };

        private readonly CreatureBone[][] _rightFingers =
        {
            new[] { CreatureBone.RightThumbProximal, CreatureBone.RightThumbDistal },
            new[] { CreatureBone.RightIndexProximal, CreatureBone.RightIndexIntermediate, CreatureBone.RightIndexDistal },
            new[] { CreatureBone.RightMiddleProximal, CreatureBone.RightMiddleIntermediate, CreatureBone.RightMiddleDistal },
            new[] { CreatureBone.RightLittleProximal, CreatureBone.RightLittleIntermediate, CreatureBone.RightLittleDistal }
        };

        private readonly HandShapeMotion _motion;

        public HandShapeLayer(HandShapeMotion motion)
        {
            _motion = motion;
        }

        public PoseLayerKind Kind => PoseLayerKind.HandShape;

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool isLeft = TryFindJoint(_leftFingers, bone, out int finger, out int phalanx);

            if (isLeft == false && TryFindJoint(_rightFingers, bone, out finger, out phalanx) == false)
                return false;

            CreatureBone handBone = isLeft ? CreatureBone.LeftHand : CreatureBone.RightHand;
            Transform hand = frame.Rig.BoneOf(handBone);

            if (hand == null)
                return false;

            Quaternion palm = hand.rotation * Quaternion.Inverse(frame.Rig.RestRotationOf(handBone));
            float curlSign = isLeft ? LEFT_CURL_SIGN : RIGHT_CURL_SIGN;
            HandShapeBlend blend = isLeft ? _motion.Left : _motion.Right;
            Quaternion turn = finger == THUMB
                ? ThumbTurnOf(phalanx, palm, curlSign, blend.Thumb, OwnThumbTurnOf(isLeft, palm, frame.Rig))
                : FingerTurnOf(finger, phalanx, palm, curlSign, blend);
            target = new BoneTarget(Vector3.zero, false, turn, true, BoneTarget.FULL_WEIGHT, true);

            return true;
        }

        private Quaternion FingerTurnOf(int finger, int phalanx, Quaternion palm, float curlSign, HandShapeBlend blend)
        {
            Vector3 curls = finger == INDEX ? blend.Index : finger == MIDDLE ? blend.Middle : blend.Little;

            return Quaternion.AngleAxis(curlSign * curls[phalanx], palm * Vector3.forward);
        }

        private Quaternion ThumbTurnOf(int phalanx, Quaternion palm, float curlSign, Vector3 thumb, Quaternion ownTurn)
        {
            Quaternion shapeTurn = palm
                * Quaternion.Euler(0f, 0f, curlSign * thumb.y)
                * Quaternion.Euler(-thumb.x, 0f, 0f)
                * Quaternion.Inverse(palm);
            Quaternion rootTurn = shapeTurn * ownTurn;

            if (phalanx == PROXIMAL)
                return rootTurn;

            Vector3 tipAxis = rootTurn * (palm * Vector3.forward);

            return Quaternion.AngleAxis(curlSign * thumb.z, tipAxis);
        }

        // The hand part's own thumb turn is in the thumb root's axes, before the shape turns it; returned as a turn in world axes.
        private Quaternion OwnThumbTurnOf(bool isLeft, Quaternion palm, CreatureRigView rig)
        {
            Quaternion ownTurn = rig.Hands.ThumbTurnOf(isLeft);
            bool hasOwnTurn = ownTurn != Quaternion.identity;

            if (hasOwnTurn == false)
                return Quaternion.identity;

            CreatureBone thumbRoot = isLeft ? CreatureBone.LeftThumbProximal : CreatureBone.RightThumbProximal;
            Quaternion restAxes = palm * rig.RestRotationOf(thumbRoot);

            return restAxes * ownTurn * Quaternion.Inverse(restAxes);
        }

        private bool TryFindJoint(CreatureBone[][] fingers, CreatureBone bone, out int finger, out int phalanx)
        {
            for (finger = 0; finger < fingers.Length; finger++)
            {
                for (phalanx = 0; phalanx < fingers[finger].Length; phalanx++)
                {
                    if (fingers[finger][phalanx] == bone)
                        return true;
                }
            }

            finger = 0;
            phalanx = 0;

            return false;
        }
    }
}
