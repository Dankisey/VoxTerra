using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.Gameplay.Features.Stats;
using _Project.Code.Shared.Gameplay.Features.Stats.Systems;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>
    /// Способности собираются данными: тот же runtime обслуживает три игровые способности
    /// и синтетическую пачку из десяти горящих стрел с вампиризмом и ускорением.
    /// </summary>
    [TestFixture]
    public sealed class AbilityFeatureTests
    {
        private const ushort DASH_STRIKE_ID = 1;
        private const ushort SHOCKWAVE_ID = 2;
        private const ushort HEAL_ID = 3;
        private const ushort BURNING_VOLLEY_ID = 4;
        private const ushort BURN_STATUS_ID = 1;
        private const ushort ARROW_PROJECTILE_ID = 1;
        private const ushort MOVE_SPEED_STAT_ID = 4;
        private const int VOLLEY_PROJECTILE_COUNT = 10;
        private const float BASE_MOVE_SPEED = 6f;
        private const float TARGET_RADIUS = 0.4f;
        private const float TARGET_HEIGHT = 1.6875f;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;
        private EmptyWorld _world;
        private MovementSettings _movementSettings;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _world = new EmptyWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(TestCatalog());
            _systems = CreateSystems();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_movementSettings);
        }

        [Test]
        public void DashStrike_DamagesTargetInFrontSector()
        {
            GameEntity caster = CreateCombatant(1u, new float3(0f, 0f, 0f));
            GameEntity target = CreateCombatant(2u, new float3(0f, 0f, 1.5f));

            StartAbility(caster, DASH_STRIKE_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(75f).Within(0.0001f));
        }

        [Test]
        public void Shockwave_DamagesEveryTargetAroundAndPushesThemAway()
        {
            GameEntity caster = CreateCombatant(1u, float3.zero);
            GameEntity left = CreateCombatant(2u, new float3(-1.5f, 0f, 0f));
            GameEntity right = CreateCombatant(3u, new float3(1.5f, 0f, 0f));

            StartAbility(caster, SHOCKWAVE_ID, 1);
            ExecuteAndClean(1u);

            Assert.That(left.health.Current, Is.EqualTo(80f).Within(0.0001f));
            Assert.That(right.health.Current, Is.EqualTo(80f).Within(0.0001f));
            Assert.That(left.pendingImpulse.Value.x, Is.LessThan(0f));
            Assert.That(right.pendingImpulse.Value.x, Is.GreaterThan(0f));
        }

        [Test]
        public void SelfHeal_RestoresOnlyTheCaster()
        {
            GameEntity caster = CreateCombatant(1u, float3.zero);
            GameEntity other = CreateCombatant(2u, new float3(0f, 0f, 1.5f));
            caster.ReplaceHealth(50f, 100f);
            other.ReplaceHealth(50f, 100f);

            StartAbility(caster, HEAL_ID, 2);
            ExecuteAndClean(1u);

            Assert.That(caster.health.Current, Is.EqualTo(75f).Within(0.0001f));
            Assert.That(other.health.Current, Is.EqualTo(50f).Within(0.0001f));
        }

        [Test]
        public void BurningVolley_IsAssembledFromDataAlone()
        {
            GameEntity caster = CreateCombatant(1u, float3.zero);
            GameEntity target = CreateCombatant(2u, new float3(0f, 0f, 4f));
            caster.ReplaceHealth(50f, 100f);

            StartAbility(caster, BURNING_VOLLEY_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(ProjectileCount(), Is.EqualTo(VOLLEY_PROJECTILE_COUNT));
            Assert.That(caster.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED * 1.5f).Within(0.0001f));

            for (uint tick = 2u; tick <= 12u; tick++)
                ExecuteAndClean(tick);

            Assert.That(target.health.Current, Is.LessThan(100f));
            Assert.That(target.combatStatuses.Value.Count, Is.GreaterThan(0));
            Assert.That(caster.health.Current, Is.GreaterThan(50f));
        }

        /// <remarks>
        /// Пустой слот описывается двумя числами сразу: зарядов нет и срок возврата ещё
        /// не наступил. Одного нуля зарядов мало — такое состояние восстановление считает
        /// просроченным и чинит, выдавая заряд немедленно.
        /// </remarks>
        [Test]
        public void Ability_WithoutCharges_DoesNotStart()
        {
            PlayerSimulationState state = NeutralState();
            state.AbilityOneCharges = 0;
            state.AbilityOneReadyAtTick = 50u;

            state = Step(state, PressAbility(1u, PlayerInputButtons.AbilityOne));

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.None));
        }

        [Test]
        public void Ability_SpendsChargeAndBlocksItselfUntilCooldownEnds()
        {
            PlayerSimulationState state = NeutralState();
            AbilityDefinition dashStrike = _catalog.Definitions.AbilityById(DASH_STRIKE_ID);

            state = Step(state, PressAbility(1u, PlayerInputButtons.AbilityOne));

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.Ability));
            Assert.That(state.AbilityOneCharges, Is.EqualTo(dashStrike.MaxCharges - 1));
            Assert.That(state.AbilityOneReadyAtTick, Is.EqualTo(1u + (uint)dashStrike.CooldownTicks));

            for (uint tick = 2u; tick < 20u; tick++)
                state = Step(state, Idle(tick));

            state = Step(state, PressAbility(20u, PlayerInputButtons.AbilityOne));

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.None));
        }

        [Test]
        public void Ability_AfterCooldown_StartsAgain()
        {
            PlayerSimulationState state = NeutralState();
            AbilityDefinition dashStrike = _catalog.Definitions.AbilityById(DASH_STRIKE_ID);
            uint readyTick = 1u + (uint)dashStrike.CooldownTicks;

            state = Step(state, PressAbility(1u, PlayerInputButtons.AbilityOne));

            for (uint tick = 2u; tick < readyTick; tick++)
                state = Step(state, Idle(tick));

            state = Step(state, PressAbility(readyTick, PlayerInputButtons.AbilityOne));

            Assert.That(state.ActionId, Is.EqualTo((ushort)CombatActionId.Ability));
        }

        private PlayerSimulationState Step(PlayerSimulationState state, InputCommand input)
        {
            return PlayerSimulationStep.Execute(
                state,
                input,
                new MovementBody
                {
                    Radius = TARGET_RADIUS,
                    Height = TARGET_HEIGHT,
                    Speed = BASE_MOVE_SPEED,
                    JumpSpeed = 9f
                },
                _world,
                _movementSettings,
                DodgeDefinition.Default,
                null,
                null,
                AbilitySlots.FromCatalog(_catalog.Definitions, DASH_STRIKE_ID, SHOCKWAVE_ID, HEAL_ID));
        }

        private Systems CreateSystems()
        {
            _movementSettings = ScriptableObject.CreateInstance<MovementSettings>();

            Systems systems = new Systems();
            systems.Add(new CreateAbilityUsageRequestsSystem(_contexts));
            systems.Add(new ValidateAbilityUsageSystem(_contexts, _catalog));
            systems.Add(new ResolveAbilityTargetsSystem(_contexts, _world, _catalog));
            systems.Add(new EmitAbilityEffectsSystem(_contexts, _catalog));
            systems.Add(new CleanupAbilityUsageRequestsSystem(_contexts));
            systems.Add(new SpawnRequestedProjectilesSystem(_contexts, _catalog));
            systems.Add(new AdvanceProjectilesSystem(_contexts, _world, _catalog));
            systems.Add(new CleanupProjectileSpawnRequestsSystem(_contexts));
            systems.Add(new ApplyStatusRequestsSystem(_contexts, _catalog));
            systems.Add(new EmitPeriodicStatusEffectsSystem(_contexts, _catalog));
            systems.Add(new ExpireStatusesSystem(_contexts));
            systems.Add(new CleanupStatusRequestsSystem(_contexts));
            systems.Add(new ApplyStatModifierRequestsSystem(_contexts));
            systems.Add(new ExpireStatModifiersSystem(_contexts));
            systems.Add(new ResolveCombatStatsSystem(_contexts));
            systems.Add(new CleanupStatModifierRequestsSystem(_contexts));
            systems.Add(new ApplyKnockbackRequestsSystem(_contexts));
            systems.Add(new CleanupCombatEffectRequestsSystem(_contexts));
            systems.Add(new GrantLifestealSystem(_contexts));
            systems.Add(new ValidateDamageRequestsSystem(_contexts));
            systems.Add(new FilterDamageByPvPSystem(_contexts));
            systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog));
            systems.Add(new ApplyDamageSystem(_contexts));
            systems.Add(new ApplyLifestealSystem(_contexts));
            systems.Add(new ApplyHealSystem(_contexts));
            systems.Add(new CleanupDamageRequestsSystem(_contexts));
            systems.Add(new CleanupHealRequestsSystem(_contexts));
            systems.Initialize();

            return systems;
        }

        /// <summary>Каталог теста: три игровые способности и синтетическая пачка из данных.</summary>
        /// <remarks>
        /// Определения связаны ссылками, поэтому порядок здесь — порядок зависимостей:
        /// анимации и тип урона раньше всех, снаряд раньше залпа, который его выпускает.
        /// </remarks>
        private static CombatCatalogData TestCatalog()
        {
            CombatAnimationDefinition dashAnimation = CombatAnimationDefinition.Create(1);
            CombatAnimationDefinition shockwaveAnimation = CombatAnimationDefinition.Create(2);
            CombatAnimationDefinition healAnimation = CombatAnimationDefinition.Create(3);
            CombatAnimationDefinition volleyAnimation = CombatAnimationDefinition.Create(4);
            CombatAnimationDefinition burnAnimation = CombatAnimationDefinition.Create(5);
            CombatAnimationDefinition arrowAnimation = CombatAnimationDefinition.Create(6);
            DamageTypeDefinition physical = DamageTypeDefinition.Create(1);
            StatDefinition moveSpeed = StatDefinition.Create(MOVE_SPEED_STAT_ID, CombatStatKind.MoveSpeed, BASE_MOVE_SPEED);

            CombatHitShapeDefinition sector = new CombatHitShapeDefinition(
                CombatHitShapeType.YawSector,
                Vector3.zero,
                2.5f,
                TARGET_HEIGHT,
                60f,
                0,
                1f);

            AbilityDefinition dashStrike = AbilityDefinition.Create(
                DASH_STRIKE_ID,
                dashAnimation,
                30,
                1,
                0,
                1,
                4,
                new TargetsInVolumeCombatTargetingData(sector, 4),
                new DamageCombatEffectData(25f, physical));

            AbilityDefinition shockwave = AbilityDefinition.Create(
                SHOCKWAVE_ID,
                shockwaveAnimation,
                45,
                1,
                0,
                1,
                4,
                new RadialAroundSelfCombatTargetingData(3f),
                new DamageCombatEffectData(20f, physical),
                new KnockbackCombatEffectData(8f));

            AbilityDefinition heal = AbilityDefinition.Create(
                HEAL_ID,
                healAnimation,
                60,
                1,
                0,
                1,
                4,
                new SelfCombatTargetingData(),
                new HealCombatEffectData(25f));

            StatusDefinition burn = StatusDefinition.Create(
                BURN_STATUS_ID,
                burnAnimation,
                60,
                10,
                new DamageCombatEffectData(2f, physical));

            ProjectileDefinition arrow = ProjectileDefinition.Create(
                ARROW_PROJECTILE_ID,
                arrowAnimation,
                30f,
                0f,
                0.05f,
                90,
                0.5f,
                new DamageCombatEffectData(5f, physical),
                new ApplyStatusCombatEffectData(burn));

            AbilityDefinition burningVolley = AbilityDefinition.Create(
                BURNING_VOLLEY_ID,
                volleyAnimation,
                90,
                1,
                0,
                1,
                4,
                new SelfCombatTargetingData(),
                VolleyEffects(arrow, moveSpeed));

            return new CombatCatalogData(
                new[] { dashStrike, shockwave, heal, burningVolley },
                new[] { burn },
                new[] { moveSpeed },
                new[] { physical },
                new[]
                {
                    dashAnimation, shockwaveAnimation, healAnimation,
                    volleyAnimation, burnAnimation, arrowAnimation
                },
                new WeaponDefinition[0],
                new[] { arrow });
        }

        /// <summary>Десять стрел, вампиризм и временное ускорение — одним списком данных.</summary>
        private static CombatEffectData[] VolleyEffects(ProjectileDefinition arrow, StatDefinition moveSpeed)
        {
            CombatEffectData[] effects = new CombatEffectData[VOLLEY_PROJECTILE_COUNT + 2];

            for (int index = 0; index < VOLLEY_PROJECTILE_COUNT; index++)
                effects[index] = new SpawnProjectileCombatEffectData(arrow);

            effects[VOLLEY_PROJECTILE_COUNT] = new LifestealCombatEffectData(0.5f);
            effects[VOLLEY_PROJECTILE_COUNT + 1] = new ModifyStatCombatEffectData(moveSpeed, 0f, 1.5f, 60);

            return effects;
        }

        private int ProjectileCount()
        {
            return _contexts.game.GetGroup(GameMatcher.Projectile).count;
        }

        private void StartAbility(GameEntity caster, ushort abilityId, byte slot)
        {
            caster.ReplaceAbilityLoadout(
                slot == 0 ? abilityId : (ushort)0,
                slot == 1 ? abilityId : (ushort)0,
                slot == 2 ? abilityId : (ushort)0);
            caster.ReplaceInput(new InputCommand(1u, float2.zero, 0f, 0f, false));
            caster.ReplaceCombatActionState(
                (ushort)CombatActionId.Ability,
                (byte)CombatActionPhase.Active,
                1u,
                2u,
                1u,
                1u,
                slot,
                0f,
                1u,
                1);
        }

        private GameEntity CreateCombatant(uint networkId, float3 position)
        {
            CombatStatBuffer stats = CombatStatBuffer.FromDefinitions(new[]
            {
                StatDefinition.Create(MOVE_SPEED_STAT_ID, CombatStatKind.MoveSpeed, BASE_MOVE_SPEED)
            });

            GameEntity entity = _contexts.game.CreateEntity();
            entity.AddNetworkId(networkId);
            entity.AddPosition(position);
            entity.AddVelocity(float3.zero);
            entity.AddCapsuleShape(TARGET_RADIUS, TARGET_HEIGHT);
            entity.AddHealth(100f, 100f);
            entity.AddLastDamagedTick(0u);
            entity.AddTeamId(0);
            entity.AddPvPEnabled(false);
            entity.AddInput(default(InputCommand));
            entity.AddCombatActionState((ushort)CombatActionId.None, (byte)CombatActionPhase.Neutral, 0u, 0u, 0u, 0u, 0, 0f, 0u, 0);
            entity.AddAbilityLoadout(0, 0, 0);
            entity.AddAbilityCooldowns(0u, 0u, 0u);
            entity.AddAbilityCharges(1, 1, 1);
            entity.AddCombatStatuses(default(CombatStatusBuffer));
            entity.AddCombatStats(stats);
            entity.AddCombatStatModifiers(default(CombatStatModifierBuffer));
            entity.AddMoveSpeed(BASE_MOVE_SPEED);
            entity.AddPendingImpulse(float3.zero);

            return entity;
        }

        private PlayerSimulationState NeutralState()
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new float3(0.5f, 0f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                EquippedWeaponId = (ushort)CombatActionId.Katana,
                Stamina = DodgeDefinition.Default.StaminaMax,
                AbilityOneCharges = 1,
                AbilityTwoCharges = 1,
                AbilityThreeCharges = 1,
                MoveSpeed = BASE_MOVE_SPEED
            };
        }

        private static InputCommand PressAbility(uint tick, PlayerInputButtons button)
        {
            return new InputCommand(
                tick,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                button,
                byte.MinValue,
                1,
                tick);
        }

        private static InputCommand Idle(uint tick)
        {
            return new InputCommand(tick, float2.zero, 0f, 0f, false);
        }

        private void ExecuteAndClean(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);

            _systems.Execute();
            _systems.Cleanup();
        }

        /// <summary>Мир без единого блока: способности здесь проверяются без помех геометрии.</summary>
        private sealed class EmptyWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition)
            {
                return BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return false;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
