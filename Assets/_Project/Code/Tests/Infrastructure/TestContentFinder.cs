using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Content;
using _Project.Code.EntryPoint.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Mob;
using NUnit.Framework;
using UnityEditor;

namespace _Project.Code.Tests.Infrastructure
{
    public sealed class TestContentFinder
    {
        private GameplayAssets _gameplayAssets;

        public GameplayAssets LoadGameplayAssets()
        {
            if (_gameplayAssets == null)
                _gameplayAssets = AssetDatabase.LoadAssetAtPath<GameplayAssets>(AddressablesContentMenu.ROOT_PATH);

            Assert.That(_gameplayAssets, Is.Not.Null, AddressablesContentMenu.ROOT_PATH);

            return _gameplayAssets;
        }

        public MobSpeciesDefinition FindSpecies(ushort speciesId)
        {
            MobSpeciesDefinition species = LoadGameplayAssets().MobSettings.SpeciesById(speciesId);
            Assert.That(species, Is.Not.Null, "MobSettings has no species " + speciesId);

            return species;
        }

        public CreatureSpecies FindBody(ushort speciesId)
        {
            bool hasBody = LoadGameplayAssets().MobVisualCatalog.TryGetBody(speciesId, out CreatureSpecies body);
            Assert.That(hasBody, Is.True, "MobVisualCatalog has no body for species " + speciesId);

            return body;
        }

        public MobWeaponVisual FindWeapon(ushort speciesId)
        {
            bool hasWeapon = LoadGameplayAssets().MobVisualCatalog.TryGetWeapon(speciesId, out MobWeaponVisual weapon);
            Assert.That(hasWeapon, Is.True, "MobVisualCatalog has no weapon for species " + speciesId);

            return weapon;
        }

        public CombatActionDefinition FindAction(ushort actionId)
        {
            CombatActionDefinition action = LoadGameplayAssets().CombatCatalog.Definitions.ActionById(actionId);
            Assert.That(action, Is.Not.Null, "CombatCatalog has no action " + actionId);

            return action;
        }
    }
}
