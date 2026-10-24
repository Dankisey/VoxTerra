using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    public sealed class HeldBodyReach
    {
        public const float NONE = 0f;
        public const float WHOLE = 1f;
        public Vector3 ScruffOf(Vector3 feet, Quaternion holderRotation, float bodyScale, CharacterCarriedPoseSettings settings)
        {
            return feet - holderRotation * HandToFeetOf(bodyScale, settings);
        }

        public float ReachShareOf(in HeldBodyComponent held, uint actionStartTick, uint tick, float alpha)
        {
            float ticksSinceGrab = (int)(tick - held.GrabbedAtTick) + alpha;
            if (ticksSinceGrab < 0f)
            {
                int reachTicks = math.max(1, (int)(held.GrabbedAtTick - actionStartTick));
                return math.smoothstep(NONE, WHOLE, WHOLE + ticksSinceGrab / reachTicks);
            }

            return WHOLE - math.smoothstep(NONE, WHOLE, ticksSinceGrab / math.max(1, held.LiftTicks));
        }

        public Vector3 HandToFeetOf(float bodyScale, CharacterCarriedPoseSettings settings)
        {
            return new Vector3(0f, -settings.HangPivotHeight, settings.HangAhead) * bodyScale;
        }
    }
}
