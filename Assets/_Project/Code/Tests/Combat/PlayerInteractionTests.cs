using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.LastingEffects;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Status;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class PlayerInteractionTests
    {
        private const uint CASTER = 1u;
        private const uint OTHER = 2u;
        private const byte CASTER_TEAM = 1;
        private const byte OTHER_TEAM = 2;
        private const float PUSH_FORCE = 8f;
        private const float HEAL_AMOUNT = 10f;
        private const int STAGGER_TICKS = 12;
        private const int TICK = 10;
        private const ushort IFRAMES_STATUS_ID = 9;
        private const int IFRAMES_TICKS = 7;
        private const ushort ENEMY_STATUS_ID = 8;

        private Contexts _contexts;
        private CombatCatalogData _definitions;
        private StatusDefinition _iframes;
        private StatusDefinition _enemyStatus;
        private readonly CombatEffectEmitter _combatEffectEmitter;
        private readonly StatusApplier _statusApplier;
        private readonly StatusDefinition.StatusDefinitionCreator _statusDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PlayerInteractionTests()
        {
            _combatEffectEmitter = _testComposition.Get<CombatEffectEmitter>();
            _statusApplier = _testComposition.Get<StatusApplier>();
            _statusDefinitionCreator = _testComposition.Get<StatusDefinition.StatusDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick(TICK);
            _iframes = _statusDefinitionCreator.Create(IFRAMES_STATUS_ID, IFRAMES_TICKS, 1)
                .WithStackScope(StatusStackScope.PerSource)
                .WithLastingEffects(new InvulnerabilityLastingEffectData(false));
            _enemyStatus = _statusDefinitionCreator.Create(ENEMY_STATUS_ID, IFRAMES_TICKS, 1)
                .WithStackScope(StatusStackScope.PerSource)
                .WithLastingEffects(new InvisibilityLastingEffectData());
            _definitions = new CombatCatalogData(
                new AbilityDefinition[0],
                new[] { _iframes, _enemyStatus },
                new StatDefinition[0],
                new DamageTypeDefinition[0],
                new WeaponDefinition[0],
                new ProjectileDefinition[0]
            );
        }

        [TearDown]
        public void TearDown()
        {
            _contexts.Reset();
            UnityEngine.Object.DestroyImmediate(_iframes);
            UnityEngine.Object.DestroyImmediate(_enemyStatus);
        }

        [Test]
        public void KickOnAnEnemyPlayer_WithoutMutualPvP_DoesNothing()
        {
            CreatePlayer(CASTER, CASTER_TEAM, isPvPEnabled: true);
            CreatePlayer(OTHER, OTHER_TEAM, isPvPEnabled: false);

            Emit(new KnockbackCombatEffectData(PUSH_FORCE), OTHER);

            Assert.That(_contexts.game.GetGroup(GameMatcher.KnockbackRequest).count, Is.EqualTo(0));
        }

        [Test]
        public void KickOnAnEnemyPlayer_WithMutualPvP_Pushes()
        {
            CreatePlayer(CASTER, CASTER_TEAM, isPvPEnabled: true);
            CreatePlayer(OTHER, OTHER_TEAM, isPvPEnabled: true);

            Emit(new KnockbackCombatEffectData(PUSH_FORCE), OTHER);

            Assert.That(_contexts.game.GetGroup(GameMatcher.KnockbackRequest).count, Is.EqualTo(1));
        }

        [Test]
        public void HelpForAnAllyPlayer_WithoutPvP_StillLands()
        {
            CreatePlayer(CASTER, CASTER_TEAM, isPvPEnabled: false);
            CreatePlayer(OTHER, CASTER_TEAM, isPvPEnabled: false);

            Emit(new HealCombatEffectData(HEAL_AMOUNT), OTHER);

            Assert.That(_contexts.game.GetGroup(GameMatcher.HealRequest).count, Is.EqualTo(1));
        }

        [Test]
        public void KickOnANonPlayer_IgnoresPvP()
        {
            CreatePlayer(CASTER, CASTER_TEAM, isPvPEnabled: false);
            CreateCreature(OTHER, OTHER_TEAM);

            Emit(new KnockbackCombatEffectData(PUSH_FORCE), OTHER);

            Assert.That(_contexts.game.GetGroup(GameMatcher.KnockbackRequest).count, Is.EqualTo(1));
        }

        [Test]
        public void KickOnAnEnemyInDodgeFrames_NeitherPushesNorStaggers()
        {
            CreatePlayer(CASTER, CASTER_TEAM, isPvPEnabled: true);
            GameEntity dodger = CreateCreature(OTHER, OTHER_TEAM);
            _statusApplier.Apply(dodger, _iframes, OTHER, 1f, (uint)TICK);

            Emit(new KnockbackCombatEffectData(PUSH_FORCE), OTHER);
            Emit(new StaggerCombatEffectData(STAGGER_TICKS), OTHER);

            Assert.That(_contexts.game.GetGroup(GameMatcher.KnockbackRequest).count, Is.EqualTo(0));
            Assert.That(_contexts.game.GetGroup(GameMatcher.StaggerRequest).count, Is.EqualTo(0));
        }

        [Test]
        public void StatusFromAnEnemy_DoesNotLandOnAnInvulnerableTarget()
        {
            CreatePlayer(CASTER, CASTER_TEAM, isPvPEnabled: true);
            GameEntity dodger = CreateCreature(OTHER, OTHER_TEAM);
            _statusApplier.Apply(dodger, _iframes, OTHER, 1f, (uint)TICK);

            Emit(new ApplyStatusCombatEffectData(_enemyStatus), OTHER);

            Assert.That(_contexts.game.GetGroup(GameMatcher.StatusApplyRequest).count, Is.EqualTo(0));
        }

        [Test]
        public void HealForAnAllyInDodgeFrames_StillLands()
        {
            CreatePlayer(CASTER, CASTER_TEAM, isPvPEnabled: false);
            GameEntity ally = CreatePlayer(OTHER, CASTER_TEAM, isPvPEnabled: false);
            ally.AddCombatStatuses(default(CombatStatusBuffer));
            _statusApplier.Apply(ally, _iframes, OTHER, 1f, (uint)TICK);

            Emit(new HealCombatEffectData(HEAL_AMOUNT), OTHER);

            Assert.That(_contexts.game.GetGroup(GameMatcher.HealRequest).count, Is.EqualTo(1));
        }

        [Test]
        public void KickOnAnEnemy_AfterItsDodgeFramesEnd_PushesAgain()
        {
            CreatePlayer(CASTER, CASTER_TEAM, isPvPEnabled: true);
            GameEntity dodger = CreateCreature(OTHER, OTHER_TEAM);
            _statusApplier.Apply(dodger, _iframes, OTHER, 1f, (uint)TICK);
            _contexts.game.ReplaceSimulationTick(TICK + IFRAMES_TICKS);

            Emit(new KnockbackCombatEffectData(PUSH_FORCE), OTHER);

            Assert.That(_contexts.game.GetGroup(GameMatcher.KnockbackRequest).count, Is.EqualTo(1));
        }

        private GameEntity CreatePlayer(uint networkId, byte teamId, bool isPvPEnabled)
        {
            GameEntity entity = _contexts.game.CreateEntity();
            entity.isPlayer = true;
            entity.AddNetworkId(networkId);
            entity.AddTeamId(teamId);
            entity.AddPvPEnabled(isPvPEnabled);

            return entity;
        }

        private GameEntity CreateCreature(uint networkId, byte teamId)
        {
            GameEntity creature = _contexts.game.CreateEntity();
            creature.AddNetworkId(networkId);
            creature.AddTeamId(teamId);
            creature.AddCombatStatuses(default(CombatStatusBuffer));

            return creature;
        }

        private void Emit(CombatEffectData effect, uint targetNetworkId)
        {
            CombatEffectContext context = new CombatEffectContext(
                CASTER,
                CombatSourceKind.Ability,
                1,
                1u,
                (uint)TICK,
                1f,
                float3.zero,
                new float3(0f, 0f, 1f)
            );
            _combatEffectEmitter.Emit(_contexts.game, _definitions, new List<CombatEffectData> { effect }, context, targetNetworkId);
        }
    }
}
