using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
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
using _Project.Code.Shared.Gameplay.Features.Zone.Systems;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.Zone;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class AbilityFeatureTests
    {
        private const ushort DASH_STRIKE_ID = 1;
        private const ushort SHOCKWAVE_ID = 2;
        private const ushort HEAL_ID = 3;
        private const ushort BURNING_VOLLEY_ID = 4;
        private const ushort BATTLE_CRY_ID = 5;
        private const ushort MARK_ID = 6;
        private const ushort LEAP_ID = 7;
        private const ushort SMOKE_SCREEN_ID = 8;
        private const ushort TRAP_ID = 9;
        private const ushort PARRY_ID = 10;
        private const ushort SECOND_WIND_ID = 11;
        private const ushort NEAREST_STRIKE_ID = 12;
        private const ushort PUSHING_PARRY_ID = 13;
        private const ushort TRAP_ZONE_ID = 1;
        private const ushort PARRY_STAGGER_SET_ID = 1;
        private const ushort PARRY_PUSH_SET_ID = 2;
        private const ushort BURN_STATUS_ID = 1;
        private const ushort INSPIRATION_STATUS_ID = 2;
        private const ushort MARK_STATUS_ID = 3;
        private const ushort SMOKE_STATUS_ID = 5;
        private const ushort PARRY_STATUS_ID = 7;
        private const ushort SLOW_STATUS_ID = 8;
        private const ushort PUSHING_PARRY_STATUS_ID = 12;
        private const ushort FRENZY_STATUS_ID = 13;
        private const ushort LIFESTEAL_STATUS_ID = 14;
        private const int LASTING_ONLY_PERIOD_TICKS = 1;
        private const int LIFESTEAL_TICKS = 90;
        private const ushort ARROW_PROJECTILE_ID = 1;
        private const ushort MOVE_SPEED_STAT_ID = 4;
        private const ushort DAMAGE_DEALT_STAT_ID = 5;
        private const ushort DAMAGE_TAKEN_STAT_ID = 6;
        private const int VOLLEY_PROJECTILE_COUNT = 10;
        private const float BASE_MOVE_SPEED = 6f;
        private const float BATTLE_CRY_SPEED_MULTIPLIER = 1.25f;
        private const float MARK_DAMAGE_TAKEN_MULTIPLIER = 1.5f;
        private const float MARK_REACH = 12f;
        private const float NEAREST_STRIKE_DAMAGE = 15f;
        private const float NO_MULTIPLIER = 1f;
        private const float LEAP_SPEED = 12f;
        private const float LEAP_LIFT_SHARE = 0.5f;
        private const int SMOKE_SCREEN_INVULNERABLE_TICKS = 10;
        private const float TRAP_DAMAGE = 6f;
        private const int TRAP_PERIOD_TICKS = 5;
        private const int TRAP_LIFETIME_TICKS = 12;
        private const int PARRY_WINDOW_TICKS = 6;
        private const int PARRY_STAGGER_TICKS = 20;
        private const float PARRY_PUSH_FORCE = 8f;
        private const float DASH_STRIKE_DAMAGE = 25f;

        private const byte CASTER_TEAM = 1;
        private const byte ENEMY_TEAM = 2;
        private const float TARGET_RADIUS = 0.4f;
        private const float TARGET_HEIGHT = 1.6875f;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;
        private CombatHistory _history;
        private BlockWorld _world;
        private MovementSettings _movementSettings;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly ParryWindowRules _parryWindowRules;
        private readonly PlayerSimulationStep _playerSimulationStep;
        private readonly StatDefinition.StatDefinitionCreator _statDefinitionCreator;
        private readonly CombatModeRules _combatModeRules = new CombatModeRules();
        private readonly LastingEffectStackScaler _lastingEffectStackScaler = new LastingEffectStackScaler();
        private readonly MovementStep _movementStep = new MovementStep();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public AbilityFeatureTests()
        {
            _characterCapabilityRules = _testComposition.Get<CharacterCapabilityRules>();
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _combatInvulnerability = _testComposition.Get<CombatInvulnerability>();
            _parryWindowRules = _testComposition.Get<ParryWindowRules>();
            _playerSimulationStep = _testComposition.Get<PlayerSimulationStep>();
            _statDefinitionCreator = _testComposition.Get<StatDefinition.StatDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _world = new BlockWorld();
            _history = new CombatHistory();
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
            GameEntity caster = Caster(1u, new float3(0f, 0f, 0f));
            GameEntity target = CreateEnemy(2u, new float3(0f, 0f, 1.5f));

            StartAbility(caster, DASH_STRIKE_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(75f).Within(0.0001f));
        }

        [Test]
        public void Shockwave_DamagesEveryTargetAroundAndPushesThemAway()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity left = CreateEnemy(2u, new float3(-1.5f, 0f, 0f));
            GameEntity right = CreateEnemy(3u, new float3(1.5f, 0f, 0f));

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
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity other = CreateEnemy(2u, new float3(0f, 0f, 1.5f));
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
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity target = CreateEnemy(2u, new float3(0f, 0f, 4f));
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

        [Test]
        public void Trap_TicksOnItsPeriodAndDisappearsWhenItsLifetimeEnds()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateEnemy(2u, new float3(0f, 0f, 4f));

            StartAbility(caster, TRAP_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(ZoneCount(), Is.EqualTo(1), "Trap was not created");
            Assert.That(enemy.health.Current, Is.EqualTo(100f - TRAP_DAMAGE).Within(0.0001f), "Trap did not trigger immediately");

            Assert.That(enemy.moveSpeed.Value, Is.LessThan(BASE_MOVE_SPEED));

            ResetActionToIdle(caster);

            for (uint tick = 2u; tick <= 1u + (uint)TRAP_PERIOD_TICKS; tick++)
                ExecuteAndClean(tick);

            Assert.That(
                enemy.health.Current,
                Is.EqualTo(100f - TRAP_DAMAGE * 2f).Within(0.0001f),
                "Trap did not tick again at its exact period"
            );

            for (uint tick = 2u + (uint)TRAP_PERIOD_TICKS; tick <= 2u + (uint)TRAP_LIFETIME_TICKS; tick++)
                ExecuteAndClean(tick);

            Assert.That(ZoneCount(), Is.EqualTo(0), "Trap did not expire on time");
        }

        [Test]
        public void Trap_LeavesItsOwnerAlone()
        {
            GameEntity caster = Caster(1u, float3.zero);

            StartAbility(caster, TRAP_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(caster.health.Current, Is.EqualTo(100f).Within(0.0001f));
        }

        [Test]
        public void Parry_EatsTheHitAndStunsTheAttackerOnTheNextTick()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateEnemy(2u, new float3(0f, 0f, -1.5f));

            StartAbility(caster, PARRY_ID, 0);
            ExecuteAndClean(1u);
            ResetActionToIdle(caster);

            StartAbility(enemy, DASH_STRIKE_ID, 0, 2u);
            ExecuteAndClean(2u);
            ResetActionToIdle(enemy);
            ExecuteAndClean(3u);

            Assert.That(caster.health.Current, Is.EqualTo(100f).Within(0.0001f), "Parry let damage through");
            Assert.That(enemy.combatActionState.Value.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Stagger), "Attacker received no reply");
            Assert.That(enemy.combatActionState.Value.PhaseEndsAtTick, Is.EqualTo(3u + (uint)PARRY_STAGGER_TICKS));
        }

        [Test]
        public void Parry_ReplyIsWhateverEffectsTheDataLists()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateEnemy(2u, new float3(0f, 0f, -1.5f));

            StartAbility(caster, PUSHING_PARRY_ID, 0);
            ExecuteAndClean(1u);
            ResetActionToIdle(caster);

            StartAbility(enemy, DASH_STRIKE_ID, 0, 2u);
            ExecuteAndClean(2u);
            ResetActionToIdle(enemy);
            ExecuteAndClean(3u);

            Assert.That(caster.health.Current, Is.EqualTo(100f).Within(0.0001f), "Parry let damage through");
            Assert.That(enemy.pendingImpulse.Value.z, Is.LessThan(0f), "Attacker was not pushed away from the defender");
            Assert.That(_characterCapabilityRules.IsStaggered(enemy.combatActionState.Value), Is.False, "Reply interrupted despite having no interruption in its data");
        }

        [Test]
        public void Parry_ClosesItsWindowWithTheHitItCaught()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateEnemy(2u, new float3(0f, 0f, -1.5f));

            StartAbility(caster, PARRY_ID, 0);
            ExecuteAndClean(1u);
            ResetActionToIdle(caster);

            StartAbility(enemy, DASH_STRIKE_ID, 0, 2u);
            ExecuteAndClean(2u);

            Assert.That(_parryWindowRules.UntilTick(caster, _catalog.Definitions),
                Is.LessThanOrEqualTo(2u),
                "Window stayed open after catching a hit"
            );

            ResetActionToIdle(enemy);
            StartAbility(enemy, DASH_STRIKE_ID, 0, 3u);
            ExecuteAndClean(3u);

            Assert.That(caster.health.Current, Is.LessThan(100f), "Closed window still blocks hits");
        }

        [Test]
        public void Parry_EndsTheGuardWhenItCatchesAHit()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateEnemy(2u, new float3(0f, 0f, -1.5f));

            StartAbility(caster, PARRY_ID, 0);
            ExecuteAndClean(1u);

            StartAbility(enemy, DASH_STRIKE_ID, 0, 2u);
            ExecuteAndClean(2u);

            Assert.That(
                caster.combatActionState.Value.ActionId,
                Is.EqualTo((ushort)CombatActionId.None),
                "Guard stance remained after catching a hit"
            );
        }

        [Test]
        public void Leap_IsPredictedByTheOwnerStepAndPushesBackFromTheAim()
        {
            AbilitySlots slots = new AbilitySlots(_catalog.Definitions, LEAP_ID, 0, 0);
            PlayerSimulationState state = NeutralState();

            state = Step(state, PressAbility(1u, PlayerInputButtons.AbilityOne), slots);

            Assert.That(
                math.length(state.Movement.PendingImpulse),
                Is.EqualTo(0f).Within(0.0001f),
                "Rebound started on the input tick without windup"
            );

            state = Step(state, Idle(2u), slots);

            Assert.That(state.Movement.Velocity.z, Is.LessThan(0f), "Rebound did not move the caster backward");
            Assert.That(state.Movement.Velocity.y, Is.GreaterThan(0f), "Rebound did not move the caster upward");
            Assert.That(math.abs(state.Movement.Velocity.x), Is.LessThan(0.001f), "Rebound moved the caster sideways");
        }

        [Test]
        public void SecondWind_TakesOffWhatEnemiesPutOn_AndKeepsAlliedBuffs()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateEnemy(2u, new float3(0f, 0f, -1.5f));

            StartMark(enemy, caster, 1u);
            ExecuteAndClean(1u);
            ResetActionToIdle(enemy);

            Assert.That(
                caster.combatStats.Value.MultiplierOf(CombatStatKind.DamageTaken),
                Is.EqualTo(MARK_DAMAGE_TAKEN_MULTIPLIER).Within(0.0001f),
                "Mark was not applied, so there is nothing to remove"
            );

            StartAbility(caster, BATTLE_CRY_ID, 0, 2u);
            ExecuteAndClean(2u);
            ResetActionToIdle(caster);

            StartAbility(caster, SECOND_WIND_ID, 0, 3u);
            ExecuteAndClean(3u);

            Assert.That(
                caster.combatStats.Value.MultiplierOf(CombatStatKind.DamageTaken),
                Is.EqualTo(1f).Within(0.0001f),
                "Second Wind did not remove another actor's mark"
            );
            Assert.That(
                caster.moveSpeed.Value,
                Is.EqualTo(BASE_MOVE_SPEED * BATTLE_CRY_SPEED_MULTIPLIER).Within(0.0001f),
                "Second Wind removed its own rally"
            );
        }

        [Test]
        public void SmokeScreen_BlocksDamageUntilItsWindowEnds()
        {
            GameEntity caster = Caster(1u, float3.zero);

            GameEntity enemy = CreateEnemy(2u, new float3(0f, 0f, -1.5f));

            StartAbility(caster, SMOKE_SCREEN_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(_combatInvulnerability.UntilTick(caster, _catalog.Definitions),
                Is.EqualTo(1u + (uint)SMOKE_SCREEN_INVULNERABLE_TICKS)
            );

            StartAbility(enemy, DASH_STRIKE_ID, 0, 2u);
            ExecuteAndClean(2u);

            Assert.That(caster.health.Current, Is.EqualTo(100f).Within(0.0001f), "Smoke did not block the hit");

            ResetActionToIdle(caster);

            StartAbility(enemy, DASH_STRIKE_ID, 0, 20u);
            ExecuteAndClean(20u);

            Assert.That(caster.health.Current, Is.EqualTo(100f - DASH_STRIKE_DAMAGE).Within(0.0001f));
        }

        [Test]
        public void BattleCry_BuffsTheCasterAndAllies_ButNotEnemies()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity ally = CreateCombatant(2u, new float3(1.5f, 0f, 0f), CASTER_TEAM);
            GameEntity enemy = CreateEnemy(3u, new float3(-1.5f, 0f, 0f));

            StartAbility(caster, BATTLE_CRY_ID, 0);
            ExecuteAndClean(1u);

            float buffed = BASE_MOVE_SPEED * BATTLE_CRY_SPEED_MULTIPLIER;

            Assert.That(caster.moveSpeed.Value, Is.EqualTo(buffed).Within(0.0001f));
            Assert.That(ally.moveSpeed.Value, Is.EqualTo(buffed).Within(0.0001f));
            Assert.That(enemy.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED).Within(0.0001f));
        }

        [Test]
        public void Mark_MakesTheTargetTakeMoreDamageFromEverythingAfterIt()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity target = CreateEnemy(2u, new float3(0f, 0f, 1.5f));

            StartMark(caster, target, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f).Within(0.0001f), "Mark deals damage on its own");

            StartAbility(caster, DASH_STRIKE_ID, 0, 2u);
            ExecuteAndClean(2u);

            float expected = 100f - DASH_STRIKE_DAMAGE * MARK_DAMAGE_TAKEN_MULTIPLIER;

            Assert.That(target.health.Current, Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void SingleTargetAbility_TakesTheNearestTargetRatherThanTheFirstId()
        {
            GameEntity caster = Caster(9u, float3.zero);
            GameEntity far = CreateEnemy(2u, new float3(0f, 0f, 2.3f));
            GameEntity near = CreateEnemy(3u, new float3(0f, 0f, 1f));

            StartAbility(caster, NEAREST_STRIKE_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(near.health.Current, Is.EqualTo(100f - NEAREST_STRIKE_DAMAGE).Within(0.0001f));
            Assert.That(far.health.Current, Is.EqualTo(100f).Within(0.0001f));
        }

        [Test]
        public void Mark_HitsTheClaimedTarget_RatherThanTheNearestOne()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity near = CreateEnemy(2u, new float3(0f, 0f, 1.5f));
            GameEntity claimed = CreateEnemy(3u, new float3(1.5f, 0f, 5f));

            StartMark(caster, claimed, 1u);
            ExecuteAndClean(1u);

            Assert.That(DamageTakenMultiplierOf(claimed), Is.EqualTo(MARK_DAMAGE_TAKEN_MULTIPLIER).Within(0.0001f));
            Assert.That(DamageTakenMultiplierOf(near), Is.EqualTo(NO_MULTIPLIER).Within(0.0001f));
        }

        [Test]
        public void Mark_IgnoresAClaimedAlly()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity ally = CreateCombatant(2u, new float3(0f, 0f, 3f), CASTER_TEAM);

            StartMark(caster, ally, 1u);
            ExecuteAndClean(1u);

            Assert.That(DamageTakenMultiplierOf(ally), Is.EqualTo(NO_MULTIPLIER).Within(0.0001f));
        }

        [Test]
        public void Mark_IgnoresAClaimedTargetBeyondItsReach()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateEnemy(2u, new float3(0f, 0f, MARK_REACH + 3f));

            StartMark(caster, enemy, 1u);
            ExecuteAndClean(1u);

            Assert.That(DamageTakenMultiplierOf(enemy), Is.EqualTo(NO_MULTIPLIER).Within(0.0001f));
        }

        [Test]
        public void Mark_IgnoresAClaimedTargetBehindAWall()
        {
            GameEntity caster = Caster(1u, new float3(0.5f, 0f, 0.5f));
            GameEntity enemy = CreateEnemy(2u, new float3(0.5f, 0f, 6.5f));

            for (int x = -2; x <= 2; x++)
            {
                for (int y = 0; y < 4; y++)
                    _world.AddStone(new int3(x, y, 3));
            }

            StartMark(caster, enemy, 1u);
            ExecuteAndClean(1u);

            Assert.That(DamageTakenMultiplierOf(enemy), Is.EqualTo(NO_MULTIPLIER).Within(0.0001f));
        }

        [Test]
        public void Mark_SeesTheClaimedTargetOverAOneBlockStep()
        {
            GameEntity caster = Caster(1u, new float3(0.5f, 0f, 0.5f));
            GameEntity enemy = CreateEnemy(2u, new float3(0.5f, 0f, 6.5f));

            _world.AddStone(new int3(0, 0, 3));

            StartMark(caster, enemy, 1u);
            ExecuteAndClean(1u);

            Assert.That(DamageTakenMultiplierOf(enemy), Is.EqualTo(MARK_DAMAGE_TAKEN_MULTIPLIER).Within(0.0001f));
        }

        [Test]
        public void Kick_HitsTheTargetWhereTheAttackerSawIt()
        {
            const uint CLAIMED_TICK = 5u;
            const uint ARRIVAL_TICK = CLAIMED_TICK + 2u;

            GameEntity caster = Caster(1u, float3.zero);
            GameEntity target = CreateEnemy(2u, new float3(0f, 0f, 6f));

            _history.BeginTick(CLAIMED_TICK);
            _history.Record(new CombatHistoryPose
            {
                NetworkId = 2u,
                Position = new float3(0f, 0f, 1.5f),
                Hitbox = new BodyHitbox(TARGET_RADIUS, TARGET_HEIGHT),
                IsAlive = true
            });

            StartAbility(caster, DASH_STRIKE_ID, 0, CLAIMED_TICK);
            ExecuteAndClean(ARRIVAL_TICK);

            Assert.That(target.health.Current, Is.EqualTo(100f - DASH_STRIKE_DAMAGE).Within(0.0001f));
        }

        [Test]
        public void Kick_ClaimedBeyondTheRewindWindow_SkipsThePresentTarget()
        {
            const uint CLAIMED_TICK = 5u;
            const uint ARRIVAL_TICK = CLAIMED_TICK + CombatHistory.MAX_REWIND_TICKS + 1u;

            GameEntity caster = Caster(1u, float3.zero);
            GameEntity target = CreateEnemy(2u, new float3(0f, 0f, 1.5f));

            _history.BeginTick(CLAIMED_TICK);
            _history.Record(new CombatHistoryPose
            {
                NetworkId = 2u,
                Position = new float3(0f, 0f, 6f),
                Hitbox = new BodyHitbox(TARGET_RADIUS, TARGET_HEIGHT),
                IsAlive = true
            });

            StartAbility(caster, DASH_STRIKE_ID, 0, CLAIMED_TICK);
            ExecuteAndClean(ARRIVAL_TICK);

            Assert.That(target.health.Current, Is.EqualTo(100f), "An outdated tick must not check the target's current body");
        }

        [Test]
        public void Kick_SeesTheTargetOverAOneBlockStep()
        {
            GameEntity caster = Caster(1u, new float3(0.5f, 0f, 0.5f));
            GameEntity target = CreateEnemy(2u, new float3(0.5f, 0f, 2.5f));

            _world.AddStone(new int3(0, 0, 1));

            StartAbility(caster, DASH_STRIKE_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f - DASH_STRIKE_DAMAGE).Within(0.0001f));
        }

        [Test]
        public void Kick_DoesNotHitThroughAWall()
        {
            GameEntity caster = Caster(1u, new float3(0.5f, 0f, 0.5f));
            GameEntity target = CreateEnemy(2u, new float3(0.5f, 0f, 2.5f));

            for (int y = 0; y < 3; y++)
                _world.AddStone(new int3(0, y, 1));

            StartAbility(caster, DASH_STRIKE_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f).Within(0.0001f));
        }

        [Test]
        public void TargetedAbility_WithNoTargetUnderCrosshair_DoesNotStartOrSpendACharge()
        {
            PlayerSimulationState state = NeutralState();

            state = Step(state, PressAbility(1u, PlayerInputButtons.AbilityOne), MarkInFirstSlot());

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(state.Abilities.SlotOneCharges, Is.EqualTo(1));
            Assert.That(state.Abilities.SlotOneReadyAtTick, Is.EqualTo(0u));
            Assert.That(state.CombatModeUntilTick, Is.EqualTo(0u), "Failed ability took over the camera");
            Assert.That(state.Combat.BufferedButtons, Is.EqualTo(PlayerInputButtons.None), "Missed attack stayed buffered waiting for a target");
        }

        [Test]
        public void TargetedAbility_WithTargetUnderCrosshair_StartsAndRemembersTheTarget()
        {
            PlayerSimulationState state = NeutralState();
            InputCommand press = AimAbility(1u, PlayerInputButtons.AbilityOne, 2u, new float3(0.5f, 1f, 6f));

            state = Step(state, press, MarkInFirstSlot());

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Ability));
            Assert.That(state.Abilities.SlotOneCharges, Is.EqualTo(0));
            Assert.That(state.Combat.ActionTargetNetworkId, Is.EqualTo(2u));
        }

        [Test]
        public void TargetedAbility_WithTargetBeyondItsReach_DoesNotStart()
        {
            PlayerSimulationState state = NeutralState();
            float3 farAimPoint = new float3(0.5f, 1f, 0.5f + MARK_REACH + 1f);
            InputCommand press = AimAbility(1u, PlayerInputButtons.AbilityOne, 2u, farAimPoint);

            state = Step(state, press, MarkInFirstSlot());

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(state.Abilities.SlotOneCharges, Is.EqualTo(1));
        }

        [Test]
        public void Mark_OnAnAllyUnderTheCrosshair_DoesNotStartOrSpendACharge()
        {
            PlayerSimulationState state = NeutralState();
            InputCommand press = AimAbility(1u, PlayerInputButtons.AbilityOne, 2u, new float3(0.5f, 1f, 3f));
            FixedSideAimTargets aimTargets = new FixedSideAimTargets(CombatTargetSide.Allies);

            state = Step(state, press, MarkInFirstSlot(), aimTargets);

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(state.Abilities.SlotOneCharges, Is.EqualTo(1));
        }

        [Test]
        public void Mark_OnAnEnemyUnderTheCrosshair_Starts()
        {
            PlayerSimulationState state = NeutralState();
            InputCommand press = AimAbility(1u, PlayerInputButtons.AbilityOne, 2u, new float3(0.5f, 1f, 3f));
            FixedSideAimTargets aimTargets = new FixedSideAimTargets(CombatTargetSide.Enemies);

            state = Step(state, press, MarkInFirstSlot(), aimTargets);

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Ability));
            Assert.That(state.Combat.ActionTargetNetworkId, Is.EqualTo(2u));
        }

        [Test]
        public void Ability_WithoutChargesBeforeCooldown_DoesNotStart()
        {
            PlayerSimulationState state = NeutralState();
            state.Abilities.SlotOneCharges = 0;
            state.Abilities.SlotOneReadyAtTick = 50u;

            state = Step(state, PressAbility(1u, PlayerInputButtons.AbilityOne));

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
        }

        [Test]
        public void Ability_SpendsChargeAndBlocksItselfUntilCooldownEnds()
        {
            PlayerSimulationState state = NeutralState();
            AbilityDefinition dashStrike = _catalog.Definitions.AbilityById(DASH_STRIKE_ID);

            state = Step(state, PressAbility(1u, PlayerInputButtons.AbilityOne));

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Ability));
            Assert.That(state.Abilities.SlotOneCharges, Is.EqualTo(dashStrike.MaxCharges - 1));
            Assert.That(state.Abilities.SlotOneReadyAtTick, Is.EqualTo(1u + (uint)dashStrike.CooldownTicks));

            for (uint tick = 2u; tick < 20u; tick++)
                state = Step(state, Idle(tick));

            state = Step(state, PressAbility(20u, PlayerInputButtons.AbilityOne));

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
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

            Assert.That(state.Combat.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Ability));
        }

        [Test]
        public void Ability_WithSingleTickActivePhase_EmitsItsEffectsExactlyOnce()
        {
            GameEntity caster = Caster(1u, new float3(0.5f, 0f, 0.5f));
            GameEntity target = CreateEnemy(2u, new float3(0.5f, 0f, 2f));
            PlayerSimulationState state = NeutralState();

            caster.ReplaceAbilityLoadout(DASH_STRIKE_ID, SHOCKWAVE_ID, HEAL_ID);

            for (uint tick = 1u; tick <= 10u; tick++)
            {
                InputCommand input = tick == 1u
                    ? PressAbility(tick, PlayerInputButtons.AbilityOne)
                    : Idle(tick);

                state = Step(state, input);
                WriteCombatInputState(caster, state, input);
                ExecuteAndClean(tick);
            }

            Assert.That(
                target.health.Current,
                Is.EqualTo(100f - DASH_STRIKE_DAMAGE).Within(0.0001f),
                "Ability with a one-tick active phase did not emit effects exactly once"
            );
        }

        private void WriteCombatInputState(GameEntity entity, PlayerSimulationState state, InputCommand input)
        {
            entity.ReplaceInput(input);
            entity.ReplaceCombatActionState(state.Combat.Action);
            entity.ReplaceCombatActionTarget(state.Combat.ActionTargetNetworkId);
        }

        private AbilitySlots MarkInFirstSlot()
        {
            return new AbilitySlots(_catalog.Definitions, MARK_ID, 0, 0);
        }

        private float DamageTakenMultiplierOf(GameEntity entity)
        {
            return entity.combatStats.Value.MultiplierOf(CombatStatKind.DamageTaken);
        }

        private PlayerSimulationState Step(PlayerSimulationState state, InputCommand input)
        {
            return Step(state, input, new AbilitySlots(_catalog.Definitions, DASH_STRIKE_ID, SHOCKWAVE_ID, HEAL_ID));
        }

        private PlayerSimulationState Step(PlayerSimulationState state, InputCommand input, AbilitySlots slots)
        {
            return Step(state, input, slots, null);
        }

        private PlayerSimulationState Step(
            PlayerSimulationState state,
            InputCommand input,
            AbilitySlots slots,
            IAimTargetFilter aimTargets
        )
        {
            return _playerSimulationStep.Execute(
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
                new PlayerCombatContent(new DodgeDefinition())
                    .WithAbilities(slots)
                    .WithInputBufferTicks(CombatCatalogData.DEFAULT_INPUT_BUFFER_TICKS)
                    .WithAimTargets(aimTargets)
            );
        }

        private Systems CreateSystems()
        {
            _movementSettings = ScriptableObject.CreateInstance<MovementSettings>();

            Systems systems = new Systems();
            systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts, _catalog, characterCapabilityRulesDependency: _characterCapabilityRules, windupTrackingDependency: _testComposition.Get<WindupTracking>()));
            systems.Add(new EmitParryRepliesSystem(_contexts, _catalog, combatEffectEmitterDependency: _testComposition.Get<CombatEffectEmitter>(), livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()));
            systems.Add(new FireActionInstructionsSystem(_contexts, _world, _catalog, history: _history, actionEventRecorderDependency: _testComposition.Get<ActionEventRecorder>(), actionEventRulesDependency: _testComposition.Get<ActionEventRules>(), actionStepTimingDependency: _testComposition.Get<ActionStepTiming>(), actionTriggerClockDependency: _testComposition.Get<ActionTriggerClock>(), aimedTargetRulesDependency: _testComposition.Get<AimedTargetRules>(), chargedShotsDependency: _testComposition.Get<ChargedShots>(), combatActionSourceDependency: _testComposition.Get<CombatActionSource>(), combatAimOriginDependency: _testComposition.Get<CombatAimOrigin>(), combatEffectEmitterDependency: _testComposition.Get<CombatEffectEmitter>(), combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(), combatInvulnerabilityDependency: _combatInvulnerability, combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(), combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>(), combatTargetingModulesDependency: _testComposition.Get<CombatTargetingModules>(), livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(), lookDirectionDependency: _testComposition.Get<LookDirection>(), teamRelationDependency: _testComposition.Get<TeamRelation>(), voxelRaycastDependency: _testComposition.Get<VoxelRaycast>(), abilityAimCalculatorDependency: new AbilityAimCalculator(claimedAimPoint: _testComposition.Get<ClaimedAimPoint>(), modules: _testComposition.Get<CombatTargetingModules>(), lookDirection: _testComposition.Get<LookDirection>(), aimOrigin: _testComposition.Get<CombatAimOrigin>())));
            systems.Add(new DestroyExpiredActionHitRecordsSystem(_contexts));
            systems.Add(new SpawnRequestedProjectilesSystem(_contexts, _world, _catalog, null, claimedAimPointDependency: _testComposition.Get<ClaimedAimPoint>(), combatAimOriginDependency: _testComposition.Get<CombatAimOrigin>(), combatAimRayCastDependency: _testComposition.Get<CombatAimRayCast>(), combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(), combatInvulnerabilityDependency: _combatInvulnerability, combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(), combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>(), lookDirectionDependency: _testComposition.Get<LookDirection>(), parryWindowRulesDependency: _parryWindowRules, playerInteractionDependency: _testComposition.Get<PlayerInteraction>(), projectileDamageDependency: _testComposition.Get<ProjectileDamage>(), projectileFallDependency: _testComposition.Get<ProjectileFall>(), projectileImpactEmitterDependency: _testComposition.Get<ProjectileImpactEmitter>(), projectileLaunchCreatorDependency: _testComposition.Get<ProjectileLaunchCreator>(), projectileMotionDependency: _testComposition.Get<ProjectileMotion>(), projectilePredictionKeyDependency: _testComposition.Get<ProjectilePredictionKey>(), statusRemoverDependency: _testComposition.Get<StatusRemover>(), combatActionStateMachineDependency: _combatActionStateMachine, movementStepDependency: _movementStep));
            systems.Add(new SpawnRequestedZonesSystem(_contexts, _catalog));
            systems.Add(new EmitZoneEnterEffectsSystem(_contexts, _world, _catalog, combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(), combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(), combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>(), teamRelationDependency: _testComposition.Get<TeamRelation>(), zoneEffectEmitterDependency: _testComposition.Get<ZoneEffectEmitter>(), zoneFiringOrderDependency: _testComposition.Get<ZoneFiringOrder>()));
            systems.Add(new EmitZoneStayEffectsSystem(_contexts, _world, _catalog, combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(), combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(), combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>(), teamRelationDependency: _testComposition.Get<TeamRelation>(), zoneEffectEmitterDependency: _testComposition.Get<ZoneEffectEmitter>(), zoneFiringOrderDependency: _testComposition.Get<ZoneFiringOrder>()));
            systems.Add(new DestroyExpiredZonesSystem(_contexts));
            systems.Add(new CleanupZoneSpawnRequestsSystem(_contexts));
            systems.Add(new AdvanceProjectilesSystem(_contexts, _world, _catalog, claimedAimPointDependency: _testComposition.Get<ClaimedAimPoint>(), combatAimOriginDependency: _testComposition.Get<CombatAimOrigin>(), combatAimRayCastDependency: _testComposition.Get<CombatAimRayCast>(), combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(), combatInvulnerabilityDependency: _combatInvulnerability, combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(), combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>(), lookDirectionDependency: _testComposition.Get<LookDirection>(), parryWindowRulesDependency: _parryWindowRules, playerInteractionDependency: _testComposition.Get<PlayerInteraction>(), projectileDamageDependency: _testComposition.Get<ProjectileDamage>(), projectileFallDependency: _testComposition.Get<ProjectileFall>(), projectileImpactEmitterDependency: _testComposition.Get<ProjectileImpactEmitter>(), projectileLaunchCreatorDependency: _testComposition.Get<ProjectileLaunchCreator>(), projectileMotionDependency: _testComposition.Get<ProjectileMotion>(), projectilePredictionKeyDependency: _testComposition.Get<ProjectilePredictionKey>(), statusRemoverDependency: _testComposition.Get<StatusRemover>(), combatActionStateMachineDependency: _combatActionStateMachine, movementStepDependency: _movementStep));
            systems.Add(new CleanupProjectileSpawnRequestsSystem(_contexts));
            systems.Add(new ApplyStatusRequestsSystem(_contexts, _catalog, statusApplierDependency: _testComposition.Get<StatusApplier>(), statusCarrierFinderDependency: _testComposition.Get<StatusCarrierFinder>()));
            systems.Add(new EmitPeriodicStatusEffectsSystem(_contexts, _catalog, combatEffectEmitterDependency: _testComposition.Get<CombatEffectEmitter>()));
            systems.Add(new ExpireStatusesSystem(_contexts, combatStatusWriterDependency: _testComposition.Get<CombatStatusWriter>()));
            systems.Add(new CleanseStatusesSystem(_contexts, combatStatusWriterDependency: _testComposition.Get<CombatStatusWriter>(), statusCarrierFinderDependency: _testComposition.Get<StatusCarrierFinder>(), teamRelationDependency: _testComposition.Get<TeamRelation>()));
            systems.Add(new CleanupStatusRequestsSystem(_contexts));
            systems.Add(new RebuildStatModifiersSystem(_contexts, _catalog, lastingEffectStackScaler: _lastingEffectStackScaler));
            systems.Add(new ResolveCombatStatsSystem(_contexts));
            systems.Add(new ApplyKnockbackRequestsSystem(_contexts, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()));
            systems.Add(new ApplyStaggerRequestsSystem(_contexts, _catalog, staggerRulesDependency: _testComposition.Get<StaggerRules>()));
            systems.Add(new CleanupCombatEffectRequestsSystem(_contexts));
            systems.Add(new ValidateDamageRequestsSystem(_contexts, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()));
            systems.Add(new FilterDamageByPvPSystem(_contexts, playerInteractionDependency: _testComposition.Get<PlayerInteraction>()));
            systems.Add(new FilterParriedDamageSystem(_contexts, _world, _catalog, claimedAimPointDependency: _testComposition.Get<ClaimedAimPoint>(), combatAimOriginDependency: _testComposition.Get<CombatAimOrigin>(), combatAimRayCastDependency: _testComposition.Get<CombatAimRayCast>(), lookDirectionDependency: _testComposition.Get<LookDirection>(), parryWindowRulesDependency: _parryWindowRules, playerInteractionDependency: _testComposition.Get<PlayerInteraction>(), projectileLaunchCreatorDependency: _testComposition.Get<ProjectileLaunchCreator>(), projectilePredictionKeyDependency: _testComposition.Get<ProjectilePredictionKey>(), statusRemoverDependency: _testComposition.Get<StatusRemover>(), combatActionStateMachine: _combatActionStateMachine, movementStep: _movementStep));
            systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog, combatInvulnerabilityDependency: _combatInvulnerability));
            systems.Add(new ApplyDamageSystem(_contexts, _catalog, combatDamageDependency: _testComposition.Get<CombatDamage>(), combatInvisibilityDependency: _testComposition.Get<CombatInvisibility>(), combatInvulnerabilityDependency: _combatInvulnerability, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(), combatModeRules: _combatModeRules));
            systems.Add(new ApplyLifestealSystem(_contexts, _catalog, combatLifestealDependency: _testComposition.Get<CombatLifesteal>(), livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()));
            systems.Add(new ApplyHealSystem(_contexts, livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>()));
            systems.Add(new CleanupDamageRequestsSystem(_contexts));
            systems.Add(new CleanupHealRequestsSystem(_contexts));
            systems.Initialize();

            return systems;
        }

        private CombatCatalogData TestCatalog()
        {
            DamageTypeDefinition physical = _testComposition.Get<DamageTypeDefinition.DamageTypeDefinitionCreator>().Create(1);
            StatDefinition moveSpeed = _testComposition.Get<StatDefinition.StatDefinitionCreator>().Create(MOVE_SPEED_STAT_ID, CombatStatKind.MoveSpeed, BASE_MOVE_SPEED);
            StatDefinition damageDealt = _testComposition.Get<StatDefinition.StatDefinitionCreator>().Create(DAMAGE_DEALT_STAT_ID, CombatStatKind.DamageDealt, 1f);
            StatDefinition damageTaken = _testComposition.Get<StatDefinition.StatDefinitionCreator>().Create(DAMAGE_TAKEN_STAT_ID, CombatStatKind.DamageTaken, 1f);

            StatusDefinition inspiration = LastingStatus(INSPIRATION_STATUS_ID, 60, new ModifyStatLastingEffectData(moveSpeed, 0f, BATTLE_CRY_SPEED_MULTIPLIER));
            StatusDefinition markStatus = LastingStatus(MARK_STATUS_ID, 60, new ModifyStatLastingEffectData(damageTaken, 0f, MARK_DAMAGE_TAKEN_MULTIPLIER));
            StatusDefinition smoke = LastingStatus(SMOKE_STATUS_ID, SMOKE_SCREEN_INVULNERABLE_TICKS, new InvulnerabilityLastingEffectData(true));
            StatusDefinition slow = LastingStatus(SLOW_STATUS_ID, TRAP_PERIOD_TICKS, new ModifyStatLastingEffectData(moveSpeed, 0f, 0.5f));
            StatusDefinition frenzy = LastingStatus(FRENZY_STATUS_ID, 60, new ModifyStatLastingEffectData(moveSpeed, 0f, 1.5f));
            StatusDefinition lifesteal = LastingStatus(LIFESTEAL_STATUS_ID, LIFESTEAL_TICKS, new LifestealLastingEffectData(0.5f));

            CombatHitShapeDefinition sector = new CombatHitShapeDefinition(
                CombatHitShapeType.YawSector,
                Vector3.zero,
                2.5f,
                TARGET_HEIGHT,
                60f,
                0,
                1f
            );

            AbilityDefinition dashStrike = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(
                DASH_STRIKE_ID,
                new TargetsInVolumeCombatTargetingData(sector, 4),
                new DamageCombatEffectData(DASH_STRIKE_DAMAGE, physical)
            )
                .WithCooldownTicks(30)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition shockwave = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(
                SHOCKWAVE_ID,
                new RadialAroundSelfCombatTargetingData(3f),
                new DamageCombatEffectData(20f, physical),
                new KnockbackCombatEffectData(8f)
            )
                .WithCooldownTicks(45)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition heal = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(
                HEAL_ID,
                new SelfCombatTargetingData(),
                new HealCombatEffectData(25f)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition battleCry = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(
                BATTLE_CRY_ID,
                new RadialAroundSelfCombatTargetingData(
                    8f,
                    CombatRuntimeLimits.TARGET_CAPACITY,
                    CombatTargetSide.Allies,
                    true
                ),
                new ApplyStatusCombatEffectData(inspiration)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition mark = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(
                MARK_ID,
                new AimedTargetCombatTargetingData(MARK_REACH),
                new ApplyStatusCombatEffectData(markStatus)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition nearestStrike = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(
                NEAREST_STRIKE_ID,
                new TargetsInVolumeCombatTargetingData(sector, 1),
                new DamageCombatEffectData(NEAREST_STRIKE_DAMAGE, physical)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition leap = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(LEAP_ID, new SelfCombatTargetingData())
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4)
                .WithSelfImpulse(new AbilitySelfImpulse(LEAP_SPEED, LEAP_LIFT_SHARE, true));

            AbilityDefinition secondWind = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(
                SECOND_WIND_ID,
                new SelfCombatTargetingData(),
                new HealCombatEffectData(10f),
                new CleanseCombatEffectData()
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition smokeScreen = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(
                SMOKE_SCREEN_ID,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(smoke)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            ZoneDefinition trapZone = _testComposition.Get<ZoneDefinition.ZoneDefinitionCreator>().Create(
                TRAP_ZONE_ID,
                2f,
                2f,
                TRAP_LIFETIME_TICKS,
                TRAP_PERIOD_TICKS
            )
                .WithStayEffects(
                    new DamageCombatEffectData(TRAP_DAMAGE, physical),
                    new ApplyStatusCombatEffectData(slow)
                );

            AbilityDefinition trap = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(
                TRAP_ID,
                new DirectionCombatTargetingData(4f),
                new SpawnZoneCombatEffectData(trapZone)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            EffectSetDefinition parryStagger = _testComposition.Get<EffectSetDefinition.EffectSetDefinitionCreator>().Create(PARRY_STAGGER_SET_ID, new StaggerCombatEffectData(PARRY_STAGGER_TICKS));
            EffectSetDefinition parryPush = _testComposition.Get<EffectSetDefinition.EffectSetDefinitionCreator>().Create(PARRY_PUSH_SET_ID, new KnockbackCombatEffectData(PARRY_PUSH_FORCE));
            StatusDefinition parryWindow = LastingStatus(PARRY_STATUS_ID, PARRY_WINDOW_TICKS, new ParryWindowLastingEffectData(parryStagger));
            StatusDefinition pushingParryWindow = LastingStatus(PUSHING_PARRY_STATUS_ID, PARRY_WINDOW_TICKS, new ParryWindowLastingEffectData(parryPush));

            AbilityDefinition parry = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(
                PARRY_ID,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(parryWindow)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition pushingParry = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(
                PUSHING_PARRY_ID,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(pushingParryWindow)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            StatusDefinition burn = _testComposition.Get<StatusDefinition.StatusDefinitionCreator>().Create(
                BURN_STATUS_ID,
                60,
                10,
                new DamageCombatEffectData(2f, physical)
            );

            ProjectileDefinition arrow = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>().Create(
                ARROW_PROJECTILE_ID,
                30f,
                0f,
                0.05f,
                new DamageCombatEffectData(5f, physical),
                new ApplyStatusCombatEffectData(burn)
            )
                .WithLifetimeTicks(90)
                .WithMaxSubstep(0.5f);

            AbilityDefinition burningVolley = _testComposition.Get<AbilityDefinition.AbilityDefinitionCreator>().Create(
                BURNING_VOLLEY_ID,
                new SelfCombatTargetingData(),
                VolleyEffects(arrow, frenzy, lifesteal)
            )
                .WithCooldownTicks(90)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            return new CombatCatalogData(
                new[] { dashStrike, shockwave, heal, burningVolley, battleCry, mark, leap, smokeScreen, trap, parry, secondWind, nearestStrike, pushingParry },
                new[] { burn, inspiration, markStatus, smoke, parryWindow, slow, pushingParryWindow, frenzy, lifesteal },
                new[] { moveSpeed, damageDealt, damageTaken },
                new[] { physical },
                new WeaponDefinition[0],
                new[] { arrow },
                new[] { trapZone })
                .WithEffectSets(parryStagger, parryPush);
        }

        private CombatEffectData[] VolleyEffects(ProjectileDefinition arrow, StatusDefinition frenzy, StatusDefinition lifesteal)
        {
            CombatEffectData[] effects = new CombatEffectData[VOLLEY_PROJECTILE_COUNT + 2];

            for (int index = 0; index < VOLLEY_PROJECTILE_COUNT; index++)
                effects[index] = new SpawnProjectileCombatEffectData(arrow);

            effects[VOLLEY_PROJECTILE_COUNT] = new ApplyStatusCombatEffectData(lifesteal);
            effects[VOLLEY_PROJECTILE_COUNT + 1] = new ApplyStatusCombatEffectData(frenzy);

            return effects;
        }

        private StatusDefinition LastingStatus(ushort id, int durationTicks, LastingEffectData effect)
        {
            return _testComposition.Get<StatusDefinition.StatusDefinitionCreator>().Create(id, durationTicks, LASTING_ONLY_PERIOD_TICKS)
                .WithStackScope(StatusStackScope.PerSource)
                .WithLastingEffects(effect);
        }

        private int ZoneCount()
        {
            return _contexts.game.GetGroup(GameMatcher.Zone).count;
        }

        private int ProjectileCount()
        {
            return _contexts.game.GetGroup(GameMatcher.Projectile).count;
        }

        private void StartAbility(GameEntity caster, ushort abilityId, byte slot)
        {
            StartAbility(caster, abilityId, slot, 1u);
        }

        private void StartAbility(GameEntity caster, ushort abilityId, byte slot, uint activeTick)
        {
            AbilityDefinition definition = _catalog.Definitions.AbilityById(abilityId);
            uint windup = definition != null && definition.WindupTicks > 1 ? (uint)definition.WindupTicks : 1u;
            uint startedAtTick = activeTick - windup;

            caster.ReplaceAbilityLoadout(
                slot == 0 ? abilityId : (ushort)0,
                slot == 1 ? abilityId : (ushort)0,
                slot == 2 ? abilityId : (ushort)0
            );
            caster.ReplaceInput(new InputCommand(activeTick, float2.zero, 0f, 0f, false));
            caster.ReplaceCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Ability,
                    DefinitionId = abilityId,
                    PhaseIndex = (byte)CombatActionPhase.Active,
                    PhaseStartedAtTick = activeTick,
                    PhaseEndsAtTick = activeTick + 1u,
                    ActionStartedAtTick = startedAtTick,
                    ActionInstanceId = activeTick,
                    ComboIndex = slot,
                    ClaimedTick = activeTick,
                    RequestId = (ushort)activeTick
                }
            );
        }

        private void StartMark(GameEntity caster, GameEntity target, uint tick)
        {
            StartAbility(caster, MARK_ID, 0, tick);
            caster.ReplaceCombatActionTarget(target.networkId.Value);
        }

        private void ResetActionToIdle(GameEntity entity)
        {
            entity.ReplaceCombatActionState(_testComposition.Get<CombatActionStateMachine>().Idle);
        }

        private GameEntity Caster(uint networkId, float3 position)
        {
            return CreateCombatant(networkId, position, CASTER_TEAM);
        }

        private GameEntity CreateEnemy(uint networkId, float3 position)
        {
            return CreateCombatant(networkId, position, ENEMY_TEAM);
        }

        private GameEntity CreateCombatant(uint networkId, float3 position, byte teamId)
        {
            CombatStatBuffer stats = new CombatStatBuffer(new[]
            { _statDefinitionCreator.Create(MOVE_SPEED_STAT_ID, CombatStatKind.MoveSpeed, BASE_MOVE_SPEED), _statDefinitionCreator.Create(DAMAGE_DEALT_STAT_ID, CombatStatKind.DamageDealt, 1f), _statDefinitionCreator.Create(DAMAGE_TAKEN_STAT_ID, CombatStatKind.DamageTaken, 1f)
            });

            GameEntity entity = _contexts.game.CreateEntity();
            entity.AddNetworkId(networkId);
            entity.AddPosition(position);
            entity.AddVelocity(float3.zero);
            entity.AddCapsuleShape(TARGET_RADIUS, TARGET_HEIGHT);
            entity.AddHealth(100f, 100f);
            entity.AddLastDamagedTick(0u);
            entity.AddTeamId(teamId);
            entity.AddPvPEnabled(false);
            entity.AddInput(default(InputCommand));
            entity.AddCombatActionState(_combatActionStateMachine.Idle);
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
                Stats = { MoveSpeed = BASE_MOVE_SPEED },
                Combat = { EquippedWeaponId = (ushort)CombatActionId.Katana },
                Stamina = { Current = new DodgeDefinition().StaminaMax },
                Abilities = { SlotOneCharges = 1, SlotTwoCharges = 1, SlotThreeCharges = 1 },
            };
        }

        private InputCommand PressAbility(uint tick, PlayerInputButtons button)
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
                tick
            );
        }

        private InputCommand AimAbility(uint tick, PlayerInputButtons button, uint aimTargetNetworkId, float3 aimPoint)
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
                tick,
                aimPoint: aimPoint,
                aimTargetNetworkId: aimTargetNetworkId
            );
        }

        private InputCommand Idle(uint tick)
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

        private sealed class BlockWorld : IWorld
        {
            private readonly HashSet<int3> _solidBlocks = new();

            public void AddStone(int3 worldPosition)
            {
                _solidBlocks.Add(worldPosition);
            }

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return _solidBlocks.Contains(worldPosition);
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }

        private sealed class FixedSideAimTargets : IAimTargetFilter
        {
            private readonly CombatTargetSide _sideOfEveryone;

            public FixedSideAimTargets(CombatTargetSide sideOfEveryone)
            {
                _sideOfEveryone = sideOfEveryone;
            }

            public bool Accepts(uint targetNetworkId, CombatTargetSide side)
            {
                return side == CombatTargetSide.Everyone || side == _sideOfEveryone;
            }
        }
    }
}