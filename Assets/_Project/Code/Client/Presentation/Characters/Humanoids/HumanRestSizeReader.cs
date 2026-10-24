using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    public sealed class HumanRestSizeReader
    {
        public const float NO_LENGTH = 0f;
        public HumanRestSizes Of(CreatureRigView rig)
        {
            Vector3 hips = rig.RestPositionOf(CreatureBone.Hips);
            Vector3 shoulder = rig.RestPositionOf(CreatureBone.LeftUpperArm);
            float ankleHeight = rig.RestPositionOf(CreatureBone.LeftFoot).y;
            float torsoLength = LengthBetween(rig, CreatureBone.Hips, CreatureBone.UpperChest);
            float armLength = LengthBetween(rig, CreatureBone.LeftUpperArm, CreatureBone.LeftHand);
            return new HumanRestSizes(torsoLength, ankleHeight, hips, shoulder, armLength);
        }

        private float LengthBetween(CreatureRigView rig, CreatureBone from, CreatureBone to)
        {
            bool hasBoth = rig.BoneOf(from) != null && rig.BoneOf(to) != null;
            return hasBoth ? Vector3.Distance(rig.RestPositionOf(from), rig.RestPositionOf(to)) : NO_LENGTH;
        }
    }
}
