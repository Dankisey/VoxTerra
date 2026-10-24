using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class BowAimCameraTests
    {
        private const float TOLERANCE = 0.0001f;
        private const float AIM_DISTANCE = 1.5f;
        private const int TRANSITION_TICKS = 6;

        private readonly float3 _aimShoulder = new float3(0.8f, 0.35f, 0f);
        private readonly BowDrawRule _bowDrawRule;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatAimParamsCreator _combatAimParamsCreator;
        private readonly CombatCameraMath _combatCameraMath;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public BowAimCameraTests()
        {
            _bowDrawRule = _testComposition.Get<BowDrawRule>();
            _combatAimOrigin = _testComposition.Get<CombatAimOrigin>();
            _combatAimParamsCreator = _testComposition.Get<CombatAimParamsCreator>();
            _combatCameraMath = _testComposition.Get<CombatCameraMath>();
        }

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

            Assert.That(_bowDrawRule.IsDrawn(action), Is.EqualTo(isAiming));
        }

        [Test]
        public void BowDrawRule_KatanaHoldIsNotABowAim()
        {
            CombatActionState action = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.Katana,
                PhaseIndex = (byte)CombatActionPhase.Hold
            };

            Assert.That(_bowDrawRule.IsDrawn(action), Is.False);
        }

        [TestCase(0f, 0f)]
        [TestCase(35f, -40f)]
        [TestCase(-120f, 30f)]
        public void PoseBehind_KeepsTheAimDistanceAndAnUnscaledShoulderOffset(float yawDegrees, float pitchDegrees)
        {
            CombatAimParams aim = _combatAimParamsCreator.Create();
            float3 feet = new float3(4f, 70f, -3f);
            float yaw = math.radians(yawDegrees);
            float pitch = math.radians(pitchDegrees);

            CombatCameraPose pose = _combatCameraMath.PoseBehind(feet, yaw, pitch, AIM_DISTANCE, _aimShoulder, aim);

            float3 shoulder = math.mul(quaternion.RotateY(yaw), _aimShoulder);
            float3 behind = pose.Position - (pose.Pivot + shoulder);
            Assert.That(math.length(behind), Is.EqualTo(AIM_DISTANCE).Within(TOLERANCE));
            Assert.That(math.dot(math.normalize(behind), pose.Forward), Is.EqualTo(-1f).Within(TOLERANCE));
            Assert.That(math.distance(pose.Pivot, _combatAimOrigin.EyeOf(feet, yaw, aim)), Is.LessThan(TOLERANCE));
        }

        [Test]
        public void DesiredPose_StillScalesTheShoulderWithTheZoom()
        {
            CombatAimParams aim = _combatAimParamsCreator.Create();
            float distance = _combatCameraMath.ZoomDistance(byte.MaxValue, aim.MinZoom, aim.MaxZoom);
            float3 scaledShoulder = (float3)aim.ShoulderOffset * _combatCameraMath.ShoulderScale(distance, aim.MinZoom);

            CombatCameraPose zoomed = _combatCameraMath.DesiredPose(float3.zero, 0f, 0f, byte.MaxValue, aim);
            CombatCameraPose behind = _combatCameraMath.PoseBehind(float3.zero, 0f, 0f, distance, scaledShoulder, aim);

            Assert.That(math.distance(zoomed.Position, behind.Position), Is.LessThan(TOLERANCE));
        }

        [Test]
        public void Transition_ReachesTheAimPoseInItsTicks_AndComesBackAfterRelease()
        {
            CameraModeTransition transition = new CameraModeTransition(combatCameraTickInterpolatorDependency: _testComposition.Get<CombatCameraTickInterpolator>());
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

        [Test]
        public void Transition_ReleasedHalfWay_StartsBackFromTheCurrentWeight()
        {
            CameraModeTransition transition = new CameraModeTransition(combatCameraTickInterpolatorDependency: _testComposition.Get<CombatCameraTickInterpolator>());
            const uint START = 100u;
            transition.WeightAt(false, 0u, START, 0f, TRANSITION_TICKS);
            float halfWay = transition.WeightAt(true, START, START + 3u, 0f, TRANSITION_TICKS);

            const uint RELEASED = START + 3u;
            float justAfterRelease = transition.WeightAt(false, RELEASED, RELEASED, 0f, TRANSITION_TICKS);

            Assert.That(justAfterRelease, Is.EqualTo(halfWay).Within(TOLERANCE));
        }
    }
}
