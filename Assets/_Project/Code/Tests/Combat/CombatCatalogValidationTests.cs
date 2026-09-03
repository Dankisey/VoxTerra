using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using NUnit.Framework;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Фикстуры проверяют, что валидатор и хэш ловят именно те поломки, ради которых написаны.</summary>
    /// <remarks>
    /// Определения здесь собираются фабриками <c>Create</c>, а не конструкторами: это
    /// ScriptableObject, и создать их иначе нельзя. Связаны они ссылками, поэтому каждая
    /// фикстура сначала заводит анимации, тип урона и статы, а потом уже то, что на них
    /// ссылается.
    /// </remarks>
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
            Fixture fixture = new Fixture();
            CombatCatalogData data = fixture.Build(
                new[]
                {
                    fixture.Ability(1, 10f),
                    fixture.Ability(1, 20f)
                },
                new StatusDefinition[0]);

            Assert.That(CombatCatalogValidation.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("идентификатор уже занят"));
        }

        [Test]
        public void Validate_LostManagedReference_Fails()
        {
            Fixture fixture = new Fixture();
            AbilityDefinition broken = AbilityDefinition.Create(1, fixture.FirstAnimation, null, new CombatEffectData[] { null });
            CombatCatalogData data = fixture.Build(new[] { broken }, new StatusDefinition[0]);

            Assert.That(CombatCatalogValidation.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("targeting не задан или потерян"));
            Assert.That(JoinErrors(), Does.Contain("эффект 0 потерян или не задан"));
        }

        /// <remarks>
        /// Ссылка есть, но её ассет не перечислен в каталоге — то есть для сети он
        /// не существует. Раньше эту же поломку изображали выдуманным номером стата,
        /// но номеров в конфигах больше нет, а дыра осталась той же.
        /// </remarks>
        [Test]
        public void Validate_ReferenceOutsideCatalog_Fails()
        {
            Fixture fixture = new Fixture();
            StatDefinition orphan = StatDefinition.Create(999, CombatStatKind.None, 1f);
            AbilityDefinition ability = AbilityDefinition.Create(
                1,
                fixture.FirstAnimation,
                new SelfCombatTargetingData(),
                new ModifyStatCombatEffectData(orphan, 1f, 1f, 30));

            CombatCatalogData data = fixture.Build(new[] { ability }, new StatusDefinition[0]);

            Assert.That(CombatCatalogValidation.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("не перечислен в каталоге"));
        }

        [Test]
        public void Validate_MissingReference_Fails()
        {
            Fixture fixture = new Fixture();
            AbilityDefinition ability = AbilityDefinition.Create(
                1,
                fixture.FirstAnimation,
                new SelfCombatTargetingData(),
                new DamageCombatEffectData(10f, null));

            CombatCatalogData data = fixture.Build(new[] { ability }, new StatusDefinition[0]);

            Assert.That(CombatCatalogValidation.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("не задана ссылка на тип урона"));
        }

        [Test]
        public void Validate_InvalidActionPhases_Fails()
        {
            Fixture fixture = new Fixture();

            // Ноль активных тиков — неверные фазы; окно продолжения 9 при фиксации 7 —
            // следующий удар начался бы раньше, чем персонаж пришёл в финальную позу.
            MeleeWeaponDefinition weapon = MeleeWeaponDefinition.Create(
                1,
                new CombatActionTiming(fixture.SecondAnimation, 4, 0, 6, 7, 9, null));

            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new StatusDefinition[0],
                new WeaponDefinition[] { weapon });

            Assert.That(CombatCatalogValidation.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("неверные фазы"));
            Assert.That(JoinErrors(), Does.Contain("окно продолжения вне фиксации"));
        }

        [Test]
        public void Validate_StatusCycle_Fails()
        {
            Fixture fixture = new Fixture();
            StatusDefinition first = StatusDefinition.Create(1, fixture.FirstAnimation, 30, 1);
            StatusDefinition second = StatusDefinition.Create(2, fixture.FirstAnimation, 30, 1, new ApplyStatusCombatEffectData(first));
            StatusDefinition looping = StatusDefinition.Create(1, fixture.FirstAnimation, 30, 1, new ApplyStatusCombatEffectData(second));

            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new[] { looping, second });

            Assert.That(CombatCatalogValidation.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("циклическая ссылка"));
        }

        [Test]
        public void Hash_ListOrderDoesNotChangeHash()
        {
            Fixture fixture = new Fixture();
            CombatCatalogData first = fixture.Build(
                new[] { fixture.Ability(1, 10f), fixture.Ability(2, 5f) },
                new StatusDefinition[0]);

            CombatCatalogData second = fixture.Build(
                new[] { fixture.Ability(2, 5f), fixture.Ability(1, 10f) },
                new StatusDefinition[0]);

            Assert.That(
                CombatContentHash.Compute(second, CombatAimParams.Default),
                Is.EqualTo(CombatContentHash.Compute(first, CombatAimParams.Default)));
        }

        [Test]
        public void Hash_SimulationValueChangesHash()
        {
            Fixture fixture = new Fixture();
            CombatCatalogData first = fixture.Build(
                new[] { fixture.Ability(1, 10f), fixture.Ability(2, 5f) },
                new StatusDefinition[0]);

            CombatCatalogData changed = fixture.Build(
                new[] { fixture.Ability(1, 11f), fixture.Ability(2, 5f) },
                new StatusDefinition[0]);

            Assert.That(
                CombatContentHash.Compute(changed, CombatAimParams.Default),
                Is.Not.EqualTo(CombatContentHash.Compute(first, CombatAimParams.Default)));
        }

        private static CombatCatalogData ValidCatalog()
        {
            Fixture fixture = new Fixture();

            return fixture.Build(
                new[] { fixture.Ability(1, 10f), fixture.Ability(2, 5f) },
                new StatusDefinition[0]);
        }

        private string JoinErrors()
        {
            return string.Join("\n", _errors);
        }

        /// <summary>Минимальный связный каталог, вокруг которого фикстуры ломают что-то одно.</summary>
        private sealed class Fixture
        {
            public readonly CombatAnimationDefinition FirstAnimation = CombatAnimationDefinition.Create(1);
            public readonly CombatAnimationDefinition SecondAnimation = CombatAnimationDefinition.Create(2);
            public readonly CombatAnimationDefinition ThirdAnimation = CombatAnimationDefinition.Create(3);
            public readonly DamageTypeDefinition Physical = DamageTypeDefinition.Create(1);
            public readonly StatDefinition FirstStat = StatDefinition.Create(1, CombatStatKind.None, 100f);
            public readonly StatDefinition SecondStat = StatDefinition.Create(2, CombatStatKind.None, 10f);

            public AbilityDefinition Ability(ushort id, float damage)
            {
                return AbilityDefinition.Create(
                    id,
                    FirstAnimation,
                    new SelfCombatTargetingData(),
                    new DamageCombatEffectData(damage, Physical));
            }

            public CombatCatalogData Build(
                IReadOnlyList<AbilityDefinition> abilities,
                IReadOnlyList<StatusDefinition> statuses,
                IReadOnlyList<WeaponDefinition> weapons = null)
            {
                ProjectileDefinition arrow = ProjectileDefinition.Create(
                    1,
                    ThirdAnimation,
                    10f,
                    -1f,
                    0.1f,
                    new DamageCombatEffectData(10f, Physical));

                return new CombatCatalogData(
                    abilities,
                    statuses,
                    new[] { FirstStat, SecondStat },
                    new[] { Physical },
                    new[] { FirstAnimation, SecondAnimation, ThirdAnimation },
                    weapons ?? DefaultWeapons(),
                    new[] { arrow });
            }

            private IReadOnlyList<WeaponDefinition> DefaultWeapons()
            {
                return new WeaponDefinition[]
                {
                    MeleeWeaponDefinition.Create(
                        1,
                        new CombatActionTiming(SecondAnimation, 4, 2, 6, 4, new DamageCombatEffectData(10f, Physical))),
                    MeleeWeaponDefinition.Create(
                        2,
                        new CombatActionTiming(SecondAnimation, 6, 2, 6, 4, new DamageCombatEffectData(5f, Physical)))
                };
            }
        }
    }
}
