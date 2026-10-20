using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Стартовая дорожка тела в чужой руке и в полёте броска: вис за шкирку и кувырок, руки и ноги молотят воздух.</summary>
    /// <remarks>
    /// Две циклические фазы на часах размахов: вис и кувырок; поворот всего тела и точку поворота даёт сама поза.
    /// Таз — от точки поворота, кисти — от плеч, стопы — от таза в долях ноги, как у плавания: так конечности едут
    /// вместе с переворачивающимся телом. Мультяшность — в частоте: ноги бегут по воздуху, руки крутят мельницу.
    /// </remarks>
    public static class GoblinCarriedTrack
    {
        private const float PANIC_KICKS = 2f;
        private const float HALF_CYCLE = 0.5f;
        private const float QUARTER_CYCLE = 0.25f;
        private const float ANKLE_BACK = 0.08f;
        private const float HANG_TOE_DOWN = 35f;

        // Вис: тело прямое, голова задрана к схватившему, руки молотят у плеч, ноги бегут по воздуху.
        private const float HANG_HEAD_LEAN = -25f;
        private const float HEAD_SHAKE_DEGREES = 15f;
        private static readonly Vector3 _hangHand = new Vector3(0.25f, 0.15f, 0.2f);
        private static readonly Vector3 _hangHandCircle = new Vector3(0.12f, 0.18f, 0.12f);
        private static readonly Vector3 _hangLegAxis = new Vector3(0f, -1f, 0f);
        private static readonly Vector3 _hangFoot = new Vector3(1f, 0.95f, 0f);
        private static readonly Vector3 _hangKick = new Vector3(0f, 0f, 0.35f);

        // Кувырок: сжался в комок — колени к груди, корпус и голова согнуты, руки раскинуты и крутятся.
        private const float TUMBLE_HIPS_LEAN = 25f;
        private const float TUMBLE_TORSO_LEAN = 20f;
        private const float TUMBLE_HEAD_LEAN = 25f;
        private static readonly Vector3 _tumbleHand = new Vector3(0.4f, 0.05f, 0.1f);
        private static readonly Vector3 _tumbleHandCircle = new Vector3(0.08f, 0.12f, 0.08f);
        private static readonly Vector3 _tumbleLegAxis = new Vector3(0f, -0.6f, 0.4f);
        private static readonly Vector3 _tumbleFoot = new Vector3(1f, 0.55f, 0f);
        private static readonly Vector3 _tumbleKick = new Vector3(0f, 0f, 0.12f);

        public static PoseTrack Create()
        {
            PoseTrackPhase hang = PoseTrackPhase.Create(
                    "Hang",
                    Hips(0f),
                    Torso(0f),
                    Head(HANG_HEAD_LEAN).WithAngleCycles(PoseAngleCycle.Create(PoseAngleChannel.Twist, HEAD_SHAKE_DEGREES).WithFrequency(PANIC_KICKS)),
                    Hand(PosePart.LeftHand, _hangHand, _hangHandCircle, 0f),
                    Hand(PosePart.RightHand, _hangHand, _hangHandCircle, HALF_CYCLE),
                    Foot(PosePart.LeftFoot, _hangFoot, _hangLegAxis, _hangKick, HANG_TOE_DOWN, 0f),
                    Foot(PosePart.RightFoot, _hangFoot, _hangLegAxis, _hangKick, HANG_TOE_DOWN, HALF_CYCLE)
                )
                .WithCycle();
            PoseTrackPhase tumble = PoseTrackPhase.Create(
                    "Tumble",
                    Hips(TUMBLE_HIPS_LEAN),
                    Torso(TUMBLE_TORSO_LEAN),
                    Head(TUMBLE_HEAD_LEAN),
                    Hand(PosePart.LeftHand, _tumbleHand, _tumbleHandCircle, 0f),
                    Hand(PosePart.RightHand, _tumbleHand, _tumbleHandCircle, QUARTER_CYCLE),
                    Foot(PosePart.LeftFoot, _tumbleFoot, _tumbleLegAxis, _tumbleKick, 0f, 0f),
                    Foot(PosePart.RightFoot, _tumbleFoot, _tumbleLegAxis, _tumbleKick, 0f, HALF_CYCLE)
                )
                .WithCycle();

            return PoseTrack.Create(hang, tumble);
        }

        /// <summary>Таз в покое относительно точки поворота тела: переворачивается вместе с ним.</summary>
        private static PosePartMotion Hips(float lean)
        {
            return PosePartMotion.Still(PosePart.Hips, PosePartKey.At(Vector3.zero).WithLean(lean))
                .FromAnchor(PoseAnchor.BodyPivot, PosePointFrame.Body);
        }

        private static PosePartMotion Torso(float lean)
        {
            return PosePartMotion.Still(PosePart.Torso, PosePartKey.At(Vector3.zero).WithLean(lean));
        }

        /// <summary>Наклон головы в осях тела: минус — подбородок вверх.</summary>
        private static PosePartMotion Head(float lean)
        {
            return PosePartMotion.Still(PosePart.Head, PosePartKey.At(Vector3.zero).WithLean(lean));
        }

        /// <summary>Кисть от своего плеча в осях тела: левая зеркальна правой; крутит круг перед плечом.</summary>
        private static PosePartMotion Hand(PosePart hand, Vector3 rightOffset, Vector3 circle, float offset)
        {
            float side = hand == PosePart.LeftHand ? -1f : 1f;
            Vector3 point = new Vector3(rightOffset.x * side, rightOffset.y, rightOffset.z);
            PosePointCycle across = PosePointCycle.Create(new Vector3(circle.x * side, 0f, circle.z)).WithFrequency(PANIC_KICKS).WithOffset(offset);
            PosePointCycle up = PosePointCycle.Create(new Vector3(0f, circle.y, 0f))
                .WithWave(PoseCycleWave.Cosine)
                .WithFrequency(PANIC_KICKS)
                .WithOffset(offset);

            return PosePartMotion.Still(hand, PosePartKey.At(point))
                .FromAnchor(PoseAnchor.Shoulder, PosePointFrame.Body)
                .WithReach(PoseReachMode.AfterBlend)
                .WithPointCycles(across, up);
        }

        /// <summary>Стопа от таза в долях ноги, как у плавания: X — в полуширинах таза, Y — вдоль оси ноги; бег по воздуху.</summary>
        private static PosePartMotion Foot(PosePart foot, Vector3 rightPoint, Vector3 legAxis, Vector3 kick, float toeDown, float offset)
        {
            float side = foot == PosePart.LeftFoot ? -1f : 1f;
            Vector3 point = new Vector3(rightPoint.x * side, rightPoint.y, rightPoint.z);

            return PosePartMotion.Still(foot, PosePartKey.At(point).WithLean(toeDown))
                .FromAnchor(PoseAnchor.Hips, PosePointFrame.PlacedHips)
                .WithLegScale(legAxis)
                .WithReach(PoseReachMode.Target)
                .WithAnklePivot(ANKLE_BACK)
                .WithPointCycles(PosePointCycle.Create(kick).WithFrequency(PANIC_KICKS).WithOffset(offset));
        }
    }
}
