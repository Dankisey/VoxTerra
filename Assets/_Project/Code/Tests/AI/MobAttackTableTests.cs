using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Pack;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobAttackChooserTests
    {
        private const uint MOB_ID = 7u;
        private const int WORLD_SEED = 1234;
        private const uint TICK = 500u;
        private const uint ALL_READY = 0b111u;
        private const int ROLLS = 3000;
        private const float SHARE_TOLERANCE = 0.04f;
        private readonly MobAttackChooser _mobAttackChooser = new MobAttackChooser();
        [Test]
        public void OnlyRowsWhoseBandHoldsTheDistance_ArePicked()
        {
            MobSituation situation = Situation(
                new MobAttackOption(null, 2f),
                new MobAttackOption(null, 5f).WithMinDistance(2f),
                new MobAttackOption(null, 9f).WithMinDistance(5f)
            );

            for (uint tick = TICK; tick < TICK + 50u; tick++)
            {
                situation.Tick = tick;

                Assert.That(_mobAttackChooser.TryChoose(situation, 1f, out int near), Is.True);
                Assert.That(near, Is.EqualTo(0));
                Assert.That(_mobAttackChooser.TryChoose(situation, 3f, out int middle), Is.True);
                Assert.That(middle, Is.EqualTo(1));
            }

            Assert.That(_mobAttackChooser.TryChoose(situation, 10f, out _), Is.False, "No range band reaches the target");
        }

        [Test]
        public void RowOnCooldown_IsNotPickedWhileTheOtherFits()
        {
            MobSituation situation = Situation(new MobAttackOption(null, 5f), new MobAttackOption(null, 5f));
            situation.ReadyAttacks = 0b10u;

            for (uint tick = TICK; tick < TICK + 50u; tick++)
            {
                situation.Tick = tick;
                Assert.That(_mobAttackChooser.TryChoose(situation, 1f, out int index), Is.True);
                Assert.That(index, Is.EqualTo(1));
            }

            situation.ReadyAttacks = 0u;
            Assert.That(_mobAttackChooser.TryChoose(situation, 1f, out _), Is.False, "All rows are on cooldown");
        }

        [Test]
        public void Weights_SetHowOftenARowIsPicked()
        {
            MobSituation situation = Situation(new MobAttackOption(null, 5f).WithWeight(3), new MobAttackOption(null, 5f));
            int heavyPicks = 0;

            for (uint tick = 0u; tick < ROLLS; tick++)
            {
                situation.Tick = tick;
                _mobAttackChooser.TryChoose(situation, 1f, out int index);

                if (index == 0)
                    heavyPicks++;
            }

            Assert.That(heavyPicks / (float)ROLLS, Is.EqualTo(0.75f).Within(SHARE_TOLERANCE));
        }

        [Test]
        public void SameCreatureAndTick_PickTheSameRow_OtherSeedMayNot()
        {
            MobSituation situation = Situation(new MobAttackOption(null, 5f), new MobAttackOption(null, 5f), new MobAttackOption(null, 5f));
            bool hasDifference = false;

            for (uint tick = TICK; tick < TICK + 200u; tick++)
            {
                situation.Tick = tick;
                situation.WorldSeed = WORLD_SEED;
                _mobAttackChooser.TryChoose(situation, 1f, out int first);
                _mobAttackChooser.TryChoose(situation, 1f, out int repeated);
                situation.WorldSeed = WORLD_SEED + 1;
                _mobAttackChooser.TryChoose(situation, 1f, out int otherSeed);

                Assert.That(repeated, Is.EqualTo(first));
                hasDifference |= otherSeed != first;
            }

            Assert.That(hasDifference, Is.True);
        }

        private MobSituation Situation(params MobAttackOption[] attacks)
        {
            return new MobSituation
            {
                Tick = TICK,
                WorldSeed = WORLD_SEED,
                NetworkId = MOB_ID,
                Attacks = attacks,
                ReadyAttacks = ALL_READY
            };
        }
    }

    [TestFixture]
    public sealed class MobAttackCooldownTests
    {
        private const uint TICK = 1000u;
        private const uint MOB_ID = 7u;
        private const uint TARGET_ID = 42u;
        private const ushort SPECIES_ID = 1;
        private const ushort ATTACK_ID = 301;
        private const int COOLDOWN_TICKS = 90;
        private const float FULL_HEALTH = 60f;

        private Contexts _contexts;
        private GameContext _game;
        private CombatActionDefinition _attack;
        private MobSpeciesDefinition _species;
        private MobSettings _settings;
        private StartRequestedMobAttacksSystem _start;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly MobFactionRules _mobFactionRules;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobAttackCooldownTests()
        {
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _mobFactionRules = _testComposition.Get<MobFactionRules>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _game = _contexts.game;
            _game.SetSimulationTick((int)TICK);
            _attack = _combatActionDefinitionCreator.Create(ATTACK_ID);
            _species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, null)
                .WithAttacks(new MobAttackOption(_attack, 5f).WithCooldownTicks(COOLDOWN_TICKS));
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_species);
            _start = new StartRequestedMobAttacksSystem(_contexts, _settings,
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobAttackStarterDependency: _testComposition.Get<MobAttackStarter>(),
                packAttackPermissionRulesDependency: _testComposition.Get<PackAttackPermissionRules>(),
                teamRelationDependency: _testComposition.Get<TeamRelation>()
            );
        }

        [TearDown]
        public void TearDown()
        {
            _game.DestroyAllEntities();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_attack);
        }

        [Test]
        public void StartedRow_IsOnCooldownUntilItsTick()
        {
            GameEntity mob = ReadyMob();

            mob.AddMobAttackSelfRequest(0f, 0);
            _start.Execute();

            Assert.That(mob.combatActionState.Value.DefinitionId, Is.EqualTo(ATTACK_ID));
            Assert.That(mob.mobAttackCooldowns.Value.ReadyAtTickOf(0), Is.EqualTo(TICK + COOLDOWN_TICKS));

            mob.ReplaceCombatActionState(_combatActionStateMachine.Idle);
            _game.ReplaceSimulationTick((int)(TICK + COOLDOWN_TICKS - 1u));
            mob.AddMobAttackSelfRequest(0f, 0);
            _start.Execute();

            Assert.That(mob.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.None), "Cooldown is still active");
            Assert.That(mob.hasMobAttackSelfRequest, Is.False, "The request is removed even without starting");

            _game.ReplaceSimulationTick((int)(TICK + COOLDOWN_TICKS));
            mob.AddMobAttackSelfRequest(0f, 0);
            _start.Execute();

            Assert.That(mob.combatActionState.Value.ActionId, Is.EqualTo((ushort)CombatActionId.CreatureAttack));
        }

        [Test]
        public void LaterCombatPhase_ShortensOnlyNewCooldowns_AndRoundsUpToAWholeTick()
        {
            _species.WithLaterPhaseCooldownShare(0.75f);
            GameEntity mob = ReadyMob();
            mob.AddMobCombatPhase(1);
            mob.AddMobAttackSelfRequest(0f, 0);
            _start.Execute();

            Assert.That(mob.mobAttackCooldowns.Value.ReadyAtTickOf(0), Is.EqualTo(TICK + 68u));
            Assert.That(mob.combatActionState.Value.PhaseEndsAtTick - mob.combatActionState.Value.PhaseStartedAtTick,
                Is.EqualTo((uint)_attack.WindupTicks), "Windup is not accelerated");
        }

        private GameEntity ReadyMob()
        {
            GameEntity mob = _game.CreateEntity();
            mob.isMob = true;
            mob.AddNetworkId(MOB_ID);
            mob.AddMobSpeciesId(SPECIES_ID);
            mob.AddMobFaction(MobFaction.Creatures, 0UL, _mobFactionRules.BitOf(MobFaction.Players));
            mob.AddPosition(float3.zero);
            mob.AddHealth(FULL_HEALTH, FULL_HEALTH);
            mob.AddCombatActionState(_combatActionStateMachine.Idle);
            mob.AddMobAttackCooldowns(default(MobAttackCooldownBuffer));
            mob.isCanPerformCombatActions = true;
            mob.isCanPerformLandOnlyActions = true;
            GameEntity target = _game.CreateEntity();
            target.isPlayer = true;
            target.AddNetworkId(TARGET_ID);
            target.AddPosition(new float3(0f, 0f, 2f));
            target.AddHealth(FULL_HEALTH, FULL_HEALTH);
            mob.AddMobTarget(TARGET_ID, target.position.Value, TICK, false);

            return mob;
        }
    }
}
