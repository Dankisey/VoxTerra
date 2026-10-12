using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Движение одной части за фазу: от ключа к ключу по дуге.</summary>
    /// <remarks>
    /// Дуга — смещение контрольной точки, а не третий ключ: прямая между ключами давала тычок вместо реза и
    /// проводила кисть сквозь грудь. Кончик оружия ведётся своей дугой, и направление оружия выводится из неё:
    /// интерполяция углов уводила клинок сквозь голову. Кончик с той же дугой, что у кисти, поворачивает
    /// оружие прямой смесью направлений.
    /// </remarks>
    [Serializable]
    public sealed class PosePartMotion
    {
        [Tooltip("Which part of the body this moves.")]
        [SerializeField] private PosePart _part;

        [Tooltip("What the point of each key is measured from: the body, or a place the code finds, like the ground under the point.")]
        [SerializeField] private PoseSpace _space;

        [Tooltip("Key the phase starts from.")]
        [SerializeField] private PosePartKey _from = new PosePartKey();

        [Tooltip("Key the phase ends at.")]
        [SerializeField] private PosePartKey _to = new PosePartKey();

        [Tooltip("How far the point bows away from the straight line between the two keys, in meters. This is what makes a cut an arc rather than a slide.")]
        [SerializeField] private Vector3 _arc;

        [Tooltip("How far the tip of the held weapon bows away from its straight line, in meters. The same value as the arc of the hand turns the weapon evenly from one direction to the other.")]
        [SerializeField] private Vector3 _tipArc;

        [Tooltip("Keep the hand or the foot within the natural length of its limb. Leave off where the pose stretches the limb on purpose.")]
        [SerializeField] private bool _hasReachLimit;

        [Tooltip("Keep the heading the walker gave this foot and measure its reach from the walker's hip. Used by kicks: the other foot still stands on the walker.")]
        [SerializeField] private bool _keepsWalkerStance;

        public PosePart Part => _part;

        public PoseSpace Space => _space;

        public PosePartKey From => _from;

        public PosePartKey To => _to;

        /// <remarks>Кривая квадратичная, поэтому сама середина отходит от прямой на половину смещения.</remarks>
        public Vector3 Arc => _arc;

        public Vector3 TipArc => _tipArc;

        public bool HasReachLimit => _hasReachLimit;

        public bool KeepsWalkerStance => _keepsWalkerStance;

        public static PosePartMotion Between(PosePart part, PosePartKey from, PosePartKey to)
        {
            return new PosePartMotion { _part = part, _from = from, _to = to };
        }

        /// <summary>Часть стоит в одном ключе всю фазу.</summary>
        public static PosePartMotion Still(PosePart part, PosePartKey key)
        {
            return Between(part, key, key);
        }

        public PosePartMotion WithSpace(PoseSpace space)
        {
            _space = space;

            return this;
        }

        public PosePartMotion WithArc(Vector3 arc)
        {
            _arc = arc;

            return this;
        }

        public PosePartMotion WithTipArc(Vector3 tipArc)
        {
            _tipArc = tipArc;

            return this;
        }

        public PosePartMotion WithReachLimit()
        {
            _hasReachLimit = true;

            return this;
        }

        public PosePartMotion WithWalkerStance()
        {
            _keepsWalkerStance = true;

            return this;
        }
    }
}
