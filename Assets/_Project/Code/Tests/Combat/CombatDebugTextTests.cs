using _Project.Code.Client.UI.CombatDebug;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using NUnit.Framework;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatDebugTextTests
    {
        private const uint TICK = 1000u;
        private readonly CombatDebugText _combatDebugText;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatDebugTextTests()
        {
            _combatDebugText = _testComposition.Get<CombatDebugText>();
        }

        [Test]
        public void Remaining_WhenMomentIsAhead_ShowsTicksLeft()
        {
            Assert.AreEqual("12 t", _combatDebugText.Remaining(TICK + 12u, TICK));
        }

        [Test]
        public void Remaining_WhenMomentHasPassed_ShowsNoValue()
        {
            Assert.AreEqual(CombatDebugText.NO_VALUE, _combatDebugText.Remaining(TICK, TICK));
            Assert.AreEqual(CombatDebugText.NO_VALUE, _combatDebugText.Remaining(TICK - 1u, TICK));
        }

        [Test]
        public void Build_HasDeclaredLineCount()
        {
            string text = _combatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.None));

            Assert.AreEqual(CombatDebugText.LINE_COUNT, text.Split('\n').Length);
        }

        [Test]
        public void Build_ShowsBoundariesAsRemainingTicks_NotAbsoluteNumbers()
        {
            string text = _combatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.None));

            Assert.IsFalse(text.Contains("1090"), "Combat mode deadline printed as an absolute tick");
            Assert.IsFalse(text.Contains("1012"), "Phase end printed as an absolute tick");
            Assert.IsTrue(text.Contains("90 t"), "Remaining combat mode time is missing");
            Assert.IsTrue(text.Contains("12 t"), "Remaining phase time is missing");
        }

        [Test]
        public void Build_ShowsClaimedTickAsIs()
        {
            string text = _combatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.None));

            Assert.IsTrue(text.Contains("claimed tick 994"), "Claimed tick must be printed as a number");
        }

        [Test]
        public void Build_WithoutReject_ShowsNoValue()
        {
            string text = _combatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.None));

            Assert.IsTrue(text.Contains("lag-comp reject " + CombatDebugText.NO_VALUE));
        }

        [Test]
        public void Build_WithReject_ShowsReason()
        {
            string text = _combatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.TooOld));

            Assert.IsTrue(text.Contains("lag-comp reject TooOld"));
        }

        [Test]
        public void Build_ShowsActionAndPhaseByName()
        {
            string text = _combatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.None));

            Assert.IsTrue(text.Contains("action Katana / Windup"));
        }

        [Test]
        public void Build_WithoutTeam_ShowsNoValue()
        {
            CombatDebugContext context = new CombatDebugContext(
                TICK, 7u, 0, false, false, 30L, CombatLagCompensationRejectReason.None
            );

            string text = _combatDebugText.Build(StateOf(), context);

            Assert.IsTrue(text.Contains("team " + CombatDebugText.NO_VALUE));
        }

        [Test]
        public void Build_WithStats_ShowsDamageMultipliers()
        {
            CombatDebugContext context = new CombatDebugContext(
                TICK, 7u, 2, true, true, 30L, CombatLagCompensationRejectReason.None,
                default(AbilitySlots), true, 1.2f, 1.3f, 2
            );

            string text = _combatDebugText.Build(StateOf(), context);

            Assert.IsTrue(text.Contains("damage dealt x1.20"), "Damage dealt multiplier is missing");
            Assert.IsTrue(text.Contains("damage taken x1.30"), "Damage taken multiplier is missing");
            Assert.IsTrue(text.Contains("modifiers 2"), "Modifier count is missing");
        }

        [Test]
        public void Build_OnPureClient_ShowsMultipliersAndMarksModifiersServerSide()
        {
            CombatDebugContext context = new CombatDebugContext(
                TICK, 7u, 2, true, true, 30L, CombatLagCompensationRejectReason.None,
                default(AbilitySlots), true, 1.5f, 1f
            );

            string text = _combatDebugText.Build(StateOf(), context);

            Assert.IsTrue(text.Contains("damage dealt x1.50"), "Client damage buff is missing");
            Assert.IsTrue(text.Contains("modifiers " + CombatDebugText.NO_VALUE + " (server-side)"), "Modifiers are not marked as server-side");
        }

        [Test]
        public void Build_WithoutStats_ShowsNoValue()
        {
            string text = _combatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.None));

            Assert.IsTrue(text.Contains("stats " + CombatDebugText.NO_VALUE));
        }

        private CombatDebugContext ContextOf(CombatLagCompensationRejectReason reason)
        {
            return new CombatDebugContext(TICK, 7u, 2, true, true, 30L, reason);
        }

        private PlayerSimulationState StateOf()
        {
            return new PlayerSimulationState
            {
                CombatModeUntilTick = TICK + 90u,
                Stats = { MoveSpeed = 6f },
                Combat = new PlayerCombatState
                {
                    EquippedWeaponId = 1,
                    Action = new CombatActionState
                    {
                        ActionId = (ushort)CombatActionId.Katana,
                        PhaseIndex = (byte)CombatActionPhase.Windup,
                        PhaseEndsAtTick = TICK + 12u,
                        ActionInstanceId = 17u,
                        ComboIndex = 1,
                        ClaimedTick = TICK - 6u,
                        RequestId = 42
                    },
                    BufferedInputUntilTick = TICK + 4u,
                    BufferedButtons = PlayerInputButtons.PrimaryAttack
                },
                Stamina = { Current = 70f, RegenBlockedUntilTick = TICK + 5u },
                Health = { Current = 80f, Max = 100f },
                Abilities = { SlotOneCharges = 2, SlotOneReadyAtTick = TICK + 18u },
            };
        }
    }
}
