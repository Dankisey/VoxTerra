using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    public sealed class GoblinCarriedTrack
    {
        private const float PANIC_KICKS = 2f;
        private const float HALF_CYCLE = 0.5f;
        private const float QUARTER_CYCLE = 0.25f;
        private const float ANKLE_BACK = 0.08f;
        private const float HANG_TOE_DOWN = 35f;

        private const float HANG_HEAD_LEAN = -25f;
        private const float HEAD_SHAKE_DEGREES = 15f;
        private readonly Vector3 _hangHand = new Vector3(0.25f, 0.15f, 0.2f);
        private readonly Vector3 _hangHandCircle = new Vector3(0.12f, 0.18f, 0.12f);
        private readonly Vector3 _hangLegAxis = new Vector3(0f, -1f, 0f);
        private readonly Vector3 _hangFoot = new Vector3(1f, 0.95f, 0f);
        private readonly Vector3 _hangKick = new Vector3(0f, 0f, 0.35f);

        private const float TUMBLE_HIPS_LEAN = 25f;
        private const float TUMBLE_TORSO_LEAN = 20f;
        private const float TUMBLE_HEAD_LEAN = 25f;
        private readonly Vector3 _tumbleHand = new Vector3(0.4f, 0.05f, 0.1f);
        private readonly Vector3 _tumbleHandCircle = new Vector3(0.08f, 0.12f, 0.08f);
        private readonly Vector3 _tumbleLegAxis = new Vector3(0f, -0.6f, 0.4f);
        private readonly Vector3 _tumbleFoot = new Vector3(1f, 0.55f, 0f);
        private readonly Vector3 _tumbleKick = new Vector3(0f, 0f, 0.12f);
        private readonly PoseTrackFactory _poseTrackFactory = new PoseTrackFactory();
        public PoseTrack Create()
        {
            PoseTrackPhase hang = new PoseTrackPhase(
                    "Hang",
                    Hips(0f),
                    Torso(0f),
                    Head(HANG_HEAD_LEAN).WithAngleCycles(new PoseAngleCycle(PoseAngleChannel.Twist, HEAD_SHAKE_DEGREES).WithFrequency(PANIC_KICKS)),
                    Hand(PosePart.LeftHand, _hangHand, _hangHandCircle, 0f),
                    Hand(PosePart.RightHand, _hangHand, _hangHandCircle, HALF_CYCLE),
                    Foot(PosePart.LeftFoot, _hangFoot, _hangLegAxis, _hangKick, HANG_TOE_DOWN, 0f),
                    Foot(PosePart.RightFoot, _hangFoot, _hangLegAxis, _hangKick, HANG_TOE_DOWN, HALF_CYCLE)
                )
                .WithCycle();
            PoseTrackPhase tumble = new PoseTrackPhase(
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

            return _poseTrackFactory.Create(hang, tumble);
        }

        private PosePartMotion Hips(float lean)
        {
            return new PosePartMotion(PosePart.Hips, new PosePartKey(Vector3.zero).WithLean(lean))
                .FromAnchor(PoseAnchor.BodyPivot, PosePointFrame.Body);
        }

        private PosePartMotion Torso(float lean)
        {
            return new PosePartMotion(PosePart.Torso, new PosePartKey(Vector3.zero).WithLean(lean));
        }

        private PosePartMotion Head(float lean)
        {
            return new PosePartMotion(PosePart.Head, new PosePartKey(Vector3.zero).WithLean(lean));
        }

        private PosePartMotion Hand(PosePart hand, Vector3 rightOffset, Vector3 circle, float offset)
        {
            float side = hand == PosePart.LeftHand ? -1f : 1f;
            Vector3 point = new Vector3(rightOffset.x * side, rightOffset.y, rightOffset.z);
            PosePointCycle across = new PosePointCycle(new Vector3(circle.x * side, 0f, circle.z)).WithFrequency(PANIC_KICKS).WithOffset(offset);
            PosePointCycle up = new PosePointCycle(new Vector3(0f, circle.y, 0f))
                .WithWave(PoseCycleWave.Cosine)
                .WithFrequency(PANIC_KICKS)
                .WithOffset(offset);

            return new PosePartMotion(hand, new PosePartKey(point))
                .FromAnchor(PoseAnchor.Shoulder, PosePointFrame.Body)
                .WithReach(PoseReachMode.AfterBlend)
                .WithPointCycles(across, up);
        }

        private PosePartMotion Foot(PosePart foot, Vector3 rightPoint, Vector3 legAxis, Vector3 kick, float toeDown, float offset)
        {
            float side = foot == PosePart.LeftFoot ? -1f : 1f;
            Vector3 point = new Vector3(rightPoint.x * side, rightPoint.y, rightPoint.z);

            return new PosePartMotion(foot, new PosePartKey(point).WithLean(toeDown))
                .FromAnchor(PoseAnchor.Hips, PosePointFrame.PlacedHips)
                .WithLegScale(legAxis)
                .WithReach(PoseReachMode.Target)
                .WithAnklePivot(ANKLE_BACK)
                .WithPointCycles(new PosePointCycle(kick).WithFrequency(PANIC_KICKS).WithOffset(offset));
        }
    }
}
