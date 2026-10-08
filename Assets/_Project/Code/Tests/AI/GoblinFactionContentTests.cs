using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using NUnit.Framework;
using UnityEditor;
using Unity.Mathematics;

namespace _Project.Code.Tests.AI
{
    /// <summary>Поставляемый стрелок обязан получить враждебность игрокам из настоящих ассетов при создании.</summary>
    [TestFixture]
    public sealed class GoblinFactionContentTests
    {
        private const string SETTINGS_PATH = "Assets/_Project/Settings/Mobs/MobSettings.asset";
        private const string SPECIES_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";

        [Test]
        public void ShippedGoblin_CanStartItsBowShotWhileSwimming()
        {
            MobSettings settings = AssetDatabase.LoadAssetAtPath<MobSettings>(SETTINGS_PATH);
            MobSpeciesDefinition species = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPECIES_PATH);
            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            Contexts contexts = new Contexts();
            MobEntityFactory factory = new MobEntityFactory(contexts, new NetworkIdAllocator(contexts), catalog, settings);
            GameEntity mob = factory.Create(species, MobSpawn.At(float3.zero, 0f));
            mob.isSwimming = true;
            new ResolveCharacterCapabilitiesSystem(contexts).Execute();

            bool started = MobAttackStarter.TryStart(mob, species.Attack, 100u, 0f);

            Assert.That(started, Is.True, "поставляемое действие гоблина разрешено в воде");
            Assert.That(mob.combatActionState.Value.DefinitionId, Is.EqualTo(species.Attack.Id));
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
            GameEntity mob = factory.Create(species, MobSpawn.At(float3.zero, 0f));
            GameEntity player = contexts.game.CreateEntity();
            player.isPlayer = true;
            ulong playersBit = MobFactionRules.BitOf(MobFaction.Players);

            Assert.That(mob.mobFaction.Value, Is.EqualTo(species.Faction));
            Assert.That(
                mob.mobFaction.HostileFactions & playersBit,
                Is.EqualTo(playersBit),
                "The shipped goblin faction needs an explicit Hostile relation to Players."
            );
            Assert.That(TeamRelation.AreEnemies(mob, player), Is.True);
        }
    }
}
