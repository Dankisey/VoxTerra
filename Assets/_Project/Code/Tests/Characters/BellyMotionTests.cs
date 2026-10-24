using _Project.Code.Client.Presentation.Characters.Locomotion;
using NUnit.Framework;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class BellyMotionTests
    {
        private const float FRAME = 1f / 60f;
        private const float NATURAL_SCALE = 1f;
        private const float EPSILON = 0.0001f;

        private readonly BellyAnimationSettings _settings = new BellyAnimationSettings();

        [Test]
        public void HipsGoingUp_LeaveTheBellyBelow_AndItSwingsBackAboveAfterTheyStop()
        {
            BellyMotion belly = new BellyMotion();
            float hips = 1f;
            belly.Advance(hips, NATURAL_SCALE, FRAME, _settings);

            for (int frame = 0; frame < 6; frame++)
            {
                hips += 0.01f;
                belly.Advance(hips, NATURAL_SCALE, FRAME, _settings);
            }

            Assert.That(belly.Offset, Is.LessThan(-EPSILON), "The belly lags behind the rising pelvis.");

            float highest = belly.Offset;

            for (int frame = 0; frame < 30; frame++)
            {
                belly.Advance(hips, NATURAL_SCALE, FRAME, _settings);
                highest = System.Math.Max(highest, belly.Offset);
            }

            Assert.That(highest, Is.GreaterThan(EPSILON), "The belly overshoots after catching up with the pelvis.");
        }

        [Test]
        public void StillHips_LetTheBellySettleAtRest()
        {
            BellyMotion belly = new BellyMotion();
            belly.Advance(1f, NATURAL_SCALE, FRAME, _settings);
            belly.Advance(1.04f, NATURAL_SCALE, FRAME, _settings);

            for (int frame = 0; frame < 300; frame++)
                belly.Advance(1.04f, NATURAL_SCALE, FRAME, _settings);

            Assert.That(belly.Offset, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void HardShake_NeverPushesTheBellyPastItsLimit_ScaledWithTheBody()
        {
            const float BODY_SCALE = 2f;
            BellyMotion belly = new BellyMotion();
            float limit = _settings.MaxOffset * BODY_SCALE;

            for (int frame = 0; frame < 120; frame++)
            {
                float hips = frame % 2 == 0 ? 1f : 1.3f;
                belly.Advance(hips, BODY_SCALE, FRAME, _settings);

                Assert.That(System.Math.Abs(belly.Offset), Is.LessThanOrEqualTo(limit + EPSILON), "frame " + frame);
            }
        }

        [Test]
        public void Teleport_StopsTheSwingInsteadOfFlingingTheBelly()
        {
            BellyMotion belly = new BellyMotion();
            belly.Advance(1f, NATURAL_SCALE, FRAME, _settings);
            belly.Advance(1f + _settings.TeleportDistance * 2f, NATURAL_SCALE, FRAME, _settings);

            Assert.That(belly.Offset, Is.EqualTo(0f));
        }
    }
}
