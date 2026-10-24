using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using NUnit.Framework;
using UnityEditor;
using Unity.Mathematics;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class GoblinFactionContentTests
    {
        private const string SETTINGS_PATH = "Assets/_Project/Settings/Mobs/MobSettings.asset";
        private const string SPECIES_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private readonly MobAttackStarter _mobAttackStarter;
        private readonly MobFactionRules _mobFactionRules;
        private readonly TeamRelation _teamRelation;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public GoblinFactionContentTests()
        {
            _mobAttackStarter = _testComposition.Get<MobAttackStarter>();
            _mobFactionRules = _testComposition.Get<MobFactionRules>();
            _teamRelation = _testComposition.Get<TeamRelation>();
        }

        [Test]
        public void ShippedGoblin_CanStartItsBowShotWhileSwimming()
        {
            MobSettings settings = AssetDatabase.LoadAssetAtPath<MobSettings>(SETTINGS_PATH);
            MobSpeciesDefinition species = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPECIES_PATH);
            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            Contexts contexts = new Contexts();
            MobEntityFactory factory = new MobEntityFactory(contexts, new NetworkIdAllocator(contexts), catalog, settings);
            GameEntity mob = factory.Create(species, new MobSpawn(float3.zero, 0f));
            mob.isSwimming = true;
            new ResolveCharacterCapabilitiesSystem(contexts, catalog,
                characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                windupTrackingDependency: _testComposition.Get<WindupTracking>()
            ).Execute();

            bool started = _mobAttackStarter.TryStart(mob, species.Attacks[0].Action, 100u, 0f);

            Assert.That(started, Is.True, "The supplied goblin action is allowed in water");
            Assert.That(mob.combatActionState.Value.DefinitionId, Is.EqualTo(species.Attacks[0].Action.Id));
        }

        [Test]
        public void ShippedGoblin_SpawnsAsAnEnemyOfPlayers()
        {
            MobSettings settings = AssetDatabase.LoadAssetAtPath<MobSettings>(SETTINGS_PATH);
            MobSpeciesDefinition species = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPECIES_PATH);
            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            Assert.That(settings, Is.Not.Null);
            Assert.That(species, Is.Not.Null);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(settings.SpeciesById(species.Id), Is.SameAs(species));
            Contexts contexts = new();
            MobEntityFactory factory = new(contexts, new NetworkIdAllocator(contexts), catalog, settings);
            GameEntity mob = factory.Create(species, new MobSpawn(float3.zero, 0f));
            GameEntity player = contexts.game.CreateEntity();
            player.isPlayer = true;
            ulong playersBit = _mobFactionRules.BitOf(MobFaction.Players);

            Assert.That(mob.mobFaction.Value, Is.EqualTo(species.Faction));
            Assert.That(
                mob.mobFaction.HostileFactions & playersBit,
                Is.EqualTo(playersBit),
                "The shipped goblin faction needs an explicit Hostile relation to Players."
            );
            Assert.That(_teamRelation.AreEnemies(mob, player), Is.True);
        }
    }
}
