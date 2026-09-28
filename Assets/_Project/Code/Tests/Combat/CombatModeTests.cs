using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Combat
{
    public sealed class CombatModeTests
    {
        [Test]
        public void IsActive_ExpiresExactlyOnUntilTick()
        {
            Assert.IsTrue(CombatMode.IsActive(42, 41));
            Assert.IsFalse(CombatMode.IsActive(42, 42));
        }

        [Test]
        public void ExtendedUntil_NeverShortensTheExistingMode()
        {
            Assert.AreEqual(80u, CombatMode.ExtendedUntil(80, 50, 10));
            Assert.AreEqual(95u, CombatMode.ExtendedUntil(60, 50, 45));
        }


        [Test]
        public void ShouldExtendFromDamage_DoesNotTakeCameraWhenVictimRunsAwayFromSource()
        {
            Assert.IsFalse(CombatMode.ShouldExtendFromDamage(
                victimPosition: float3.zero,
                sourcePosition: new float3(0f, 0f, -4f),
                movementVelocity: new float3(0f, 0f, 6f)
            ));

            Assert.IsTrue(CombatMode.ShouldExtendFromDamage(
                victimPosition: float3.zero,
                sourcePosition: new float3(0f, 0f, -4f),
                movementVelocity: new float3(0f, 0f, -6f)
            ));
        }
    }
}
