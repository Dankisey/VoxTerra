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
    public sealed class ActionMotionFinderTests
    {
        private const ushort KATANA_WEAPON_ID = 1;
        private const int WINDUP_TICKS = 4;
        private const int ACTIVE_TICKS = 2;
        private const int RECOVERY_TICKS = 6;
        private const int NO_FINISH_TICKS = 0;
        private const ushort STRIKE_ID = 101;

        private const ushort SECOND_ABILITY_ID = 20;
        private const ushort SECOND_ABILITY_ANIMATION_ID = 9;
        private const int ABILITY_WINDUP_TICKS = 5;
        private const int ABILITY_ACTIVE_TICKS = 3;
        private const int ABILITY_RECOVERY_TICKS = 11;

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
        public void FindMotion_TakesAbilityFromSlotAndLengthFromItsDefinition()
        {
            AbilityDefinition ability = SecondAbility();
            CombatCatalog combat = CatalogWith(Katana());
            ActionPresentationCatalog presentation = PresentationWithAbilityMotion(ability);

            bool resolved = ActionMotionFinder.TryFindMotion(
                combat,
                presentation,
                KATANA_WEAPON_ID,
                Loadout(ability),
                Ability(1),
                out StrikeMotionData motion,
                out int phaseDurationTicks
            );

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
        public void FindMotion_FollowsPlayerSlotsRatherThanCatalogOrder()
        {
            AbilityDefinition ability = SecondAbility();
            CombatCatalog combat = CatalogWith(Katana());
            ActionPresentationCatalog presentation = PresentationWithAbilityMotion(ability);
            AbilitySlots swapped = new AbilitySlots(ability, FirstAbility(), null);

            bool resolved = ActionMotionFinder.TryFindMotion(
                combat,
                presentation,
                KATANA_WEAPON_ID,
                swapped,
                Ability(0),
                out StrikeMotionData _,
                out int phaseDurationTicks
            );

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
                ActionMotionFinder.FinalPhaseOf((ushort)CombatActionId.Ability),
                Is.EqualTo(CombatActionPhase.Recovery)
            );
            Assert.That(
                ActionMotionFinder.FinalPhaseOf((ushort)CombatActionId.Katana),
                Is.EqualTo(CombatActionPhase.Finish)
            );
        }

        /// <remarks>
        /// Пустой слот — обычное состояние, а не ошибка: игрок вправе не ставить в него
        /// ничего, и до приезда набора зритель видит ровно такие слоты.
        /// </remarks>
        [Test]
        public void FindMotion_RefusesEmptyAbilitySlot()
        {
            AbilityDefinition ability = SecondAbility();
            CombatCatalog combat = CatalogWith(Katana());
            ActionPresentationCatalog presentation = PresentationWithAbilityMotion(ability);

            Assert.That(
                ActionMotionFinder.TryFindMotion(
                    combat,
                    presentation,
                    KATANA_WEAPON_ID,
                    Loadout(ability),
                    Ability(2),
                    out StrikeMotionData _,
                    out int _
                ),
                Is.False
            );
        }

        private static VisibleCombatAction Ability(byte slot)
        {
            return new VisibleCombatAction(
                (ushort)CombatActionId.Ability,
                slot,
                1u,
                0u,
                false,
                (byte)CombatActionPhase.Windup
            );
        }

        /// <summary>Набор игрока: первый слот без рисунка, второй с рисунком, третий пустой.</summary>
        /// <remarks>
        /// Способность передаётся тем же экземпляром, что лёг в каталог отображения: поза
        /// ищется по ссылке на ассет, а не по номеру, и второй такой же объект для поиска
        /// уже чужой.
        /// </remarks>
        private static AbilitySlots Loadout(AbilityDefinition drawn)
        {
            return new AbilitySlots(FirstAbility(), drawn, null);
        }

        private static AbilityDefinition FirstAbility()
        {
            return AbilityDefinition.Create(1, new SelfCombatTargetingData());
        }

        private static AbilityDefinition SecondAbility()
        {
            return AbilityDefinition.Create(SECOND_ABILITY_ID, new SelfCombatTargetingData())
                .WithCooldownTicks(0)
                .WithMaxCharges(1)
                .WithWindupTicks(ABILITY_WINDUP_TICKS)
                .WithActiveTicks(ABILITY_ACTIVE_TICKS)
                .WithRecoveryTicks(ABILITY_RECOVERY_TICKS);
        }

        private static ActionPresentationCatalog PresentationWithAbilityMotion(AbilityDefinition ability)
        {
            StrikePose from = new StrikePose(new Vector3(-0.35f, 0.82f, 0.52f), Vector3.down);
            StrikePose to = new StrikePose(new Vector3(0.3f, 1.1f, 0.6f), Vector3.forward);
            StrikePhaseMotion phase = new StrikePhaseMotion(from, to, Vector3.zero, Vector3.zero);

            ActionPresentationCatalog catalog = ScriptableObject.CreateInstance<ActionPresentationCatalog>();

            catalog.ApplyForAuthoring(new[]
            {
                ActionPresentation.Create(ability, StrikeAnimation.Create(new StrikeMotionData(phase, phase, phase)))
            });

            return catalog;
        }

        private static VisibleCombatAction Strike(byte comboIndex)
        {
            return new VisibleCombatAction((ushort)CombatActionId.Katana, comboIndex, 1u, 0u, false);
        }

        /// <summary>Катана теста: одно оружие, на которое ссылаются оба каталога.</summary>
        private static MeleeWeaponDefinition Katana()
        {
            CombatActionDefinition strike = CombatActionDefinition.Create(STRIKE_ID)
                .WithWindupTicks(WINDUP_TICKS)
                .WithActiveTicks(ACTIVE_TICKS)
                .WithRecoveryTicks(RECOVERY_TICKS)
                .WithFinishTicks(NO_FINISH_TICKS);

            return MeleeWeaponDefinition.Create(KATANA_WEAPON_ID, new ComboStrike(strike, NO_FINISH_TICKS));
        }

        private static CombatCatalog CatalogWith(MeleeWeaponDefinition katana)
        {
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();

            catalog.ApplyDefinitionsForAuthoring(new CombatCatalogData(
                null,
                null,
                null,
                null,
                new List<WeaponDefinition> { katana },
                null
            ));

            return catalog;
        }

    }
}
