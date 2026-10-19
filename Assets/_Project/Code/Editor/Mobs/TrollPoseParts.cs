using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Общие точки и части дорожек тролля: стойка с дубиной на плече и сборка движений частей.</summary>
    /// <remarks>
    /// Точки в обычном росте и в осях тела от ступней: X вправо, Y вверх, Z вперёд; арматура тролля увеличивает их сама.
    /// Тролль гнётся в тазу при прямой спине: цельный торс — жёсткий меш от таза до груди.
    /// </remarks>
    public static class TrollPoseParts
    {
        public static readonly Vector3 HipsRest = new Vector3(0f, 0.375f, 0f);

        /// <summary>Стойка: кулак перед грудью, дубина через правое плечо назад — из каталога моделей оружия.</summary>
        public static readonly Vector3 GuardHand = new Vector3(0.55f, 1.3f, 0.55f);
        public static readonly Vector3 GuardClub = new Vector3(0.14f, 0.42f, -0.9f);
        public static readonly Vector3 FreeHandRest = new Vector3(-0.85f, 0.56f, 0f);

        public static PosePartKey Lean(float degrees)
        {
            return PosePartKey.At(Vector3.zero).WithLean(degrees);
        }

        public static PosePartMotion Paced(PosePartMotion motion, PoseProgress progress)
        {
            return motion.WithPointProgress(progress).WithAngleProgress(progress);
        }

        public static PosePartMotion Hips(Vector3 from, Vector3 to, float fromLean, float toLean)
        {
            return Hips(PosePartKey.At(from).WithLean(fromLean), PosePartKey.At(to).WithLean(toLean));
        }

        public static PosePartMotion Hips(PosePartKey from, PosePartKey to)
        {
            return PosePartMotion.Between(PosePart.Hips, from, to);
        }

        /// <summary>Наклон и скрутка корпуса от таза; точка корпуса не двигается.</summary>
        public static PosePartMotion Torso(PosePartKey from, PosePartKey to)
        {
            return PosePartMotion.Between(PosePart.Torso, from, to);
        }

        /// <summary>Голова следит за взглядом, ключи лишь добавляют наклон.</summary>
        public static PosePartMotion Head(float fromLean, float toLean)
        {
            return PosePartMotion.Between(PosePart.Head, Lean(fromLean), Lean(toLean)).WithSpace(PoseSpace.Look);
        }

        public static PosePartMotion FreeHand(Vector3 from, Vector3 to, Vector3 arc)
        {
            return PosePartMotion.Between(PosePart.FreeHand, PosePartKey.At(from), PosePartKey.At(to)).WithArc(arc);
        }

        public static PosePartMotion Club(Vector3 fromHand, Vector3 fromClub, Vector3 toHand, Vector3 toClub, Vector3 handArc, Vector3 tipArc)
        {
            return PosePartMotion.Between(
                    PosePart.WeaponHand,
                    PosePartKey.At(fromHand).WithWeapon(fromClub.normalized, 0f),
                    PosePartKey.At(toHand).WithWeapon(toClub.normalized, 0f)
                )
                .WithArc(handArc)
                .WithTipArc(tipArc);
        }

        /// <summary>Стопа смещением от своего места в обычной стойке: ноль — стоит, где стояла.</summary>
        public static PosePartMotion Foot(PosePart foot, Vector3 from, Vector3 to)
        {
            return Foot(foot, PosePartKey.At(from), PosePartKey.At(to));
        }

        /// <summary>Стопа с наклоном: плюс — носок вниз, пятка вверх.</summary>
        public static PosePartMotion Foot(PosePart foot, PosePartKey from, PosePartKey to)
        {
            return PosePartMotion.Between(foot, from, to).WithSpace(PoseSpace.StanceFoot);
        }
    }
}
