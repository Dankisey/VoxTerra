using _Project.Code.Client.UI.CombatDebug;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using NUnit.Framework;

namespace _Project.Code.Tests.Combat
{
    /// <summary>
    /// Текст отладочного боевого оверлея.
    /// </summary>
    /// <remarks>
    /// Проверяется не вёрстка, а два правила, ради которых оверлей вообще существует.
    /// Первое: <b>границы печатаются остатком тиков, а не абсолютным номером</b> — в проекте
    /// три оси времени, и человек, вычитающий номера глазами, делает неверный вывод чаще,
    /// чем верный. Второе: <b>число строк совпадает с заявленным</b>, потому что панель
    /// рисуется по этому числу, и разъехавшись, оверлей начнёт обрезать себе последнюю
    /// строку — а последняя строка тут как раз причина отказа.
    /// </remarks>
    [TestFixture]
    public sealed class CombatDebugTextTests
    {
        private const uint TICK = 1000u;

        [Test]
        public void Remaining_WhenMomentIsAhead_ShowsTicksLeft()
        {
            Assert.AreEqual("12 t", CombatDebugText.Remaining(TICK + 12u, TICK));
        }

        [Test]
        public void Remaining_WhenMomentHasPassed_ShowsNoValue()
        {
            Assert.AreEqual(CombatDebugText.NO_VALUE, CombatDebugText.Remaining(TICK, TICK));
            Assert.AreEqual(CombatDebugText.NO_VALUE, CombatDebugText.Remaining(TICK - 1u, TICK));
        }

        [Test]
        public void Build_HasDeclaredLineCount()
        {
            string text = CombatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.None));

            Assert.AreEqual(CombatDebugText.LINE_COUNT, text.Split('\n').Length);
        }

        /// <remarks>
        /// Абсолютные номера границ в тексте запрещены, и тест ловит это буквально: снимок
        /// набран так, что каждая граница — круглое большое число, и появление его в строке
        /// означает, что кто-то напечатал тик вместо остатка. Заявленный тик исключение
        /// и проверяется отдельным тестом.
        /// </remarks>
        [Test]
        public void Build_ShowsBoundariesAsRemainingTicks_NotAbsoluteNumbers()
        {
            string text = CombatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.None));

            Assert.IsFalse(text.Contains("1090"), "Граница боевого режима напечатана абсолютным тиком");
            Assert.IsFalse(text.Contains("1012"), "Конец фазы напечатан абсолютным тиком");
            Assert.IsTrue(text.Contains("90 t"), "Не видно, сколько осталось боевого режима");
            Assert.IsTrue(text.Contains("12 t"), "Не видно, сколько осталось до конца фазы");
        }

        [Test]
        public void Build_ShowsClaimedTickAsIs()
        {
            string text = CombatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.None));

            Assert.IsTrue(text.Contains("claimed tick 994"), "Заявленный тик обязан печататься номером");
        }

        [Test]
        public void Build_WithoutReject_ShowsNoValue()
        {
            string text = CombatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.None));

            Assert.IsTrue(text.Contains("lag-comp reject " + CombatDebugText.NO_VALUE));
        }

        [Test]
        public void Build_WithReject_ShowsReason()
        {
            string text = CombatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.TooOld));

            Assert.IsTrue(text.Contains("lag-comp reject TooOld"));
        }

        [Test]
        public void Build_ShowsActionAndPhaseByName()
        {
            string text = CombatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.None));

            Assert.IsTrue(text.Contains("action Katana / Windup"));
        }

        [Test]
        public void Build_WithoutTeam_ShowsNoValue()
        {
            CombatDebugContext context = new CombatDebugContext(
                TICK, 7u, 0, false, false, 30L, CombatLagCompensationRejectReason.None
            );

            string text = CombatDebugText.Build(StateOf(), context);

            Assert.IsTrue(text.Contains("team " + CombatDebugText.NO_VALUE));
        }

        /// <remarks>
        /// Клич и метка не заводят статуса и не трогают здоровье: единственный их след —
        /// множитель стата. Пока его не печатали, обе способности проверялись вслепую.
        /// </remarks>
        [Test]
        public void Build_WithStats_ShowsDamageMultipliers()
        {
            CombatDebugContext context = new CombatDebugContext(
                TICK, 7u, 2, true, true, 30L, CombatLagCompensationRejectReason.None,
                default(AbilitySlots), true, 1.2f, 1.3f, 2
            );

            string text = CombatDebugText.Build(StateOf(), context);

            Assert.IsTrue(text.Contains("damage dealt x1.20"), "Не виден множитель наносимого урона");
            Assert.IsTrue(text.Contains("damage taken x1.30"), "Не виден множитель получаемого урона");
            Assert.IsTrue(text.Contains("modifiers 2"), "Не видно, сколько модификаторов висит");
        }

        /// <remarks>
        /// У чистого клиента множители приезжают полями моста, а набора модификаторов нет вовсе:
        /// бафы обязаны быть видны, а про модификаторы строка говорит, что знает о них только сервер.
        /// </remarks>
        [Test]
        public void Build_OnPureClient_ShowsMultipliersAndMarksModifiersServerSide()
        {
            CombatDebugContext context = new CombatDebugContext(
                TICK, 7u, 2, true, true, 30L, CombatLagCompensationRejectReason.None,
                default(AbilitySlots), true, 1.5f, 1f
            );

            string text = CombatDebugText.Build(StateOf(), context);

            Assert.IsTrue(text.Contains("damage dealt x1.50"), "Бафф урона не виден у клиента");
            Assert.IsTrue(text.Contains("modifiers " + CombatDebugText.NO_VALUE + " (server-side)"), "Модификаторы не помечены серверными");
        }

        [Test]
        public void Build_WithoutStats_ShowsNoValue()
        {
            string text = CombatDebugText.Build(StateOf(), ContextOf(CombatLagCompensationRejectReason.None));

            Assert.IsTrue(text.Contains("stats " + CombatDebugText.NO_VALUE));
        }

        private static CombatDebugContext ContextOf(CombatLagCompensationRejectReason reason)
        {
            return new CombatDebugContext(TICK, 7u, 2, true, true, 30L, reason);
        }

        private static PlayerSimulationState StateOf()
        {
            return new PlayerSimulationState
            {
                CombatModeUntilTick = TICK + 90u,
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
                BufferedButtons = PlayerInputButtons.PrimaryAttack,
                Stamina = 70f,
                StaminaRegenBlockedUntilTick = TICK + 5u,
                DodgeIFramesUntilTick = TICK - 1u,
                HealthCurrent = 80f,
                HealthMax = 100f,
                AbilityOneCharges = 2,
                AbilityOneReadyAtTick = TICK + 18u,
                PredictedStatusCount = 2,
                MoveSpeed = 6f
            };
        }
    }
}
