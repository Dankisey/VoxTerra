using _Project.Code.Shared.Combat.Actions;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    public sealed class CombatModeTests
    {
        private readonly CombatModeRules _combatModeRules;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatModeTests()
        {
            _combatModeRules = _testComposition.Get<CombatModeRules>();
        }

        [Test]
        public void IsActive_ExpiresExactlyOnUntilTick()
        {
            Assert.IsTrue(_combatModeRules.IsActive(42, 41));
            Assert.IsFalse(_combatModeRules.IsActive(42, 42));
        }

        [Test]
        public void ExtendedUntil_NeverShortensTheExistingMode()
        {
            Assert.AreEqual(80u, _combatModeRules.ExtendedUntil(80, 50, 10));
            Assert.AreEqual(95u, _combatModeRules.ExtendedUntil(60, 50, 45));
        }

        [Test]
        public void ShouldExtendFromDamage_DoesNotTakeCameraWhenVictimRunsAwayFromSource()
        {
            Assert.IsFalse(
                _combatModeRules.ShouldExtendFromDamage(
                victimPosition: float3.zero,
                sourcePosition: new float3(0f, 0f, -4f),
                movementVelocity: new float3(0f, 0f, 6f)
            ));

            Assert.IsTrue(
                _combatModeRules.ShouldExtendFromDamage(
                victimPosition: float3.zero,
                sourcePosition: new float3(0f, 0f, -4f),
                movementVelocity: new float3(0f, 0f, -6f)
            ));
        }
    }
}
