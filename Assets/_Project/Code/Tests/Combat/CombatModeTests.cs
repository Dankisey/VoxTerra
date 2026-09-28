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
            Assert.IsTrue(CombatModeRules.IsActive(42, 41));
            Assert.IsFalse(CombatModeRules.IsActive(42, 42));
        }

        [Test]
        public void ExtendedUntil_NeverShortensTheExistingMode()
        {
            Assert.AreEqual(80u, CombatModeRules.ExtendedUntil(80, 50, 10));
            Assert.AreEqual(95u, CombatModeRules.ExtendedUntil(60, 50, 45));
        }


        [Test]
        public void ShouldExtendFromDamage_DoesNotTakeCameraWhenVictimRunsAwayFromSource()
        {
            Assert.IsFalse(CombatModeRules.ShouldExtendFromDamage(
                victimPosition: float3.zero,
                sourcePosition: new float3(0f, 0f, -4f),
                movementVelocity: new float3(0f, 0f, 6f)
            ));

            Assert.IsTrue(CombatModeRules.ShouldExtendFromDamage(
                victimPosition: float3.zero,
                sourcePosition: new float3(0f, 0f, -4f),
                movementVelocity: new float3(0f, 0f, -6f)
            ));
        }
    }
}
