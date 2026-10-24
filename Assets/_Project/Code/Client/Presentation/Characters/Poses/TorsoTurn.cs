using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class TorsoTurn
    {
        public const float SPINE_SHARE = 0.5f;

        public const float CHEST_SHARE = 1f;

        public bool TryGetShare(CreatureBone bone, out float share)
        {
            switch (bone)
            {
                case CreatureBone.Spine:
                    share = SPINE_SHARE;

                    return true;

                case CreatureBone.Chest:
                    share = CHEST_SHARE;

                    return true;

                default:
                    share = 0f;

                    return false;
            }
        }

        public Quaternion RotationOf(CreatureRigView rig, CreatureBone bone, float bodyYaw, float leanDegrees, float twistDegrees, float share)
        {
            quaternion orientation = math.mul(
                quaternion.RotateY(bodyYaw + math.radians(twistDegrees) * share),
                quaternion.RotateX(math.radians(leanDegrees) * share)
            );

            return math.mul(orientation, rig.RestRotationOf(bone));
        }
    }
}
