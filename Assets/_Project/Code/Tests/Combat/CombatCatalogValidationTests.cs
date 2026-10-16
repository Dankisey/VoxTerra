using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <remarks>
    /// Определения связаны ссылками, поэтому каждая фикстура сначала заводит анимации, тип урона
    /// и статы, а потом то, что на них ссылается.
    /// </remarks>
    [TestFixture]
    public sealed class CombatCatalogValidationTests
    {
        private const ushort ALIAS_ACTION_ID = 501;
        private const ushort ALIAS_WEAPON_ID = 1;
        private const int ALIAS_ACTIVE_TICKS = 3;
        private const int AT_ACTIVE_START = 0;
        private const int NO_CONTINUE_WINDOW = 0;
        private const float ALIAS_HEAL = 1f;

        private readonly List<string> _errors = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _errors.Clear();
        }

        [Test]
        public void Validate_CompleteCatalog_Passes()
        {
            Assert.That(CombatCatalogValidator.TryValidate(ValidCatalog(), CombatAimParams.Default, _errors), Is.True, JoinErrors());
        }

        [Test]
        public void Validate_Baseline_Passes()
        {
            Assert.That(CombatCatalogValidator.TryValidate(CombatCatalogDefaults.CreateBaseline(), CombatAimParams.Default, _errors), Is.True, JoinErrors());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Validate_WeaponActionWithTheRightIdButDifferentPhasesOutsideCatalog_Fails(bool isBow)
        {
            ActionInstructionData heal = new ActionInstructionData(
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, AT_ACTIVE_START),
                new SelfCombatTargetingData(),
                new HealCombatEffectData(ALIAS_HEAL)
            );
            CombatActionDefinition listed = CombatActionDefinition.Create(ALIAS_ACTION_ID, heal);
            CombatActionDefinition alias = Object.Instantiate(listed).WithActiveTicks(ALIAS_ACTIVE_TICKS);
            WeaponDefinition correctWeapon = isBow
                ? (WeaponDefinition)BowWeaponDefinition.Create(ALIAS_WEAPON_ID, listed)
                : MeleeWeaponDefinition.Create(ALIAS_WEAPON_ID, new ComboStrike(listed, NO_CONTINUE_WINDOW));
            WeaponDefinition aliasedWeapon = isBow
                ? (WeaponDefinition)BowWeaponDefinition.Create(ALIAS_WEAPON_ID, alias)
                : MeleeWeaponDefinition.Create(ALIAS_WEAPON_ID, new ComboStrike(alias, NO_CONTINUE_WINDOW));

            try
            {
                CombatCatalogData correct = new CombatCatalogData(null, null, null, null, new[] { correctWeapon }, null)
                    .WithActions(listed);
                Assert.That(CombatCatalogValidator.TryValidate(correct, CombatAimParams.Default, _errors), Is.True, JoinErrors());

                CombatCatalogData broken = new CombatCatalogData(null, null, null, null, new[] { aliasedWeapon }, null)
                    .WithActions(listed);

                Assert.That(alias.Id, Is.EqualTo(listed.Id));
                Assert.That(alias.ActiveTicks, Is.Not.EqualTo(listed.ActiveTicks));
                Assert.That(CombatCatalogValidator.TryValidate(broken, CombatAimParams.Default, _errors), Is.False);
                Assert.That(JoinErrors(), Does.Contain("другой экземпляр вне каталога"));
            }
            finally
            {
                Object.DestroyImmediate(correctWeapon);
                Object.DestroyImmediate(aliasedWeapon);
                Object.DestroyImmediate(alias);
                Object.DestroyImmediate(listed);
            }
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
                new StatusDefinition[0]
            );

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("идентификатор уже занят"));
        }

        [Test]
        public void Validate_LostManagedReference_Fails()
        {
            Fixture fixture = new Fixture();
            AbilityDefinition broken = AbilityDefinition.Create(1, (CombatTargetingData)null, new CombatEffectData[] { null });
            CombatCatalogData data = fixture.Build(new[] { broken }, new StatusDefinition[0]);

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("targeting не задан или потерян"));
            Assert.That(JoinErrors(), Does.Contain("эффект 0 потерян или не задан"));
        }

        /// <remarks>Ассет, не перечисленный в каталоге, для сети не существует, даже если ссылка на него есть.</remarks>
        [Test]
        public void Validate_ReferenceOutsideCatalog_Fails()
        {
            Fixture fixture = new Fixture();
            StatDefinition orphan = StatDefinition.Create(999, CombatStatKind.None, 1f);
            StatusDefinition buff = StatusDefinition.Create(1, 30, 1)
                .WithLastingEffects(new ModifyStatLastingEffectData(orphan, 1f, 1f));
            AbilityDefinition ability = AbilityDefinition.Create(
                1,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(buff)
            );

            CombatCatalogData data = fixture.Build(new[] { ability }, new[] { buff });

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("ссылка на стат 999 не перечислена в каталоге"));
        }

        /// <remarks>Заполненной ссылки мало: зону вне списков каталога сервер не найдёт по номеру.</remarks>
        [Test]
        public void Validate_SpawnedZoneOutsideCatalog_Fails()
        {
            Fixture fixture = new Fixture();
            ZoneDefinition orphan = ZoneDefinition.Create(7, 2f, 1f, 30, 10);
            AbilityDefinition ability = AbilityDefinition.Create(
                1,
                new SelfCombatTargetingData(),
                new SpawnZoneCombatEffectData(orphan)
            );

            CombatCatalogData data = fixture.Build(new[] { ability }, new StatusDefinition[0]);

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("ссылка на зону 7 не перечислена в каталоге"));
        }

        /// <remarks>
        /// Ключ предсказания хранит номер снаряда в действии тремя битами: девятый снаряд получил бы
        /// ключ первого, и сервер подтвердил бы не ту стрелу.
        /// </remarks>
        [Test]
        public void Validate_AbilityWithMoreProjectilesThanPredictionKeysHold_Fails()
        {
            Fixture fixture = new Fixture();
            ProjectileDefinition knife = fixture.Knife();
            AbilityDefinition volley = AbilityWithProjectiles(knife, ProjectilePredictionKey.MAX_PROJECTILES_PER_ACTION + 1);
            CombatCatalogData data = fixture.Build(new[] { volley }, new StatusDefinition[0], extraProjectiles: new[] { knife });

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("снарядов больше, чем различает ключ предсказания"));
        }

        [Test]
        public void Validate_AbilityWithAsManyProjectilesAsPredictionKeysHold_Passes()
        {
            Fixture fixture = new Fixture();
            ProjectileDefinition knife = fixture.Knife();
            AbilityDefinition volley = AbilityWithProjectiles(knife, ProjectilePredictionKey.MAX_PROJECTILES_PER_ACTION);
            CombatCatalogData data = fixture.Build(new[] { volley }, new StatusDefinition[0], extraProjectiles: new[] { knife });

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.True, JoinErrors());
        }

        [Test]
        public void Validate_SpawnedZoneListedInCatalog_Passes()
        {
            Fixture fixture = new Fixture();
            ZoneDefinition zone = ZoneDefinition.Create(7, 2f, 1f, 30, 10);
            AbilityDefinition ability = AbilityDefinition.Create(
                1,
                new SelfCombatTargetingData(),
                new SpawnZoneCombatEffectData(zone)
            );

            CombatCatalogData data = fixture.Build(
                new[] { ability },
                new StatusDefinition[0],
                zones: new[] { zone });

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.True, JoinErrors());
        }

        /// <remarks>Объём выбирает цели для любых эффектов: способность с одним толчком молча не нашла бы никого.</remarks>
        [Test]
        public void Validate_TargetingVolumeOfZeroRadius_FailsWithoutDamageEffects()
        {
            Fixture fixture = new Fixture();
            CombatHitShapeDefinition flatVolume = new CombatHitShapeDefinition(
                CombatHitShapeType.YawSector,
                Vector3.zero,
                0f,
                1f,
                45f,
                0,
                1f
            );

            AbilityDefinition ability = AbilityDefinition.Create(
                1,
                new TargetsInVolumeCombatTargetingData(flatVolume),
                new KnockbackCombatEffectData(5f)
            );

            CombatCatalogData data = fixture.Build(new[] { ability }, new StatusDefinition[0]);

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("неверные размеры или множитель фигуры попадания"));
        }

        /// <remarks>Ошибка обязана называть всё, что ловит: иначе нулевой срок жизни ищут в скорости.</remarks>
        [Test]
        public void Validate_ProjectileWithoutLifetime_NamesLifetimeInError()
        {
            Fixture fixture = new Fixture();
            ProjectileDefinition endless = ProjectileDefinition.Create(
                2,
                10f,
                -1f,
                0.1f,
                new DamageCombatEffectData(10f, fixture.Physical)
            )
                .WithLifetimeTicks(0)
                .WithMaxSubstep(0.5f);

            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new StatusDefinition[0],
                extraProjectiles: new[] { endless });

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("срок жизни"));
        }

        [Test]
        public void Validate_MissingReference_Fails()
        {
            Fixture fixture = new Fixture();
            AbilityDefinition ability = AbilityDefinition.Create(
                1,
                new SelfCombatTargetingData(),
                new DamageCombatEffectData(10f, null)
            );

            CombatCatalogData data = fixture.Build(new[] { ability }, new StatusDefinition[0]);

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("не задана ссылка на тип урона"));
        }

        [Test]
        public void Validate_InvalidActionPhases_Fails()
        {
            Fixture fixture = new Fixture();

            // Ноль активных тиков — неверные фазы; окно продолжения длиннее фиксации —
            // следующий удар начался бы раньше, чем персонаж пришёл в финальную позу.
            CombatActionDefinition strike = CombatActionDefinition.Create(101)
                .WithWindupTicks(4)
                .WithActiveTicks(0)
                .WithRecoveryTicks(6)
                .WithFinishTicks(7);
            MeleeWeaponDefinition weapon = MeleeWeaponDefinition.Create(1, new ComboStrike(strike, 9));

            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new StatusDefinition[0],
                new WeaponDefinition[] { weapon });

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("неверные фазы"));
            Assert.That(JoinErrors(), Does.Contain("окно продолжения вне фиксации"));
        }

        [Test]
        public void Validate_StatusCycle_Fails()
        {
            Fixture fixture = new Fixture();
            StatusDefinition first = StatusDefinition.Create(1, 30, 1);
            StatusDefinition second = StatusDefinition.Create(2, 30, 1, new ApplyStatusCombatEffectData(first));
            StatusDefinition looping = StatusDefinition.Create(1, 30, 1, new ApplyStatusCombatEffectData(second));

            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new[] { looping, second });

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("циклическая ссылка"));
        }

        [Test]
        public void Validate_ParryWindowInAStatus_Passes()
        {
            Fixture fixture = new Fixture();
            EffectSetDefinition reply = EffectSetDefinition.Create(1, new StaggerCombatEffectData(30));
            StatusDefinition guarding = ParryStatus(1, reply);

            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new[] { guarding })
                .WithEffectSets(reply);

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.True, JoinErrors());
        }

        [Test]
        public void Validate_ParryReplyOutsideCatalog_Fails()
        {
            Fixture fixture = new Fixture();
            EffectSetDefinition forgotten = EffectSetDefinition.Create(1, new StaggerCombatEffectData(30));
            StatusDefinition guarding = ParryStatus(1, forgotten);
            AbilityDefinition parry = AbilityDefinition.Create(1, new SelfCombatTargetingData(), new ApplyStatusCombatEffectData(guarding));
            CombatCatalogData data = fixture.Build(new[] { parry }, new[] { guarding });

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("ответ парирования 1 не перечислена в каталоге"));
        }

        [Test]
        public void Validate_EffectSetIsCheckedLikeAnyEffectList()
        {
            Fixture fixture = new Fixture();
            EffectSetDefinition broken = EffectSetDefinition.Create(1, new StaggerCombatEffectData(0));
            CombatCatalogData data = fixture.Build(new[] { fixture.Ability(1, 10f) }, new StatusDefinition[0])
                .WithEffectSets(broken);

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("Набор эффектов 1: длительность stagger 0 должна быть положительной"));
        }

        [Test]
        public void Validate_ParryWithoutReply_Passes()
        {
            Fixture fixture = new Fixture();
            StatusDefinition guarding = ParryStatus(1, null);
            AbilityDefinition parry = AbilityDefinition.Create(1, new SelfCombatTargetingData(), new ApplyStatusCombatEffectData(guarding));
            CombatCatalogData data = fixture.Build(new[] { parry }, new[] { guarding });

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.True, JoinErrors());
        }

        /// <remarks>Пойманный удар снимает статус целиком, и второе окно ушло бы вместе с первым, ничего не поймав.</remarks>
        [Test]
        public void Validate_TwoParryWindowsInOneStatus_Fails()
        {
            Fixture fixture = new Fixture();
            StatusDefinition guarding = StatusDefinition.Create(1, 30, 1)
                .WithLastingEffects(new ParryWindowLastingEffectData(null), new ParryWindowLastingEffectData(null));
            CombatCatalogData data = fixture.Build(new[] { fixture.Ability(1, 10f) }, new[] { guarding });

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("больше одного окна парирования"));
        }

        [Test]
        public void Validate_StatusWithoutAnyEffects_Fails()
        {
            Fixture fixture = new Fixture();
            StatusDefinition empty = StatusDefinition.Create(1, 30, 1);
            CombatCatalogData data = fixture.Build(new[] { fixture.Ability(1, 10f) }, new[] { empty });

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("нет ни периодических, ни длящихся эффектов"));
        }

        [Test]
        public void Validate_StatusWithOnlyLastingEffects_Passes()
        {
            Fixture fixture = new Fixture();
            StatusDefinition hiding = StatusDefinition.Create(1, 30, 1)
                .WithLastingEffects(new InvisibilityLastingEffectData());
            CombatCatalogData data = fixture.Build(new[] { fixture.Ability(1, 10f) }, new[] { hiding });

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.True, JoinErrors());
        }

        [Test]
        public void Validate_DodgeFramesStatusOutsideCatalog_Fails()
        {
            Fixture fixture = new Fixture();
            StatusDefinition frames = InvulnerabilityStatus(1, 7);
            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new StatusDefinition[0],
                dodge: new DodgeDefinition().WithIframeStatus(frames)
            );

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("статус кадров неуязвимости 1 не перечислена в каталоге"));
        }

        [Test]
        public void Validate_DodgeFramesOutlivingTheDodge_Fails()
        {
            Fixture fixture = new Fixture();
            int longerThanDodge = DodgeDefinition.DEFAULT_DURATION_TICKS;
            StatusDefinition frames = InvulnerabilityStatus(1, longerThanDodge);
            CombatCatalogData data = fixture.Build(
                new[] { fixture.Ability(1, 10f) },
                new[] { frames },
                dodge: new DodgeDefinition().WithIframeStatus(frames)
            );

            Assert.That(CombatCatalogValidator.TryValidate(data, CombatAimParams.Default, _errors), Is.False);
            Assert.That(JoinErrors(), Does.Contain("кадры неуязвимости не могут длиться дольше самого рывка"));
        }

        [Test]
        public void Hash_LastingEffectContentChangesHash()
        {
            Fixture fixture = new Fixture();
            StatusDefinition shielding = StatusDefinition.Create(1, 30, 1)
                .WithLastingEffects(new InvulnerabilityLastingEffectData(true));
            StatusDefinition hiding = StatusDefinition.Create(1, 30, 1)
                .WithLastingEffects(new InvisibilityLastingEffectData());
            CombatCatalogData withShield = fixture.Build(new[] { fixture.Ability(1, 10f) }, new[] { shielding });
            CombatCatalogData withHiding = fixture.Build(new[] { fixture.Ability(1, 10f) }, new[] { hiding });

            Assert.That(
                CombatContentHash.Compute(withShield, CombatAimParams.Default),
                Is.Not.EqualTo(CombatContentHash.Compute(withHiding, CombatAimParams.Default))
            );
        }

        [Test]
        public void Hash_EffectSetContentChangesHash()
        {
            Fixture fixture = new Fixture();
            EffectSetDefinition stagger = EffectSetDefinition.Create(1, new StaggerCombatEffectData(30));
            EffectSetDefinition push = EffectSetDefinition.Create(1, new KnockbackCombatEffectData(8f));
            CombatCatalogData withStagger = fixture.Build(new[] { fixture.Ability(1, 10f) }, new StatusDefinition[0])
                .WithEffectSets(stagger);
            CombatCatalogData withPush = fixture.Build(new[] { fixture.Ability(1, 10f) }, new StatusDefinition[0])
                .WithEffectSets(push);

            Assert.That(
                CombatContentHash.Compute(withStagger, CombatAimParams.Default),
                Is.Not.EqualTo(CombatContentHash.Compute(withPush, CombatAimParams.Default))
            );
        }

        /// <remarks>Тот же эффект на входе и на пребывании — разный контент.</remarks>
        [Test]
        public void Hash_ZoneEffectMovedFromStayToEnterChangesHash()
        {
            Fixture fixture = new Fixture();
            ZoneDefinition onStay = ZoneDefinition.Create(7, 2f, 1f, 30, 10)
                .WithStayEffects(new DamageCombatEffectData(5f, fixture.Physical));
            ZoneDefinition onEnter = ZoneDefinition.Create(7, 2f, 1f, 30, 10)
                .WithEnterEffects(new DamageCombatEffectData(5f, fixture.Physical));
            CombatCatalogData withStay = fixture.Build(new[] { fixture.Ability(1, 10f) }, new StatusDefinition[0], zones: new[] { onStay });
            CombatCatalogData withEnter = fixture.Build(new[] { fixture.Ability(1, 10f) }, new StatusDefinition[0], zones: new[] { onEnter });

            Assert.That(
                CombatContentHash.Compute(withStay, CombatAimParams.Default),
                Is.Not.EqualTo(CombatContentHash.Compute(withEnter, CombatAimParams.Default))
            );
        }

        [Test]
        public void Hash_ListOrderDoesNotChangeHash()
        {
            Fixture fixture = new Fixture();
            CombatCatalogData first = fixture.Build(
                new[] { fixture.Ability(1, 10f), fixture.Ability(2, 5f) },
                new StatusDefinition[0]
            );

            CombatCatalogData second = fixture.Build(
                new[] { fixture.Ability(2, 5f), fixture.Ability(1, 10f) },
                new StatusDefinition[0]
            );

            Assert.That(
                CombatContentHash.Compute(second, CombatAimParams.Default),
                Is.EqualTo(CombatContentHash.Compute(first, CombatAimParams.Default))
            );
        }

        [Test]
        public void Hash_SimulationValueChangesHash()
        {
            Fixture fixture = new Fixture();
            CombatCatalogData first = fixture.Build(
                new[] { fixture.Ability(1, 10f), fixture.Ability(2, 5f) },
                new StatusDefinition[0]
            );

            CombatCatalogData changed = fixture.Build(
                new[] { fixture.Ability(1, 11f), fixture.Ability(2, 5f) },
                new StatusDefinition[0]
            );

            Assert.That(
                CombatContentHash.Compute(changed, CombatAimParams.Default),
                Is.Not.EqualTo(CombatContentHash.Compute(first, CombatAimParams.Default))
            );
        }

        /// <remarks>
        /// У очистки нет чисел: без своей метки она писалась бы в отпечаток как потерянный эффект,
        /// и клиент с пустой ссылкой на её месте сходился бы с сервером в хэше.
        /// </remarks>
        [Test]
        public void Hash_CleanseDiffersFromLostEffect()
        {
            Fixture fixture = new Fixture();
            AbilityDefinition cleanse = AbilityDefinition.Create(
                1,
                new SelfCombatTargetingData(),
                new CleanseCombatEffectData()
            );

            AbilityDefinition lost = AbilityDefinition.Create(
                1,
                new SelfCombatTargetingData(),
                new CombatEffectData[] { null });

            CombatCatalogData withCleanse = fixture.Build(new[] { cleanse }, new StatusDefinition[0]);
            CombatCatalogData withLostEffect = fixture.Build(new[] { lost }, new StatusDefinition[0]);

            Assert.That(
                CombatContentHash.Compute(withCleanse, CombatAimParams.Default),
                Is.Not.EqualTo(CombatContentHash.Compute(withLostEffect, CombatAimParams.Default))
            );
        }

        private static CombatCatalogData ValidCatalog()
        {
            Fixture fixture = new Fixture();

            return fixture.Build(
                new[] { fixture.Ability(1, 10f), fixture.Ability(2, 5f) },
                new StatusDefinition[0]
            );
        }

        private string JoinErrors()
        {
            return string.Join("\n", _errors);
        }

        private static StatusDefinition ParryStatus(ushort id, EffectSetDefinition reply)
        {
            return StatusDefinition.Create(id, 30, 1)
                .WithLastingEffects(new ParryWindowLastingEffectData(reply));
        }

        private static StatusDefinition InvulnerabilityStatus(ushort id, int durationTicks)
        {
            return StatusDefinition.Create(id, durationTicks, 1)
                .WithLastingEffects(new InvulnerabilityLastingEffectData(false));
        }

        private static AbilityDefinition AbilityWithProjectiles(ProjectileDefinition projectile, int count)
        {
            CombatEffectData[] effects = new CombatEffectData[count];

            for (int effect = 0; effect < count; effect++)
                effects[effect] = new SpawnProjectileCombatEffectData(projectile);

            return AbilityDefinition.Create(1, new SelfCombatTargetingData(), effects);
        }

        /// <summary>Минимальный связный каталог, вокруг которого фикстуры ломают что-то одно.</summary>
        private sealed class Fixture
        {
            private const int STRIKE_CONTINUE_WINDOW_TICKS = 4;

            public readonly DamageTypeDefinition Physical = DamageTypeDefinition.Create(1);
            public readonly StatDefinition FirstStat = StatDefinition.Create(1, CombatStatKind.None, 100f);
            public readonly StatDefinition SecondStat = StatDefinition.Create(2, CombatStatKind.None, 10f);

            public ProjectileDefinition Knife()
            {
                return ProjectileDefinition.Create(2, 10f, -1f, 0.1f, new DamageCombatEffectData(10f, Physical));
            }

            public AbilityDefinition Ability(ushort id, float damage)
            {
                return AbilityDefinition.Create(
                    id,
                    new SelfCombatTargetingData(),
                    new DamageCombatEffectData(damage, Physical)
                );
            }

            public CombatCatalogData Build(
                IReadOnlyList<AbilityDefinition> abilities,
                IReadOnlyList<StatusDefinition> statuses,
                IReadOnlyList<WeaponDefinition> weapons = null,
                IReadOnlyList<ProjectileDefinition> extraProjectiles = null,
                IReadOnlyList<ZoneDefinition> zones = null,
                DodgeDefinition dodge = null
            )
            {
                ProjectileDefinition arrow = ProjectileDefinition.Create(
                    1,
                    10f,
                    -1f,
                    0.1f,
                    new DamageCombatEffectData(10f, Physical)
                );

                List<ProjectileDefinition> projectiles = new List<ProjectileDefinition> { arrow };

                if (extraProjectiles != null)
                    projectiles.AddRange(extraProjectiles);

                IReadOnlyList<WeaponDefinition> catalogWeapons = weapons ?? DefaultWeapons();

                return new CombatCatalogData(
                    abilities,
                    statuses,
                    new[] { FirstStat, SecondStat },
                    new[] { Physical },
                    catalogWeapons,
                    projectiles,
                    zones,
                    dodge
                )
                    .WithActions(StrikesOf(catalogWeapons));
            }

            private static CombatActionDefinition[] StrikesOf(IReadOnlyList<WeaponDefinition> weapons)
            {
                List<CombatActionDefinition> strikes = new List<CombatActionDefinition>();

                foreach (WeaponDefinition weapon in weapons)
                {
                    MeleeWeaponDefinition melee = weapon as MeleeWeaponDefinition;

                    if (melee == null)
                        continue;

                    foreach (ComboStrike strike in melee.Strikes)
                        strikes.Add(strike.Action);
                }

                return strikes.ToArray();
            }

            private IReadOnlyList<WeaponDefinition> DefaultWeapons()
            {
                return new WeaponDefinition[]
                {
                    MeleeWeaponDefinition.Create(1, new ComboStrike(Strike(101, 4, 10f), STRIKE_CONTINUE_WINDOW_TICKS)),
                    MeleeWeaponDefinition.Create(2, new ComboStrike(Strike(102, 6, 5f), STRIKE_CONTINUE_WINDOW_TICKS))
                };
            }

            private CombatActionDefinition Strike(ushort id, int windupTicks, float damage)
            {
                CombatHitShapeDefinition blade = new CombatHitShapeDefinition(
                    CombatHitShapeType.YawSector,
                    Vector3.zero,
                    2f,
                    1.5f,
                    60f,
                    0,
                    1f
                );

                ActionInstructionData cut = new ActionInstructionData(
                    new WholePhaseActionTriggerData(ActionTriggerPhase.Active),
                    new StrikeVolumeCombatTargetingData(blade),
                    new DamageCombatEffectData(damage, Physical)
                );

                return CombatActionDefinition.Create(id, cut)
                    .WithWindupTicks(windupTicks)
                    .WithActiveTicks(2)
                    .WithRecoveryTicks(6)
                    .WithFinishTicks(4);
            }
        }
    }
}
