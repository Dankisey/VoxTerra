using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    /// <summary>Поза действия и дыхание пасти от локального покоя; корпус уносит их с собой.</summary>
    public sealed class CreatureActionLayer : IPoseLayer
    {
        private const float FULL_TURN = 2f * math.PI;
        private const float HALF = 0.5f;
        private const float FULL_WEIGHT = 1f;
        private const float SHUT_JAW_DEGREES = 0f;

        private readonly CreatureBody _body;

        public CreatureActionLayer(CreatureBody body)
        {
            _body = body;
        }

        public PoseLayerKind Kind => PoseLayerKind.Strike;

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (_body.HasJaw == false)
                return false;

            CreatureActionPose pose = _body.ActionPose;
            float degrees;

            switch (bone)
            {
                case CreatureBone.Chest:
                    degrees = pose.ChestPitchDegrees;

                    break;

                case CreatureBone.Neck:
                    degrees = pose.NeckPitchDegrees;

                    break;

                case CreatureBone.Head:
                    degrees = pose.HeadPitchDegrees;

                    break;

                case CreatureBone.Jaw:
                    degrees = math.max(pose.JawOpenDegrees, SHUT_JAW_DEGREES) + BreathingJawDegrees();

                    break;

                default:
                    return false;
            }

            Quaternion turn = Quaternion.AngleAxis(degrees, Vector3.right);
            Quaternion rest = frame.Rig.RestRotationOf(bone);
            Quaternion localTurn = Quaternion.Inverse(rest) * turn * rest;
            Quaternion rotation = frame.Rig.RestLocalRotationOf(bone) * localTurn;
            target = BoneTarget.TurnInParent(rotation, BoneTarget.FULL_WEIGHT);

            return true;
        }

        private float BreathingJawDegrees()
        {
            CreatureSpecies species = _body.Species;
            float cycle = FULL_TURN * _body.BreathSeconds / species.BreathSeconds;
            float inhaleShare = HALF - HALF * math.cos(cycle);
            float idleWeight = species.Idle.IsEnabled ? _body.Idle.Weight : FULL_WEIGHT;

            return species.JawBreathDegrees * inhaleShare * idleWeight;
        }
    }
}
