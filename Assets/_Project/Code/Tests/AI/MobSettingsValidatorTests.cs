using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobSettingsValidatorTests
    {
        private const ushort SPECIES_ID = 1;
        private const ushort ATTACK_ID = 301;
        private const string IDLE_STATE = "Idle";
        private const ushort OTHER_SPECIES_ID = 2;
        private const string NOT_LISTED = "is not in the species list";
        private const string TURN_COST = "slot cost";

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

        [Test]
        public void CampOfListedSpecies_Validates()
        {
            MobCampDefinition camp = MobCampDefinition.Create(MobCampGroup.Create(2, 3, MobSpeciesChance.Create(_species))).WithLeader(_species, 1f);
            _settings.Spawning.WithCamps(camp).WithWanderers(MobSpeciesChance.Create(_species));

            Assert.That(Validate(), Is.True, string.Join("\n", _errors));
            Object.DestroyImmediate(camp);
        }

        [Test]
        public void CampMemberOutsideTheSpeciesList_RejectsTheSettings()
        {
            MobSpeciesDefinition stranger = MobSpeciesDefinition.Create(OTHER_SPECIES_ID, _attack);
            MobCampDefinition camp = MobCampDefinition.Create(MobCampGroup.Create(1, 1, MobSpeciesChance.Create(stranger)));
            _settings.Spawning.WithCamps(camp);

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains(NOT_LISTED));
            Object.DestroyImmediate(camp);
            Object.DestroyImmediate(stranger);
        }

        [Test]
        public void LeaderOrWandererOutsideTheSpeciesList_RejectsTheSettings()
        {
            MobSpeciesDefinition stranger = MobSpeciesDefinition.Create(OTHER_SPECIES_ID, _attack);
            MobCampDefinition camp = MobCampDefinition.Create(MobCampGroup.Create(1, 1, MobSpeciesChance.Create(_species))).WithLeader(stranger, 1f);
            _settings.Spawning.WithCamps(camp).WithWanderers(MobSpeciesChance.Create(stranger));

            Assert.That(Validate(), Is.False);
            Assert.That(_errors.FindAll(error => error.Contains(NOT_LISTED)), Has.Count.EqualTo(2));
            Object.DestroyImmediate(camp);
            Object.DestroyImmediate(stranger);
        }

        [Test]
        public void ZeroTurnCost_RejectsTheSpecies()
        {
            _species.WithPackTurnCost(0);

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains(TURN_COST));
        }

        [Test]
        public void PhaseActionUnavailableInTheNewPhase_IsRejectedBeforeTheStartCanBeLost()
        {
            const byte LATER_PHASE = 1;
            _behaviour.ApplyStatesForAuthoring(new List<MobStateData>
            {
                MobStateData.Create(IDLE_STATE, StartCombatPhaseActivityData.Create(_attack, LATER_PHASE))
            });
            _species.WithAttacks(MobAttackOption.Create(_attack, 5f).WithCombatPhases(0, 0).WithOnlyFromBehaviour());

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains("unavailable in the target combat phase"));

            _species.WithAttacks(MobAttackOption.Create(_attack, 5f).WithOnlyFromBehaviour());
            _errors.Clear();

            Assert.That(Validate(), Is.True, string.Join("\n", _errors));
        }

        private bool Validate()
        {
            return MobSettingsValidator.TryValidate(_settings, _definitions, _errors);
        }
    }
}
