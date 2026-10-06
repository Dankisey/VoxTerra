using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Mob;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.AI
{
    /// <summary>Типовая коробка задаётся автором в целых блоках и вмещает реальную форму, сохраняя её размеры.</summary>
    [TestFixture]
    public sealed class MobSettingsValidatorTests
    {
        private const ushort SPECIES_ID = 1;
        private const ushort ATTACK_ID = 301;
        private const string IDLE_STATE = "Idle";
        private const string INVALID_TEMPLATE = "типовая коробка";
        private const string BODY_OUTSIDE_TEMPLATE = "не помещается в типовую коробку";

        private CombatActionDefinition _attack;
        private CombatCatalogData _definitions;
        private MobBehaviourDefinition _behaviour;
        private MobPathSettings _paths;
        private MobSpeciesDefinition _species;
        private MobSettings _settings;
        private List<string> _errors;

        [SetUp]
        public void SetUp()
        {
            _attack = CombatActionDefinition.Create(ATTACK_ID);
            _definitions = new CombatCatalogData().WithActions(_attack);
            _behaviour = MobBehaviourDefinition.Create(MobStateData.Create(IDLE_STATE, new IdleActivityData()));
            _paths = ScriptableObject.CreateInstance<MobPathSettings>();
            _species = MobSpeciesDefinition.Create(SPECIES_ID, _attack);
            _species.ApplyBehaviourForAuthoring(_behaviour);
            _species.ApplyPathSettingsForAuthoring(_paths);
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_species);
            _errors = new List<string>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_paths);
            Object.DestroyImmediate(_behaviour);
            Object.DestroyImmediate(_attack);
        }

        [TestCase(0.45f, 1.25f, 1, 2)]
        [TestCase(0.35f, 0.75f, 1, 1)]
        [TestCase(0.5f, 1f, 1, 1)]
        public void BodyInsideTypicalBox_ValidatesWithoutChangingThePhysicalShape(float radius, float height, int widthBlocks, int heightBlocks)
        {
            _species.ApplyBodyForAuthoring(radius, height);
            _species.WithTypicalBox(widthBlocks, heightBlocks);

            Assert.That(Validate(), Is.True, string.Join("\n", _errors));
            Assert.That(_errors, Is.Empty);
            Assert.That(_species.TypicalBox, Is.EqualTo(new Vector2Int(widthBlocks, heightBlocks)));
            Assert.That(_species.Radius, Is.EqualTo(radius));
            Assert.That(_species.Height, Is.EqualTo(height));
        }

        [TestCase(0.55f, 0.75f)]
        [TestCase(0.35f, 1.01f)]
        public void BodyOutsideTypicalBox_RejectsTheSpecies(float radius, float height)
        {
            _species.ApplyBodyForAuthoring(radius, height);
            _species.WithTypicalBox(1, 1);

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains(BODY_OUTSIDE_TEMPLATE));
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        [TestCase(-1, 2)]
        [TestCase(1, -1)]
        public void NonPositiveTypicalBox_RejectsTheSpecies(int widthBlocks, int heightBlocks)
        {
            _species.WithTypicalBox(widthBlocks, heightBlocks);

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains(INVALID_TEMPLATE));
        }

        private bool Validate()
        {
            return MobSettingsValidator.TryValidate(_settings, _definitions, _errors);
        }
    }
}
