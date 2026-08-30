using _Project.Code.Client.Presentation.Characters;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Characters
{
    /// <summary>
    /// Дорисовка положения персонажа между тиками симуляции.
    /// </summary>
    /// <remarks>
    /// Проверяется ровно то, ради чего сглаживатель написан: между двумя тиками положение
    /// меняется каждый кадр, а не ступенькой. На хосте чужого игрока не двигает между тиками
    /// никто, и постановка стоп, которая выводит скорость тела из разницы позиций за кадр,
    /// на ступеньках видела то ноль, то двадцать метров в секунду.
    /// </remarks>
    [TestFixture]
    public sealed class RigSmoothingTests
    {
        private const uint FIRST_TICK = 100;
        private const float TOLERANCE = 1e-4f;

        private RigSmoothing _smoothing;

        [SetUp]
        public void SetUp()
        {
            _smoothing = new RigSmoothing();
        }

        [Test]
        public void BeforeFirstSample_HasNothingToDraw()
        {
            Assert.IsFalse(_smoothing.HasSample);
        }

        [Test]
        public void FirstSample_StandsStill()
        {
            _smoothing.Sample(FIRST_TICK, new float3(1f, 2f, 3f), quaternion.identity);

            Assert.IsTrue(_smoothing.HasSample);
            AssertPosition(new float3(1f, 2f, 3f), _smoothing.PositionAt(0f));
            AssertPosition(new float3(1f, 2f, 3f), _smoothing.PositionAt(1f));
        }

        [Test]
        public void SecondTick_DrawsBetweenTwoLastPositions()
        {
            _smoothing.Sample(FIRST_TICK, float3.zero, quaternion.identity);
            _smoothing.Sample(FIRST_TICK + 1u, new float3(0f, 0f, 2f), quaternion.identity);

            AssertPosition(float3.zero, _smoothing.PositionAt(0f));
            AssertPosition(new float3(0f, 0f, 1f), _smoothing.PositionAt(0.5f));
            AssertPosition(new float3(0f, 0f, 2f), _smoothing.PositionAt(1f));
        }

        [Test]
        public void SampleWithinSameTick_DoesNotShiftTheSegment()
        {
            _smoothing.Sample(FIRST_TICK, float3.zero, quaternion.identity);
            _smoothing.Sample(FIRST_TICK + 1u, new float3(0f, 0f, 2f), quaternion.identity);
            _smoothing.Sample(FIRST_TICK + 1u, new float3(0f, 0f, 9f), quaternion.identity);

            AssertPosition(new float3(0f, 0f, 1f), _smoothing.PositionAt(0.5f));
        }

        [Test]
        public void LongJump_IsNotDrawnAsMovement()
        {
            _smoothing.Sample(FIRST_TICK, float3.zero, quaternion.identity);
            _smoothing.Sample(FIRST_TICK + 1u, new float3(0f, 0f, 50f), quaternion.identity);

            AssertPosition(new float3(0f, 0f, 50f), _smoothing.PositionAt(0f));
            AssertPosition(new float3(0f, 0f, 50f), _smoothing.PositionAt(1f));
        }

        [Test]
        public void Rotation_TurnsBetweenTicks()
        {
            quaternion half = quaternion.RotateY(math.PI * 0.5f);

            _smoothing.Sample(FIRST_TICK, float3.zero, quaternion.identity);
            _smoothing.Sample(FIRST_TICK + 1u, float3.zero, half);

            float angle = math.abs(2f * math.acos(math.clamp(_smoothing.RotationAt(0.5f).value.w, -1f, 1f)));

            Assert.AreEqual(math.PI * 0.25f, angle, TOLERANCE);
        }

        [Test]
        public void Reset_StartsFromTheNextSample()
        {
            _smoothing.Sample(FIRST_TICK, float3.zero, quaternion.identity);
            _smoothing.Sample(FIRST_TICK + 1u, new float3(0f, 0f, 2f), quaternion.identity);
            _smoothing.Reset();
            _smoothing.Sample(FIRST_TICK + 2u, new float3(0f, 0f, 4f), quaternion.identity);

            AssertPosition(new float3(0f, 0f, 4f), _smoothing.PositionAt(0f));
        }

        private static void AssertPosition(float3 expected, float3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, TOLERANCE);
            Assert.AreEqual(expected.y, actual.y, TOLERANCE);
            Assert.AreEqual(expected.z, actual.z, TOLERANCE);
        }
    }
}
