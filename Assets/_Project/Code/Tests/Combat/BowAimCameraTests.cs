using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Shared.Combat;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Камера прицела лука: подходит к плечу, пока тетива натянута, и возвращается после выпуска.</summary>
    [TestFixture]
    public sealed class BowAimCameraTests
    {
        private const float TOLERANCE = 0.0001f;
        private const float AIM_DISTANCE = 1.5f;
        private const int TRANSITION_TICKS = 6;

        private static readonly float3 _aimShoulder = new float3(0.8f, 0.35f, 0f);

        [TestCase(CombatActionPhase.Draw, true)]
        [TestCase(CombatActionPhase.Hold, true)]
        [TestCase(CombatActionPhase.Release, false)]
        [TestCase(CombatActionPhase.Recovery, false)]
        public void BowDrawRule_AimsOnlyWhileTheStringIsPulledOrHeld(CombatActionPhase phase, bool isAiming)
        {
            CombatActionState action = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.Bow,
                PhaseIndex = (byte)phase
            };

            Assert.That(BowDrawRule.IsDrawn(action), Is.EqualTo(isAiming));
        }

        [Test]
        public void BowDrawRule_KatanaHoldIsNotABowAim()
        {
            CombatActionState action = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.Katana,
                PhaseIndex = (byte)CombatActionPhase.Hold
            };

            Assert.That(BowDrawRule.IsDrawn(action), Is.False);
        }

        /// <remarks>Камера прицела стоит метрами за глазами и у плеча, на любом зуме одинаково.</remarks>
        [TestCase(0f, 0f)]
        [TestCase(35f, -40f)]
        [TestCase(-120f, 30f)]
        public void PoseBehind_KeepsTheAimDistanceAndAnUnscaledShoulderOffset(float yawDegrees, float pitchDegrees)
        {
            CombatAimParams aim = CombatAimParams.Default;
            float3 feet = new float3(4f, 70f, -3f);
            float yaw = math.radians(yawDegrees);
            float pitch = math.radians(pitchDegrees);

            CombatCameraPose pose = CombatCameraMath.PoseBehind(feet, yaw, pitch, AIM_DISTANCE, _aimShoulder, aim);

            float3 shoulder = math.mul(quaternion.RotateY(yaw), _aimShoulder);
            float3 behind = pose.Position - (pose.Pivot + shoulder);
            Assert.That(math.length(behind), Is.EqualTo(AIM_DISTANCE).Within(TOLERANCE));
            Assert.That(math.dot(math.normalize(behind), pose.Forward), Is.EqualTo(-1f).Within(TOLERANCE));
            Assert.That(math.distance(pose.Pivot, CombatAimOrigin.EyeOf(feet, yaw, aim)), Is.LessThan(TOLERANCE));
        }

        [Test]
        public void DesiredPose_StillScalesTheShoulderWithTheZoom()
        {
            CombatAimParams aim = CombatAimParams.Default;
            float distance = CombatCameraMath.ZoomDistance(byte.MaxValue, aim.MinZoom, aim.MaxZoom);
            float3 scaledShoulder = (float3)aim.ShoulderOffset * CombatCameraMath.ShoulderScale(distance, aim.MinZoom);

            CombatCameraPose zoomed = CombatCameraMath.DesiredPose(float3.zero, 0f, 0f, byte.MaxValue, aim);
            CombatCameraPose behind = CombatCameraMath.PoseBehind(float3.zero, 0f, 0f, distance, scaledShoulder, aim);

            Assert.That(math.distance(zoomed.Position, behind.Position), Is.LessThan(TOLERANCE));
        }

        [Test]
        public void Transition_ReachesTheAimPoseInItsTicks_AndComesBackAfterRelease()
        {
            CameraModeTransition transition = new CameraModeTransition();
            const uint START = 100u;

            Assert.That(transition.WeightAt(false, 0u, START, 0f, TRANSITION_TICKS), Is.EqualTo(0f));

            float halfWay = transition.WeightAt(true, START, START + TRANSITION_TICKS / 2, 0f, TRANSITION_TICKS);
            float arrived = transition.WeightAt(true, START, START + TRANSITION_TICKS, 0f, TRANSITION_TICKS);
            Assert.That(halfWay, Is.EqualTo(0.5f).Within(TOLERANCE));
            Assert.That(arrived, Is.EqualTo(1f).Within(TOLERANCE));

            const uint RELEASED = START + 20u;
            float back = transition.WeightAt(false, RELEASED, RELEASED + TRANSITION_TICKS, 0f, TRANSITION_TICKS);
            Assert.That(back, Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <remarks>Выпуск посреди подхода к плечу начинает обратный путь с текущего веса: камера не прыгает.</remarks>
        [Test]
        public void Transition_ReleasedHalfWay_StartsBackFromTheCurrentWeight()
        {
            CameraModeTransition transition = new CameraModeTransition();
            const uint START = 100u;
            transition.WeightAt(false, 0u, START, 0f, TRANSITION_TICKS);
            float halfWay = transition.WeightAt(true, START, START + 3u, 0f, TRANSITION_TICKS);

            const uint RELEASED = START + 3u;
            float justAfterRelease = transition.WeightAt(false, RELEASED, RELEASED, 0f, TRANSITION_TICKS);

            Assert.That(justAfterRelease, Is.EqualTo(halfWay).Within(TOLERANCE));
        }
    }
}
