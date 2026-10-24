using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    public readonly struct HumanRestSizes
    {
        public readonly float TorsoLength;

        public readonly float AnkleHeight;

        public readonly Vector3 HipsPosition;

        public readonly Vector3 ShoulderPosition;

        public readonly float ArmLength;

        internal HumanRestSizes(float torsoLength, float ankleHeight, Vector3 hipsPosition, Vector3 shoulderPosition, float armLength)
        {
            TorsoLength = torsoLength;
            AnkleHeight = ankleHeight;
            HipsPosition = hipsPosition;
            ShoulderPosition = shoulderPosition;
            ArmLength = armLength;
        }
    }
    }
