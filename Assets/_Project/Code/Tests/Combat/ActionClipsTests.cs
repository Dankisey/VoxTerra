using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>
    /// Связь действия симуляции с клипом: правила выбора и настоящие ассеты, которые
    /// читает клиент.
    /// </summary>
    /// <remarks>
    /// Настоящие ассеты проверяются здесь по той же причине, что каталог частей тела
    /// и каталог моделей оружия: ошибки в них тихие. Разъехалась длина клипа с длиной
    /// действия — и клинок оказывается в цели не в том кадре, а на экране это читается
    /// как «анимация кривая», а не как ошибка данных.
    /// </remarks>
    [TestFixture]
    public sealed class ActionClipsTests
    {
        private const ushort KATANA_WEAPON_ID = 1;
        private const ushort STRIKE_ANIMATION_ID = 1;
        private const int WINDUP_TICKS = 4;
        private const int ACTIVE_TICKS = 2;
        private const int RECOVERY_TICKS = 6;

        private const ushort SECOND_ABILITY_ID = 20;
        private const ushort SECOND_ABILITY_ANIMATION_ID = 9;
        private const int ABILITY_WINDUP_TICKS = 5;
        private const int ABILITY_ACTIVE_TICKS = 3;
        private const int ABILITY_RECOVERY_TICKS = 11;

        [Test]
        public void Resolve_TakesStateFromAnimationAndLengthFromCombatCatalog()
        {
            CombatCatalog combat = CatalogWithKatana();
            CombatAnimationCatalog presentation = PresentationWithStrikeClip("KatanaStrike1");

            bool resolved = ActionClips.TryResolve(
                combat,
                presentation,
                KATANA_WEAPON_ID,
                Strike(0),
                out string stateName,
                out int durationTicks);

            Assert.That(resolved, Is.True);
            Assert.That(stateName, Is.EqualTo("KatanaStrike1"));
            Assert.That(durationTicks, Is.EqualTo(WINDUP_TICKS + ACTIVE_TICKS + RECOVERY_TICKS));
        }

        /// <remarks>
        /// Анимация без имени состояния — это «клипа ещё нет», обычное состояние для ударов
        /// связки, которых пока не нарисовали. Ответ на такое — отказ, а не пустое имя
        /// в аниматоре.
        /// </remarks>
        [Test]
        public void Resolve_RefusesAnimationWithoutClip()
        {
            CombatCatalog combat = CatalogWithKatana();
            CombatAnimationCatalog presentation = PresentationWithStrikeClip(string.Empty);

            Assert.That(
                ActionClips.TryResolve(combat, presentation, KATANA_WEAPON_ID, Strike(0), out string _, out int _),
                Is.False);
        }

        [Test]
        public void Resolve_RefusesComboIndexBeyondWeaponActions()
        {
            CombatCatalog combat = CatalogWithKatana();
            CombatAnimationCatalog presentation = PresentationWithStrikeClip("KatanaStrike1");

            Assert.That(
                ActionClips.TryResolve(combat, presentation, KATANA_WEAPON_ID, Strike(1), out string _, out int _),
                Is.False);
        }

        /// <remarks>
        /// У рывка своя процедурная поза, и клипа у него нет намеренно. Отказ обязан быть
        /// тихим: иначе каждый рывок писал бы ошибку в консоль.
        /// </remarks>
        [Test]
        public void Resolve_RefusesActionWithoutClips()
        {
            CombatCatalog combat = CatalogWithKatana();
            CombatAnimationCatalog presentation = PresentationWithStrikeClip("KatanaStrike1");
            VisibleCombatAction dodge = new VisibleCombatAction((ushort)CombatActionId.Dodge, 0, 1u, 0u, false);

            Assert.That(
                ActionClips.TryResolve(combat, presentation, KATANA_WEAPON_ID, dodge, out string _, out int _),
                Is.False);
        }

        [Test]
        public void Resolve_RefusesUnknownWeapon()
        {
            CombatCatalog combat = CatalogWithKatana();
            CombatAnimationCatalog presentation = PresentationWithStrikeClip("KatanaStrike1");

            Assert.That(
                ActionClips.TryResolve(combat, presentation, 77, Strike(0), out string _, out int _),
                Is.False);
        }

        /// <remarks>
        /// Проверок настоящего каталога на клипы здесь больше нет: удары катаны считаются
        /// кодом, и их проверяет <c>StrikeMotionTests</c>. Правила выбора клипа остались —
        /// клипы никуда не делись, просто ими показывается не удар, а то, что удобнее
        /// нарисовать целиком.
        /// </remarks>
        /// <remarks>
        /// Номер способности по сети не едет — едет номер слота, и разложить его обратно
        /// можно только набором этого игрока. Проверка идёт по <b>второму</b> слоту нарочно:
        /// с первым ошибка «взяли не тот слот» не видна вовсе.
        /// </remarks>
        [Test]
        public void ResolveMotion_TakesAbilityFromSlotAndLengthFromItsDefinition()
        {
            CombatCatalog combat = CatalogWithKatana();
            CombatAnimationCatalog presentation = PresentationWithAbilityMotion();

            bool resolved = ActionClips.TryResolveMotion(
                combat,
                presentation,
                KATANA_WEAPON_ID,
                Loadout(),
                Ability(1),
                out StrikeMotionData motion,
                out int phaseDurationTicks);

            Assert.That(resolved, Is.True);
            Assert.That(motion, Is.Not.Null);
            Assert.That(phaseDurationTicks, Is.EqualTo(ABILITY_WINDUP_TICKS));
        }

        /// <remarks>
        /// <b>Главная проверка всего захода.</b> Способности динамические: игрок сам решает,
        /// какую поставить в какой слот, и порядок definition в каталоге про его выбор
        /// не говорит ничего. Здесь набор задан обратным каталогу — рисунок обязан прийти
        /// из слота, а не из списка. Выведи отображение набор из каталога, и на чужом
        /// персонаже оно рисовало бы свою способность вместо применённой.
        /// </remarks>
        [Test]
        public void ResolveMotion_FollowsPlayerSlotsRatherThanCatalogOrder()
        {
            CombatCatalog combat = CatalogWithKatana();
            CombatAnimationCatalog presentation = PresentationWithAbilityMotion();
            AbilitySlots swapped = new AbilitySlots(SecondAbility(), FirstAbility(), null);

            bool resolved = ActionClips.TryResolveMotion(
                combat,
                presentation,
                KATANA_WEAPON_ID,
                swapped,
                Ability(0),
                out StrikeMotionData _,
                out int phaseDurationTicks);

            Assert.That(resolved, Is.True);
            Assert.That(phaseDurationTicks, Is.EqualTo(ABILITY_WINDUP_TICKS));
        }

        /// <remarks>
        /// Фиксации у способности нет: последняя её фаза — отход, и именно с него поза
        /// отдаётся процедурной стойке. Спроси отображение фиксацию — и поза способности
        /// бросалась бы на одном кадре.
        /// </remarks>
        [Test]
        public void FinalPhase_IsRecoveryForAbilityAndFinishForStrike()
        {
            Assert.That(
                ActionClips.FinalPhaseOf((ushort)CombatActionId.Ability),
                Is.EqualTo(CombatActionPhase.Recovery));
            Assert.That(
                ActionClips.FinalPhaseOf((ushort)CombatActionId.Katana),
                Is.EqualTo(CombatActionPhase.Finish));
        }

        /// <remarks>
        /// Пустой слот — обычное состояние, а не ошибка: игрок вправе не ставить в него
        /// ничего, и до приезда набора зритель видит ровно такие слоты.
        /// </remarks>
        [Test]
        public void ResolveMotion_RefusesEmptyAbilitySlot()
        {
            CombatCatalog combat = CatalogWithKatana();
            CombatAnimationCatalog presentation = PresentationWithAbilityMotion();

            Assert.That(
                ActionClips.TryResolveMotion(
                    combat,
                    presentation,
                    KATANA_WEAPON_ID,
                    Loadout(),
                    Ability(2),
                    out StrikeMotionData _,
                    out int _),
                Is.False);
        }

        private static VisibleCombatAction Ability(byte slot)
        {
            return new VisibleCombatAction(
                (ushort)CombatActionId.Ability,
                slot,
                1u,
                0u,
                false,
                (byte)CombatActionPhase.Windup);
        }

        /// <summary>Набор игрока: первый слот без рисунка, второй с рисунком, третий пустой.</summary>
        private static AbilitySlots Loadout()
        {
            return new AbilitySlots(FirstAbility(), SecondAbility(), null);
        }

        private static AbilityDefinition FirstAbility()
        {
            return AbilityDefinition.Create(1, CombatAnimationDefinition.Create(8), new SelfCombatTargetingData());
        }

        private static AbilityDefinition SecondAbility()
        {
            return AbilityDefinition.Create(
                SECOND_ABILITY_ID,
                CombatAnimationDefinition.Create(SECOND_ABILITY_ANIMATION_ID),
                0,
                1,
                ABILITY_WINDUP_TICKS,
                ABILITY_ACTIVE_TICKS,
                ABILITY_RECOVERY_TICKS,
                new SelfCombatTargetingData());
        }

        private static CombatAnimationCatalog PresentationWithAbilityMotion()
        {
            StrikePose from = new StrikePose(new Vector3(-0.35f, 0.82f, 0.52f), Vector3.down);
            StrikePose to = new StrikePose(new Vector3(0.3f, 1.1f, 0.6f), Vector3.forward);
            StrikePhaseMotion phase = new StrikePhaseMotion(from, to, Vector3.zero, Vector3.zero);

            CombatAnimationCatalog catalog = ScriptableObject.CreateInstance<CombatAnimationCatalog>();

            catalog.ApplyAnimationsForAuthoring(new List<CombatAnimation>
            {
                new CombatAnimation(CombatAnimationDefinition.Create(SECOND_ABILITY_ANIMATION_ID), new StrikeMotionData(phase, phase, phase))
            });

            return catalog;
        }

        private static VisibleCombatAction Strike(byte comboIndex)
        {
            return new VisibleCombatAction((ushort)CombatActionId.Katana, comboIndex, 1u, 0u, false);
        }

        private static CombatCatalog CatalogWithKatana()
        {
            CombatActionTiming strike = new CombatActionTiming(
                CombatAnimationDefinition.Create(STRIKE_ANIMATION_ID),
                WINDUP_TICKS,
                ACTIVE_TICKS,
                RECOVERY_TICKS,
                0);

            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();

            catalog.ApplyDefinitionsForAuthoring(new CombatCatalogData(
                null,
                null,
                null,
                null,
                null,
                new List<WeaponDefinition> { MeleeWeaponDefinition.Create(KATANA_WEAPON_ID, strike) },
                null));

            return catalog;
        }

        private static CombatAnimationCatalog PresentationWithStrikeClip(string stateName)
        {
            CombatAnimationCatalog catalog = ScriptableObject.CreateInstance<CombatAnimationCatalog>();

            catalog.ApplyAnimationsForAuthoring(new List<CombatAnimation>
            {
                new CombatAnimation(CombatAnimationDefinition.Create(STRIKE_ANIMATION_ID), stateName)
            });

            return catalog;
        }

    }
}
