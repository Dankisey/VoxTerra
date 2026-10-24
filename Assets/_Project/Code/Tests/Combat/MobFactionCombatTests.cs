using System.Collections.Generic;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Hitboxes;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class MobFactionCombatTests
    {
        private const uint SOURCE_ID = 1u;
        private const uint TARGET_ID = 2u;
        private const byte PLAYER_TEAM = 0;
        private const byte OTHER_PLAYER_TEAM = 1;
        private const float HEALTH = 20f;
        private const float BODY_RADIUS = 0.4f;
        private const float BODY_HEIGHT = 1.6f;
        private const float PICK_RADIUS = 3f;
        private const byte BODY_ZONE = 0;
        private const float FULL_DAMAGE = 1f;
        private const int ONE_TARGET = 1;

        private Contexts _contexts;
        private readonly MobFactionRules _mobFactionRules;
        private readonly PlayerInteraction _playerInteraction;
        private readonly TeamRelation _teamRelation;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobFactionCombatTests()
        {
            _mobFactionRules = _testComposition.Get<MobFactionRules>();
            _playerInteraction = _testComposition.Get<PlayerInteraction>();
            _teamRelation = _testComposition.Get<TeamRelation>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
        }

        [TearDown]
        public void TearDown()
        {
            _contexts.game.DestroyAllEntities();
            _contexts.game.Reset();
        }

        [TestCase(MobFactionRelation.Neutral, false, false)]
        [TestCase(MobFactionRelation.Friendly, true, false)]
        [TestCase(MobFactionRelation.Hostile, false, true)]
        public void MobFaction_OverridesEqualTeamsInTargetSides(MobFactionRelation relation, bool isAlly, bool isEnemy)
        {
            GameEntity source = CreateMob(SOURCE_ID, MobFaction.Creatures, MobFaction.Creatures, relation);
            GameEntity target = CreateMob(TARGET_ID, MobFaction.Creatures, MobFaction.Creatures, relation);

            Assert.That(_teamRelation.AreAllies(source, target), Is.EqualTo(isAlly));
            Assert.That(_teamRelation.AreEnemies(source, target), Is.EqualTo(isEnemy));
            Assert.That(_teamRelation.Matches(source, target, CombatTargetSide.Allies), Is.EqualTo(isAlly));
            Assert.That(_teamRelation.Matches(source, target, CombatTargetSide.Enemies), Is.EqualTo(isEnemy));
            Assert.That(_teamRelation.Matches(source, target, CombatTargetSide.Everyone), Is.True);
            Assert.That(_teamRelation.AreAllies(source, source), Is.True);
            Assert.That(_teamRelation.AreEnemies(source, source), Is.False);
        }

        [TestCase(PLAYER_TEAM)]
        [TestCase(CombatTeams.CREATURES)]
        public void MobPlayerHostility_UsesPlayersFactionRegardlessOfPlayerTeam(byte playerTeam)
        {
            GameEntity mob = CreateMob(SOURCE_ID, MobFaction.Creatures, MobFaction.Players, MobFactionRelation.Hostile);
            GameEntity player = CreatePlayer(TARGET_ID, playerTeam, false);

            Assert.That(_teamRelation.AreEnemies(mob, player), Is.True);
            Assert.That(_teamRelation.AreEnemies(player, mob), Is.True);
            Assert.That(_teamRelation.AreAllies(mob, player), Is.False);
            Assert.That(_playerInteraction.CanDamage(player, mob), Is.True);
        }

        [TestCase(PLAYER_TEAM, false, false, true, false)]
        [TestCase(OTHER_PLAYER_TEAM, false, false, false, false)]
        [TestCase(OTHER_PLAYER_TEAM, true, false, false, false)]
        [TestCase(OTHER_PLAYER_TEAM, true, true, false, true)]
        public void PlayerPairs_KeepTeamAndMutualPvP(byte targetTeam, bool sourcePvP, bool targetPvP, bool isAlly, bool canDamage)
        {
            GameEntity source = CreatePlayer(SOURCE_ID, PLAYER_TEAM, sourcePvP);
            GameEntity target = CreatePlayer(TARGET_ID, targetTeam, targetPvP);

            Assert.That(_teamRelation.AreAllies(source, target), Is.EqualTo(isAlly));
            Assert.That(_teamRelation.AreEnemies(source, target), Is.EqualTo(isAlly == false));
            Assert.That(_playerInteraction.CanDamage(source, target), Is.EqualTo(canDamage));
        }

        [TestCase(MobFactionRelation.Neutral, false, false)]
        [TestCase(MobFactionRelation.Friendly, false, true)]
        [TestCase(MobFactionRelation.Hostile, true, false)]
        public void AimFilter_UsesTheSameFactionSide(MobFactionRelation relation, bool acceptsEnemy, bool acceptsAlly)
        {
            GameEntity owner = CreatePlayer(SOURCE_ID, PLAYER_TEAM, false);
            CreateMob(TARGET_ID, MobFaction.Creatures, MobFaction.Players, relation);
            EntityAimTargetFilter filter = new EntityAimTargetFilter(_contexts.game, owner,
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobFactionRulesDependency: _mobFactionRules,
                playerInteractionDependency: _playerInteraction,
                teamRelationDependency: _teamRelation
            );

            Assert.That(filter.Accepts(TARGET_ID, CombatTargetSide.Enemies), Is.EqualTo(acceptsEnemy));
            Assert.That(filter.Accepts(TARGET_ID, CombatTargetSide.Allies), Is.EqualTo(acceptsAlly));
        }

        [Test]
        public void KnownFactionTargetWithoutTeam_IsStillEligibleForAim()
        {
            GameEntity owner = CreatePlayer(SOURCE_ID, PLAYER_TEAM, false);
            GameEntity target = CreateMob(TARGET_ID, MobFaction.Creatures, MobFaction.Players, MobFactionRelation.Hostile);
            target.RemoveTeamId();
            EntityAimTargetFilter filter = new EntityAimTargetFilter(_contexts.game, owner,
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                mobFactionRulesDependency: _mobFactionRules,
                playerInteractionDependency: _playerInteraction,
                teamRelationDependency: _teamRelation
            );

            Assert.That(filter.Accepts(TARGET_ID, CombatTargetSide.Enemies), Is.True);
        }

        [TestCase(MobFactionRelation.Neutral, CombatTargetSide.Enemies, 0)]
        [TestCase(MobFactionRelation.Neutral, CombatTargetSide.Allies, 0)]
        [TestCase(MobFactionRelation.Friendly, CombatTargetSide.Allies, ONE_TARGET)]
        [TestCase(MobFactionRelation.Hostile, CombatTargetSide.Enemies, ONE_TARGET)]
        public void VolumePicker_ExcludesNeutralAndSelectsTheConfiguredSide(MobFactionRelation relation, CombatTargetSide side, int expectedCount)
        {
            GameEntity source = CreateMob(SOURCE_ID, MobFaction.Creatures, MobFaction.Creatures, relation);
            GameEntity target = CreateMob(TARGET_ID, MobFaction.Creatures, MobFaction.Creatures, relation);
            List<GameEntity> candidates = new List<GameEntity> { target };
            CombatHitShape volume = new CombatHitShape(CombatHitShapeType.Sphere,
                source.position.Value + new float3(0f, 1f, 0f), 0f, PICK_RADIUS, 0f, 0f, BODY_ZONE, FULL_DAMAGE);
            AbilityTargetBuffer result = default;

            using (MovementTestWorld world = new MovementTestWorld())
            {
                CombatTargetPicker picker = new CombatTargetPicker(world,
                    combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                    combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(),
                    combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>(),
                    teamRelationDependency: _teamRelation
                );
                picker.Pick(volume, source, SOURCE_ID, side, false, ONE_TARGET, candidates, ref result);
            }

            Assert.That(result.Count, Is.EqualTo(expectedCount));

            if (expectedCount > 0)
                Assert.That(result.NetworkIdAt(0), Is.EqualTo(TARGET_ID));
        }

        [Test]
        public void Neutrality_DoesNotMakeTheTargetImmuneToManualCombat()
        {
            GameEntity source = CreateMob(SOURCE_ID, MobFaction.Creatures, MobFaction.Creatures, MobFactionRelation.Neutral);
            GameEntity target = CreateMob(TARGET_ID, MobFaction.Creatures, MobFaction.Creatures, MobFactionRelation.Neutral);

            Assert.That(_teamRelation.Matches(source, target, CombatTargetSide.Enemies), Is.False);
            Assert.That(_playerInteraction.CanDamage(source, target), Is.True);
            Assert.That(_playerInteraction.CanAffect(source, target), Is.True);
        }

        [Test]
        public void CharactersWithoutFaction_KeepLegacyTeamTargeting()
        {
            GameEntity source = CreatePlayer(SOURCE_ID, PLAYER_TEAM, false);
            GameEntity target = CreateCharacter(TARGET_ID, PLAYER_TEAM);

            Assert.That(_teamRelation.AreAllies(source, target), Is.True);
            target.ReplaceTeamId(OTHER_PLAYER_TEAM);
            Assert.That(_teamRelation.AreEnemies(source, target), Is.True);
            target.RemoveTeamId();
            Assert.That(_teamRelation.AreEnemies(source, target), Is.True);
        }

        private GameEntity CreateMob(uint id, MobFaction faction, MobFaction otherFaction, MobFactionRelation relation)
        {
            GameEntity mob = CreateCharacter(id, CombatTeams.CREATURES);
            mob.isMob = true;
            ulong otherBit = _mobFactionRules.BitOf(otherFaction);
            ulong friendly = relation == MobFactionRelation.Friendly ? otherBit : 0UL;
            ulong hostile = relation == MobFactionRelation.Hostile ? otherBit : 0UL;
            mob.AddMobFaction(faction, friendly, hostile);

            return mob;
        }

        private GameEntity CreatePlayer(uint id, byte team, bool isPvPEnabled)
        {
            GameEntity player = CreateCharacter(id, team);
            player.isPlayer = true;
            player.AddPvPEnabled(isPvPEnabled);

            return player;
        }

        private GameEntity CreateCharacter(uint id, byte team)
        {
            GameEntity entity = _contexts.game.CreateEntity();
            entity.AddNetworkId(id);
            entity.AddTeamId(team);
            entity.AddHealth(HEALTH, HEALTH);
            float horizontal = id == SOURCE_ID ? 0f : 1f;
            entity.AddPosition(new float3(horizontal, MovementTestWorld.GROUND_HEIGHT, 0f));
            entity.AddRotation(quaternion.identity);
            entity.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);

            return entity;
        }
    }
}
