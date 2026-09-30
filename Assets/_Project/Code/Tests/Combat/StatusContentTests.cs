using _Project.Code.Shared.Combat;
using NUnit.Framework;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Перенос стартового контента в статусы: числа и сроки те же, что были у мгновенных эффектов.</summary>
    /// <remarks>
    /// Каждая способность теперь накладывает статус, а число лежит в его длящемся эффекте. Тест
    /// сверяет итог с прежними числами напрямую — переписанный контент не имеет права поменять
    /// ни одной длительности или множителя.
    /// </remarks>
    [TestFixture]
    public sealed class StatusContentTests
    {
        private const ushort BATTLE_CRY_ABILITY_ID = 3;
        private const ushort MARK_ABILITY_ID = 5;
        private const ushort LEAP_ABILITY_ID = 6;
        private const ushort SMOKE_SCREEN_ABILITY_ID = 7;
        private const ushort PARRY_ABILITY_ID = 9;
        private const ushort TRAP_ZONE_ID = 1;

        private const int BATTLE_CRY_DURATION_TICKS = 300;
        private const float BATTLE_CRY_DAMAGE_MULTIPLIER = 1.2f;
        private const float BATTLE_CRY_SPEED_MULTIPLIER = 1.15f;
        private const int MARK_DURATION_TICKS = 240;
        private const float MARK_DAMAGE_TAKEN_MULTIPLIER = 1.3f;
        private const int LEAP_INVULNERABLE_TICKS = 12;
        private const int SMOKE_INVULNERABLE_TICKS = 60;
        private const int SMOKE_INVISIBLE_TICKS = 900;
        private const int PARRY_WINDOW_TICKS = 30;
        private const int PARRY_STAGGER_TICKS = 30;
        private const int TRAP_SLOW_TICKS = 18;
        private const float TRAP_SLOW_MULTIPLIER = 0.5f;
        private const float TRAP_DAMAGE = 6f;
        private const int TRAP_STAY_EFFECT_COUNT = 2;
        private const int DODGE_IFRAME_START_TICK = 1;
        private const int DODGE_IFRAME_END_TICK = 8;
        private const int SPAWN_PROTECTION_TICKS = 60;

        private CombatCatalogData _content;

        [SetUp]
        public void SetUp()
        {
            _content = CombatCatalogDefaults.CreateM5Baseline();
        }

        [Test]
        public void BattleCry_BoostsDamageAndSpeedForTenSeconds()
        {
            StatusDefinition inspiration = AppliedStatusOf(_content.AbilityById(BATTLE_CRY_ABILITY_ID).Instructions[0].Effects, 0);

            Assert.That(inspiration.DurationTicks, Is.EqualTo(BATTLE_CRY_DURATION_TICKS));
            Assert.That(MultiplierOf(inspiration, CombatStatKind.DamageDealt), Is.EqualTo(BATTLE_CRY_DAMAGE_MULTIPLIER));
            Assert.That(MultiplierOf(inspiration, CombatStatKind.MoveSpeed), Is.EqualTo(BATTLE_CRY_SPEED_MULTIPLIER));
        }

        [Test]
        public void Mark_RaisesDamageTakenForItsDuration()
        {
            StatusDefinition mark = AppliedStatusOf(_content.AbilityById(MARK_ABILITY_ID).Instructions[0].Effects, 0);

            Assert.That(mark.DurationTicks, Is.EqualTo(MARK_DURATION_TICKS));
            Assert.That(MultiplierOf(mark, CombatStatKind.DamageTaken), Is.EqualTo(MARK_DAMAGE_TAKEN_MULTIPLIER));
        }

        [Test]
        public void Leap_GivesInvulnerabilityThatAttackingBreaks()
        {
            StatusDefinition leap = AppliedStatusOf(_content.AbilityById(LEAP_ABILITY_ID).Instructions[0].Effects, 0);

            Assert.That(leap.DurationTicks, Is.EqualTo(LEAP_INVULNERABLE_TICKS));
            Assert.That(leap.TryGetLastingEffect(out InvulnerabilityLastingEffectData invulnerability), Is.True);
            Assert.That(invulnerability.IsBrokenByAttacking, Is.True);
        }

        [Test]
        public void SmokeScreen_GivesShortInvulnerabilityAndLongInvisibility()
        {
            AbilityDefinition smokeScreen = _content.AbilityById(SMOKE_SCREEN_ABILITY_ID);
            StatusDefinition shield = AppliedStatusOf(smokeScreen.Instructions[0].Effects, 0);
            StatusDefinition hiding = AppliedStatusOf(smokeScreen.Instructions[0].Effects, 1);

            Assert.That(shield.DurationTicks, Is.EqualTo(SMOKE_INVULNERABLE_TICKS));
            Assert.That(shield.TryGetLastingEffect(out InvulnerabilityLastingEffectData invulnerability), Is.True);
            Assert.That(invulnerability.IsBrokenByAttacking, Is.True);
            Assert.That(hiding.DurationTicks, Is.EqualTo(SMOKE_INVISIBLE_TICKS));
            Assert.That(hiding.Carries<InvisibilityLastingEffectData>(), Is.True);
        }

        [Test]
        public void Parry_OpensAWindowThatRepliesWithAStagger()
        {
            StatusDefinition parry = AppliedStatusOf(_content.AbilityById(PARRY_ABILITY_ID).Instructions[0].Effects, 0);

            Assert.That(parry.DurationTicks, Is.EqualTo(PARRY_WINDOW_TICKS));
            Assert.That(parry.TryGetLastingEffect(out ParryWindowLastingEffectData window), Is.True);
            Assert.That(window.Reply, Is.Not.Null);
            Assert.That(window.Reply.Effects[0], Is.InstanceOf<StaggerCombatEffectData>());
            Assert.That(((StaggerCombatEffectData)window.Reply.Effects[0]).DurationTicks, Is.EqualTo(PARRY_STAGGER_TICKS));
        }

        [Test]
        public void Trap_SlowsForItsShortWhile()
        {
            ZoneDefinition trap = _content.ZoneById(TRAP_ZONE_ID);
            StatusDefinition slow = AppliedStatusOf(trap.StayEffects, 1);

            Assert.That(slow.DurationTicks, Is.EqualTo(TRAP_SLOW_TICKS));
            Assert.That(MultiplierOf(slow, CombatStatKind.MoveSpeed), Is.EqualTo(TRAP_SLOW_MULTIPLIER));
        }

        /// <remarks>
        /// Зона разделила эффекты на вход и пребывание (план 12, шаг 2). Ловушка обязана бить
        /// и замедлять по периоду, как раньше, и ничего не делать отдельно при входе.
        /// </remarks>
        [Test]
        public void Trap_HitsAndSlowsWhileInsideAndDoesNothingOnEntry()
        {
            ZoneDefinition trap = _content.ZoneById(TRAP_ZONE_ID);
            DamageCombatEffectData damage = trap.StayEffects[0] as DamageCombatEffectData;

            Assert.That(trap.EnterEffects.Count, Is.EqualTo(0));
            Assert.That(trap.StayEffects.Count, Is.EqualTo(TRAP_STAY_EFFECT_COUNT));
            Assert.That(damage, Is.Not.Null, "первый эффект пребывания ловушки не урон");
            Assert.That(damage.Amount, Is.EqualTo(TRAP_DAMAGE));
            Assert.That(damage.IsIndirect, Is.True, "урон ловушки перестал быть непрямым");
        }

        [Test]
        public void Dodge_ProtectsOnTheSameTicksAsBefore()
        {
            DodgeDefinition dodge = _content.Dodge;

            Assert.That(dodge.IframeStartTick, Is.EqualTo(DODGE_IFRAME_START_TICK));
            Assert.That(dodge.IframeStatus, Is.Not.Null);
            Assert.That(dodge.IframeStartTick + dodge.IframeStatus.DurationTicks, Is.EqualTo(DODGE_IFRAME_END_TICK));
            Assert.That(dodge.IframeStatus.TryGetLastingEffect(out InvulnerabilityLastingEffectData invulnerability), Is.True);
            Assert.That(invulnerability.IsBrokenByAttacking, Is.False, "свой удар кадры рывка не снимает");
        }

        [Test]
        public void SpawnProtection_LastsTwoSecondsAndSurvivesAttacking()
        {
            StatusDefinition protection = _content.Health.SpawnProtectionStatus;

            Assert.That(protection, Is.Not.Null);
            Assert.That(protection.DurationTicks, Is.EqualTo(SPAWN_PROTECTION_TICKS));
            Assert.That(protection.TryGetLastingEffect(out InvulnerabilityLastingEffectData invulnerability), Is.True);
            Assert.That(invulnerability.IsBrokenByAttacking, Is.False);
        }

        /// <remarks>
        /// Очистка отличает своё от чужого по источнику статуса. Общий слот источник стирает,
        /// и второе дыхание сняло бы собственный клич, — поэтому все статусы контента по источнику.
        /// </remarks>
        [Test]
        public void EveryStatus_IsKeptPerSource()
        {
            foreach (StatusDefinition status in _content.Statuses)
                Assert.That(status.StackScope, Is.EqualTo(StatusStackScope.PerSource), status.name);
        }

        private static StatusDefinition AppliedStatusOf(System.Collections.Generic.IReadOnlyList<CombatEffectData> effects, int index)
        {
            ApplyStatusCombatEffectData applyStatus = effects[index] as ApplyStatusCombatEffectData;

            Assert.That(applyStatus, Is.Not.Null, "эффект " + index + " не накладывает статус");

            return applyStatus.Status;
        }

        private static float MultiplierOf(StatusDefinition status, CombatStatKind kind)
        {
            foreach (LastingEffectData effect in status.LastingEffects)
            {
                bool isOfKind = effect is ModifyStatLastingEffectData modifier && modifier.Stat.Kind == kind;

                if (isOfKind)
                    return ((ModifyStatLastingEffectData)effect).Multiply;
            }

            Assert.Fail("в статусе нет модификатора " + kind);

            return 0f;
        }
    }
}
