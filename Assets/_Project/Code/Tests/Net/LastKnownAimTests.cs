using _Project.Code.Shared.Net.Input;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Net
{
    /// <remarks>
    /// Способность из буфера может стартовать на тике, команда которого не дошла. Без памяти о цели под
    /// перекрестием сервер отказал бы там, где клиент стартовал, и способность у владельца откатилась бы.
    /// </remarks>
    [TestFixture]
    public sealed class LastKnownAimTests
    {
        private const uint LOCAL_TICK = 12u;
        private const uint NETWORK_TICK = 4012u;
        private const uint AIM_TARGET_NETWORK_ID = 7u;

        [Test]
        public void Filled_KeepsWhereTheLastRealCommandAimed()
        {
            float3 aimPoint = new float3(3f, 1.2f, 9f);
            LastKnownInput known = new LastKnownInput();
            known.Remember(RealCommand(aimPoint));

            InputCommand filled = known.Filled(MissingCommand(LOCAL_TICK + 1u));

            Assert.That(filled.AimPoint, Is.EqualTo(aimPoint));
            Assert.That(filled.AimTargetNetworkId, Is.EqualTo(AIM_TARGET_NETWORK_ID));
        }

        private static InputCommand RealCommand(float3 aimPoint)
        {
            return new InputCommand(
                LOCAL_TICK,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                0,
                NETWORK_TICK,
                aimPoint: aimPoint,
                aimTargetNetworkId: AIM_TARGET_NETWORK_ID
            );
        }

        /// <summary>Команда, которой не было: FishNet заполняет в ней только номер тика.</summary>
        private static InputCommand MissingCommand(uint tick)
        {
            InputCommand missing = default(InputCommand);
            missing.SetTick(tick);

            return missing;
        }
    }
}
