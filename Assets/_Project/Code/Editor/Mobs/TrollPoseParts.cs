using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    public sealed class TrollPoseParts
    {
        public readonly Vector3 HipsRest = new Vector3(0f, 0.375f, 0f);

        public readonly Vector3 GuardHand = new Vector3(0.55f, 1.3f, 0.55f);
        public readonly Vector3 GuardClub = new Vector3(0.14f, 0.42f, -0.9f);
        public readonly Vector3 FreeHandRest = new Vector3(-0.85f, 0.56f, 0f);

        public PosePartKey Lean(float degrees)
        {
            return new PosePartKey(Vector3.zero).WithLean(degrees);
        }

        public PosePartMotion Paced(PosePartMotion motion, PoseProgress progress)
        {
            return motion.WithPointProgress(progress).WithAngleProgress(progress);
        }

        public PosePartMotion Hips(Vector3 from, Vector3 to, float fromLean, float toLean)
        {
            return Hips(new PosePartKey(from).WithLean(fromLean), new PosePartKey(to).WithLean(toLean));
        }

        public PosePartMotion Hips(PosePartKey from, PosePartKey to)
        {
            return new PosePartMotion(PosePart.Hips, from, to);
        }

        public PosePartMotion Torso(PosePartKey from, PosePartKey to)
        {
            return new PosePartMotion(PosePart.Torso, from, to);
        }

        public PosePartMotion Head(float fromLean, float toLean)
        {
            return new PosePartMotion(PosePart.Head, Lean(fromLean), Lean(toLean)).WithSpace(PoseSpace.Look);
        }

        public PosePartMotion FreeHand(Vector3 from, Vector3 to, Vector3 arc)
        {
            return new PosePartMotion(PosePart.FreeHand, new PosePartKey(from), new PosePartKey(to)).WithArc(arc);
        }

        public PosePartMotion Club(Vector3 fromHand, Vector3 fromClub, Vector3 toHand, Vector3 toClub, Vector3 handArc, Vector3 tipArc)
        {
            return new PosePartMotion(
                    PosePart.WeaponHand,
                new PosePartKey(fromHand).WithWeapon(fromClub.normalized, 0f),
                new PosePartKey(toHand).WithWeapon(toClub.normalized, 0f)
                )
                .WithArc(handArc)
                .WithTipArc(tipArc);
        }

        public PosePartMotion Foot(PosePart foot, Vector3 from, Vector3 to)
        {
            return Foot(foot, new PosePartKey(from), new PosePartKey(to));
        }

        public PosePartMotion Foot(PosePart foot, PosePartKey from, PosePartKey to)
        {
            return new PosePartMotion(foot, from, to).WithSpace(PoseSpace.StanceFoot);
        }
    }
}
