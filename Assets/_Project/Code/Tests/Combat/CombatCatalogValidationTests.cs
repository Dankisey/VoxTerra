using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using NUnit.Framework;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Фикстуры проверяют, что валидатор и хэш ловят именно те поломки, ради которых написаны.</summary>
    [TestFixture]
    public sealed class CombatCatalogValidationTests
    {
        private readonly List<string> _errors = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _errors.Clear();
        }

        [Test]
        public void Validate_CompleteCatalog_Passes()
        {
            Assert.That(CombatCatalogValidation.TryValidate(ValidCatalog(), CombatAimParams.Default, _errors), Is.True, JoinErrors());
        }

        [Test]
        public void Validate_M5Baseline_Passes()
        {
            Assert.That(CombatCatalogValidation.TryValidate(CombatCatalogDefaults.CreateM5Baseline(), CombatAimParams.Default, _errors), Is.True, JoinErrors());
        }

        [Test]
        public void Validate_DuplicateAbilityId_Fails()
        {
            CombatCatalogData data = new CombatCatalogData(
                new[]
                {
                    new AbilityDefinition(1, 1, new SelfCombatTargetingData(), new DamageCombatEffectData(10f, 1)),
                    new AbilityDefinition(1, 1, new SelfCombatTargetingData(), new DamageCombatEffectData(20f, 1))
                },
                new StatusDefinition[0],
                new[] { new StatDefinition(1, 100f) },
                new[] { new DamageTypeDefinition(1) },
                new[] { new CombatAnimationDefinition(1), new CombatAnimationDefinition(2), new CombatAnimationDefinition(3) },
                new[] { new WeaponDefinition(1, new CombatActionTiming(2, 4, 2, 6, 4)) },
                new[] { new ProjectileDefinition(1, 3, 10f, -1f, 0.1f, new DamageCombatEffectData(10f, 1)) });

            Assert.That(CombatCatalogValidation.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("идентификатор уже занят"));
        }

        [Test]
        public void Validate_LostManagedReference_Fails()
        {
            CombatCatalogData data = new CombatCatalogData(
                new[] { new AbilityDefinition(1, 1, null, new CombatEffectData[] { null }) },
                new StatusDefinition[0],
                new[] { new StatDefinition(1, 100f) },
                new[] { new DamageTypeDefinition(1) },
                new[] { new CombatAnimationDefinition(1), new CombatAnimationDefinition(2), new CombatAnimationDefinition(3) },
                new[] { new WeaponDefinition(1, new CombatActionTiming(2, 4, 2, 6, 4)) },
                new[] { new ProjectileDefinition(1, 3, 10f, -1f, 0.1f, new DamageCombatEffectData(10f, 1)) });

            Assert.That(CombatCatalogValidation.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("targeting не задан или потерян"));
            Assert.That(JoinErrors(), Does.Contain("эффект 0 потерян или не задан"));
        }

        [Test]
        public void Validate_UnknownStatReference_Fails()
        {
            CombatCatalogData data = new CombatCatalogData(
                new[] { new AbilityDefinition(1, 1, new SelfCombatTargetingData(), new ModifyStatCombatEffectData(999, 1f, 1f, 30)) },
                new StatusDefinition[0],
                new[] { new StatDefinition(1, 100f) },
                new[] { new DamageTypeDefinition(1) },
                new[] { new CombatAnimationDefinition(1), new CombatAnimationDefinition(2), new CombatAnimationDefinition(3) },
                new[] { new WeaponDefinition(1, new CombatActionTiming(2, 4, 2, 6, 4)) },
                new[] { new ProjectileDefinition(1, 3, 10f, -1f, 0.1f, new DamageCombatEffectData(10f, 1)) });

            Assert.That(CombatCatalogValidation.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("неизвестный стат 999"));
        }

        [Test]
        public void Validate_InvalidActionPhases_Fails()
        {
            CombatCatalogData data = new CombatCatalogData(
                new[] { new AbilityDefinition(1, 1, new SelfCombatTargetingData(), new DamageCombatEffectData(10f, 1)) },
                new StatusDefinition[0],
                new[] { new StatDefinition(1, 100f) },
                new[] { new DamageTypeDefinition(1) },
                new[] { new CombatAnimationDefinition(1), new CombatAnimationDefinition(2), new CombatAnimationDefinition(3) },
                // Ноль активных тиков — неверные фазы; окно продолжения 9 при фиксации 7 —
                // следующий удар начался бы раньше, чем персонаж пришёл в финальную позу.
                new[] { new WeaponDefinition(1, new CombatActionTiming(2, 4, 0, 6, 7, 9, null)) },
                new[] { new ProjectileDefinition(1, 3, 10f, -1f, 0.1f, new DamageCombatEffectData(10f, 1)) });

            Assert.That(CombatCatalogValidation.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("неверные фазы"));
            Assert.That(JoinErrors(), Does.Contain("окно продолжения вне фиксации"));
        }

        [Test]
        public void Validate_StatusCycle_Fails()
        {
            CombatCatalogData data = new CombatCatalogData(
                new[] { new AbilityDefinition(1, 1, new SelfCombatTargetingData(), new DamageCombatEffectData(10f, 1)) },
                new[]
                {
                    new StatusDefinition(1, 1, 30, 1, new ApplyStatusCombatEffectData(2)),
                    new StatusDefinition(2, 1, 30, 1, new ApplyStatusCombatEffectData(1))
                },
                new[] { new StatDefinition(1, 100f) },
                new[] { new DamageTypeDefinition(1) },
                new[] { new CombatAnimationDefinition(1), new CombatAnimationDefinition(2), new CombatAnimationDefinition(3) },
                new[] { new WeaponDefinition(1, new CombatActionTiming(2, 4, 2, 6, 4)) },
                new[] { new ProjectileDefinition(1, 3, 10f, -1f, 0.1f, new DamageCombatEffectData(10f, 1)) });

            Assert.That(CombatCatalogValidation.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("циклическая ссылка"));
        }

        [Test]
        public void Hash_ListOrderDoesNotChangeHash()
        {
            CombatCatalogData first = ValidCatalog();
            CombatCatalogData second = new CombatCatalogData(
                new[]
                {
                    new AbilityDefinition(2, 1, new SelfCombatTargetingData(), new DamageCombatEffectData(5f, 1)),
                    new AbilityDefinition(1, 1, new SelfCombatTargetingData(), new DamageCombatEffectData(10f, 1))
                },
                new StatusDefinition[0],
                new[] { new StatDefinition(2, 10f), new StatDefinition(1, 100f) },
                new[] { new DamageTypeDefinition(1) },
                new[] { new CombatAnimationDefinition(3), new CombatAnimationDefinition(2), new CombatAnimationDefinition(1) },
                new[]
                {
                    new WeaponDefinition(2, new CombatActionTiming(2, 6, 2, 6, 4, new DamageCombatEffectData(5f, 1))),
                    new WeaponDefinition(1, new CombatActionTiming(2, 4, 2, 6, 4, new DamageCombatEffectData(10f, 1)))
                },
                new[] { new ProjectileDefinition(1, 3, 10f, -1f, 0.1f, new DamageCombatEffectData(10f, 1)) });

            Assert.That(CombatContentHash.Compute(second, CombatAimParams.Default), Is.EqualTo(CombatContentHash.Compute(first, CombatAimParams.Default)));
        }

        [Test]
        public void Hash_SimulationValueChangesHash()
        {
            CombatCatalogData first = ValidCatalog();
            CombatCatalogData changed = new CombatCatalogData(
                new[]
                {
                    new AbilityDefinition(1, 1, new SelfCombatTargetingData(), new DamageCombatEffectData(11f, 1)),
                    new AbilityDefinition(2, 1, new SelfCombatTargetingData(), new DamageCombatEffectData(5f, 1))
                },
                new StatusDefinition[0],
                new[] { new StatDefinition(1, 100f), new StatDefinition(2, 10f) },
                new[] { new DamageTypeDefinition(1) },
                new[] { new CombatAnimationDefinition(1), new CombatAnimationDefinition(2), new CombatAnimationDefinition(3) },
                new[]
                {
                    new WeaponDefinition(1, new CombatActionTiming(2, 4, 2, 6, 4, new DamageCombatEffectData(10f, 1))),
                    new WeaponDefinition(2, new CombatActionTiming(2, 6, 2, 6, 4, new DamageCombatEffectData(5f, 1)))
                },
                new[] { new ProjectileDefinition(1, 3, 10f, -1f, 0.1f, new DamageCombatEffectData(10f, 1)) });

            Assert.That(CombatContentHash.Compute(changed, CombatAimParams.Default), Is.Not.EqualTo(CombatContentHash.Compute(first, CombatAimParams.Default)));
        }

        private static CombatCatalogData ValidCatalog()
        {
            return new CombatCatalogData(
                new[]
                {
                    new AbilityDefinition(1, 1, new SelfCombatTargetingData(), new DamageCombatEffectData(10f, 1)),
                    new AbilityDefinition(2, 1, new SelfCombatTargetingData(), new DamageCombatEffectData(5f, 1))
                },
                new StatusDefinition[0],
                new[] { new StatDefinition(1, 100f), new StatDefinition(2, 10f) },
                new[] { new DamageTypeDefinition(1) },
                new[] { new CombatAnimationDefinition(1), new CombatAnimationDefinition(2), new CombatAnimationDefinition(3) },
                new[]
                {
                    new WeaponDefinition(1, new CombatActionTiming(2, 4, 2, 6, 4, new DamageCombatEffectData(10f, 1))),
                    new WeaponDefinition(2, new CombatActionTiming(2, 6, 2, 6, 4, new DamageCombatEffectData(5f, 1)))
                },
                new[] { new ProjectileDefinition(1, 3, 10f, -1f, 0.1f, new DamageCombatEffectData(10f, 1)) });
        }

        private string JoinErrors()
        {
            return string.Join("\n", _errors);
        }
    }
}
