using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Корпус коротко отклоняется от попадания — добавкой поверх любой позы под ним.</summary>
    public sealed class DamageLeanLayer : IPoseLayer
    {
        private readonly CharacterHitReaction _hitReaction;

        private bool _isLeaning;
        private Quaternion _spineTurn = Quaternion.identity;
        private Quaternion _chestTurn = Quaternion.identity;

        public DamageLeanLayer(CharacterHitReaction hitReaction)
        {
            _hitReaction = hitReaction;
        }

        public PoseLayerKind Kind => PoseLayerKind.DamageLean;

        /// <remarks>Ось — поперёк направления удара; удар сверху оси не даёт, и корпус клонится вбок.</remarks>
        public void Advance(float now)
        {
            _isLeaning = _hitReaction.TryGetLean(now, out Vector3 direction, out float leanDegrees);

            if (_isLeaning == false)
                return;

            Vector3 axis = Vector3.Cross(Vector3.up, direction);

            if (axis.sqrMagnitude <= Mathf.Epsilon)
                axis = Vector3.right;

            _spineTurn = Quaternion.AngleAxis(leanDegrees * TorsoTurn.SPINE_SHARE, axis.normalized);
            _chestTurn = Quaternion.AngleAxis(leanDegrees * TorsoTurn.CHEST_SHARE, axis.normalized);
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (_isLeaning == false)
                return false;

            switch (bone)
            {
                case CreatureBone.Spine:
                    target = BoneTarget.AddTurn(_spineTurn);

                    return true;

                case CreatureBone.Chest:
                    target = BoneTarget.AddTurn(_chestTurn);

                    return true;

                default:
                    return false;
            }
        }
    }
}
