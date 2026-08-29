using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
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
        private const ushort STRIKE_CUE_ID = 1;
        private const int WINDUP_TICKS = 4;
        private const int ACTIVE_TICKS = 2;
        private const int RECOVERY_TICKS = 6;

        [Test]
        public void Resolve_TakesStateFromCueAndLengthFromCombatCatalog()
        {
            CombatCatalog combat = CatalogWithKatana();
            CombatPresentationCatalog presentation = PresentationWithStrikeClip("KatanaStrike1");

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
        /// Cue без имени состояния — это «клипа ещё нет», обычное состояние для ударов
        /// связки, которых пока не нарисовали. Ответ на такое — отказ, а не пустое имя
        /// в аниматоре.
        /// </remarks>
        [Test]
        public void Resolve_RefusesCueWithoutClip()
        {
            CombatCatalog combat = CatalogWithKatana();
            CombatPresentationCatalog presentation = PresentationWithStrikeClip(string.Empty);

            Assert.That(
                ActionClips.TryResolve(combat, presentation, KATANA_WEAPON_ID, Strike(0), out string _, out int _),
                Is.False);
        }

        [Test]
        public void Resolve_RefusesComboIndexBeyondWeaponActions()
        {
            CombatCatalog combat = CatalogWithKatana();
            CombatPresentationCatalog presentation = PresentationWithStrikeClip("KatanaStrike1");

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
            CombatPresentationCatalog presentation = PresentationWithStrikeClip("KatanaStrike1");
            VisibleCombatAction dodge = new VisibleCombatAction((ushort)CombatActionId.Dodge, 0, 1u, 0u, false);

            Assert.That(
                ActionClips.TryResolve(combat, presentation, KATANA_WEAPON_ID, dodge, out string _, out int _),
                Is.False);
        }

        [Test]
        public void Resolve_RefusesUnknownWeapon()
        {
            CombatCatalog combat = CatalogWithKatana();
            CombatPresentationCatalog presentation = PresentationWithStrikeClip("KatanaStrike1");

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
        private static VisibleCombatAction Strike(byte comboIndex)
        {
            return new VisibleCombatAction((ushort)CombatActionId.Katana, comboIndex, 1u, 0u, false);
        }

        private static CombatCatalog CatalogWithKatana()
        {
            CombatActionTiming strike = new CombatActionTiming(
                STRIKE_CUE_ID,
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
                new List<WeaponDefinition> { new WeaponDefinition(KATANA_WEAPON_ID, strike) },
                null));

            return catalog;
        }

        private static CombatPresentationCatalog PresentationWithStrikeClip(string stateName)
        {
            CombatPresentationCatalog catalog = ScriptableObject.CreateInstance<CombatPresentationCatalog>();

            catalog.ApplyCuesForAuthoring(new List<CombatPresentationCue>
            {
                new CombatPresentationCue(STRIKE_CUE_ID, stateName)
            });

            return catalog;
        }

    }
}
