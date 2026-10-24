using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public readonly struct CharacterProportions
    {
        public readonly float Scale;

        public readonly float AnkleHeight;

        public readonly float HipHeight;

        public readonly float ShoulderHeight;

        public readonly float ShoulderHalfWidth;

        public readonly float LegReach;

        public readonly float ArmReach;

        public readonly float HandClearance;

        public readonly float FootClearance;

        public readonly float StanceHalfWidth;

        public readonly float MinFootSeparation;
        public readonly float MaxFootSideways;

        public CharacterProportions(
            float scale,
            float ankleHeight,
            float hipHeight,
            float shoulderHeight,
            float shoulderHalfWidth,
            float legReach,
            float armReach,
            float handClearance,
            float footClearance,
            float stanceHalfWidth,
            float minFootSeparation,
            float maxFootSideways
        )
        {
            Scale = scale;
            AnkleHeight = ankleHeight;
            HipHeight = hipHeight;
            ShoulderHeight = shoulderHeight;
            ShoulderHalfWidth = shoulderHalfWidth;
            LegReach = legReach;
            ArmReach = armReach;
            HandClearance = handClearance;
            FootClearance = footClearance;
            StanceHalfWidth = stanceHalfWidth;
            MinFootSeparation = minFootSeparation;
            MaxFootSideways = maxFootSideways;
        }

        public float LegDrop => math.max(HipHeight - AnkleHeight, 0f);
    }
    }
