using System;
using _Project.Code.Shared.Characters;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class FootPairTargets
    {
        public const int FIRST_PAIR = 0;
        private const int LEGS_PER_PAIR = 2;
        public int PairCountOf(GaitSet gaits)
        {
            if (gaits == null || gaits.Count == 0)
                throw new ArgumentException("Gait set has no gaits.", nameof(gaits));
            int legCount = gaits[0].Phases.Count;
            bool isPaired = legCount > 0 && legCount % LEGS_PER_PAIR == 0;
            if (isPaired == false)
                throw new ArgumentException("Leg count in gait '" + gaits[0].Name + "': " + legCount + ", but the stepper requires pairs.", nameof(gaits));
            for (int index = 1; index < gaits.Count; index++)
            {
                if (gaits[index].Phases.Count != legCount)
                    throw new ArgumentException("Gaits '" + gaits[0].Name + "' and '" + gaits[index].Name + "' have different leg counts.", nameof(gaits));
            }

            return legCount / LEGS_PER_PAIR;
        }

        public int TimingPairOf(LegPairLayout[] pairs)
        {
            int shortest = FIRST_PAIR;
            for (int pair = 1; pair < pairs.Length; pair++)
            {
                if (pairs[pair].Body.LegReach < pairs[shortest].Body.LegReach)
                    shortest = pair;
            }

            return shortest;
        }

        public float3 AirTargetOf(
            float3 hip,
            quaternion rotation,
            float sideOffset,
            float forwardOffset,
            in CharacterProportions body,
            CharacterAnimationSettings settings
        )
        {
            float3 target = hip + math.mul(rotation, new float3(sideOffset, 0f, forwardOffset));
            target.y = hip.y - body.LegDrop * settings.Legs.AirTuckShare;
            return target;
        }
    }
}
