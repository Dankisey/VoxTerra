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
        public void ExtendedByInput_StartsForAttackAndAbilitiesButNotDodge()
        {
            const uint tick = 120u;

            Assert.AreEqual(
                tick + CombatMode.ACTION_DURATION_TICKS,
                CombatMode.ExtendedByInput(0u, tick, PlayerInputButtons.PrimaryAttack));
            Assert.AreEqual(0u, CombatMode.ExtendedByInput(0u, tick, PlayerInputButtons.Dodge));
            Assert.AreEqual(
                tick + CombatMode.ACTION_DURATION_TICKS,
                CombatMode.ExtendedByInput(0u, tick, PlayerInputButtons.AbilityTwo));
            Assert.AreEqual(0u, CombatMode.ExtendedByInput(0u, tick, PlayerInputButtons.None));
        }

        [Test]
        public void ShouldExtendFromDamage_DoesNotTakeCameraWhenVictimRunsAwayFromSource()
        {
            Assert.IsFalse(CombatMode.ShouldExtendFromDamage(
                victimPosition: float3.zero,
                sourcePosition: new float3(0f, 0f, -4f),
                movementVelocity: new float3(0f, 0f, 6f)));

            Assert.IsTrue(CombatMode.ShouldExtendFromDamage(
                victimPosition: float3.zero,
                sourcePosition: new float3(0f, 0f, -4f),
                movementVelocity: new float3(0f, 0f, -6f)));
        }
    }
}
