using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class PartTurn
    {
        public const float WHOLE = 1f;

        public Quaternion Of(in PosePartSample sample, float share)
        {
            if (sample.IsPosed == false)
                return Quaternion.identity;

            quaternion twist = quaternion.RotateY(math.radians(sample.TwistDegrees) * share);
            quaternion lean = quaternion.RotateX(math.radians(sample.LeanDegrees) * share);
            quaternion roll = quaternion.RotateZ(math.radians(sample.RollDegrees) * share);

            return math.mul(twist, math.mul(lean, roll));
        }

        public Quaternion InBody(in PoseFrame frame, Quaternion turn, CreatureBone bone)
        {
            return frame.RigTransform.rotation * turn * frame.Rig.RestRotationOf(bone);
        }
    }
}
