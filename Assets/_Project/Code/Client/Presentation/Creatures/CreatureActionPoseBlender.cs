using System;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    public sealed class CreatureActionPoseBlender
    {
        private readonly FootMotionMath _footMotionMath;
        public CreatureActionPoseBlender(FootMotionMath footMotionMathDependency)
        {
            _footMotionMath = footMotionMathDependency;
        }

        public CreatureActionPose Lerp(CreatureActionPose from, CreatureActionPose to, float share)
        {
            return new CreatureActionPose(
                math.lerp(from.BodyForward, to.BodyForward, share),
                math.lerp(from.ChestPitchDegrees, to.ChestPitchDegrees, share),
                math.lerp(from.NeckPitchDegrees, to.NeckPitchDegrees, share),
                math.lerp(from.HeadPitchDegrees, to.HeadPitchDegrees, share),
                math.lerp(from.JawOpenDegrees, to.JawOpenDegrees, share)
            );
        }

        public CreatureActionPose Smoothed(CreatureActionPose current, CreatureActionPose wanted, float deltaTime, float timeConstant)
        {
            return new CreatureActionPose(
                _footMotionMath.SmoothedScalar(current.BodyForward, wanted.BodyForward, deltaTime, timeConstant),
                _footMotionMath.SmoothedScalar(current.ChestPitchDegrees, wanted.ChestPitchDegrees, deltaTime, timeConstant),
                _footMotionMath.SmoothedScalar(current.NeckPitchDegrees, wanted.NeckPitchDegrees, deltaTime, timeConstant),
                _footMotionMath.SmoothedScalar(current.HeadPitchDegrees, wanted.HeadPitchDegrees, deltaTime, timeConstant),
                _footMotionMath.SmoothedScalar(current.JawOpenDegrees, wanted.JawOpenDegrees, deltaTime, timeConstant)
            );
        }
    }
}
