using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobFactionSettingsTests
    {
        private const ushort SPECIES_ID = 1;
        private const ushort ATTACK_ID = 301;
        private MobSettings _settings;
        private MobSpeciesDefinition _species;
        private MobBehaviourDefinition _behaviour;
        private MobPathSettings _paths;
        private CombatActionDefinition _attack;
        private List<string> _errors;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _attack = CombatActionDefinition.Create(ATTACK_ID);
            _behaviour = MobBehaviourDefinition.Create(MobStateData.Create("Idle", new IdleActivityData()));
            _paths = ScriptableObject.CreateInstance<MobPathSettings>();
            _species = MobSpeciesDefinition.Create(SPECIES_ID, _attack);
            _species.ApplyBehaviourForAuthoring(_behaviour);
            _species.ApplyPathSettingsForAuthoring(_paths);
            _settings.AddSpeciesForAuthoring(_species);
            _errors = new List<string>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_behaviour);
            Object.DestroyImmediate(_paths);
            Object.DestroyImmediate(_attack);
        }

        [Test]
        public void Defaults_KeepWithinFactionNeutralAndExistingCreaturesHostileToPlayers()
        {
            foreach (MobFactionSettings faction in _settings.Factions)
                Assert.That(faction.WithinFactionRelation, Is.EqualTo(MobFactionRelation.Neutral));

            Assert.That(_settings.RelationBetween(MobFaction.Creatures, MobFaction.Players), Is.EqualTo(MobFactionRelation.Hostile));
            Assert.That(_settings.RelationBetween(MobFaction.Creatures, MobFaction.Wildlife), Is.EqualTo(MobFactionRelation.Neutral));
            Assert.That(Validate(), Is.True, string.Join("\n", _errors));
        }

        [TestCase(MobFactionRelation.Neutral)]
        [TestCase(MobFactionRelation.Friendly)]
        [TestCase(MobFactionRelation.Hostile)]
        public void WithinFactionRelation_IsExplicitAndIncludedInTheSpawnRow(MobFactionRelation relation)
        {
            _settings.FactionById(MobFaction.Creatures).WithWithinFactionRelation(relation);

            Assert.That(_settings.RelationBetween(MobFaction.Creatures, MobFaction.Creatures), Is.EqualTo(relation));
            Assert.That(MobFactionRules.RelationFromMasks(MobFaction.Creatures,
                _settings.FriendlyMaskOf(MobFaction.Creatures), _settings.HostileMaskOf(MobFaction.Creatures)), Is.EqualTo(relation));
            Assert.That(Validate(), Is.True, string.Join("\n", _errors));
        }

        [TestCase(MobFactionRelation.Neutral)]
        [TestCase(MobFactionRelation.Friendly)]
        [TestCase(MobFactionRelation.Hostile)]
        public void PairRelation_IsMutualAndIndependentFromWithinFaction(MobFactionRelation relation)
        {
            _settings.ApplyFactionsForAuthoring(DefaultFactions(), new List<MobFactionPair>
            {
                MobFactionPair.Create(MobFaction.Creatures, MobFaction.Wildlife).WithRelation(relation)
            });

            Assert.That(_settings.RelationBetween(MobFaction.Creatures, MobFaction.Wildlife), Is.EqualTo(relation));
            Assert.That(_settings.RelationBetween(MobFaction.Wildlife, MobFaction.Creatures), Is.EqualTo(relation));
            Assert.That(_settings.RelationBetween(MobFaction.Creatures, MobFaction.Creatures), Is.EqualTo(MobFactionRelation.Neutral));
            Assert.That(_settings.RelationBetween(MobFaction.Creatures, MobFaction.Players), Is.EqualTo(MobFactionRelation.Neutral));
        }

        [TestCase(MobFaction.None)]
        [TestCase((MobFaction)63)]
        public void UnknownSpeciesFaction_IsRejected(MobFaction faction)
        {
            _species.WithFaction(faction);

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains("mob faction"));
        }

        [Test]
        public void SpeciesFactionMissingFromTheTable_IsRejected()
        {
            _species.WithFaction(MobFaction.Wildlife);
            _settings.ApplyFactionsForAuthoring(new List<MobFactionSettings>
            {
                MobFactionSettings.Create(MobFaction.Players), MobFactionSettings.Create(MobFaction.Creatures)
            }, new List<MobFactionPair>());

            Assert.That(Validate(), Is.False);
        }

        [Test]
        public void MissingPlayersFaction_IsRejected()
        {
            _settings.ApplyFactionsForAuthoring(new List<MobFactionSettings>
            {
                MobFactionSettings.Create(MobFaction.Creatures)
            }, new List<MobFactionPair>());

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains("Players"));
        }

        [Test]
        public void DuplicateFaction_IsRejected()
        {
            List<MobFactionSettings> factions = DefaultFactions();
            factions.Add(MobFactionSettings.Create(MobFaction.Creatures));
            _settings.ApplyFactionsForAuthoring(factions, new List<MobFactionPair>());

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains("duplicate settings entry"));
        }

        [Test]
        public void InvalidWithinFactionRelation_IsRejected()
        {
            _settings.FactionById(MobFaction.Creatures).WithWithinFactionRelation((MobFactionRelation)255);

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains("unknown relation within faction"));
        }

        [Test]
        public void ReverseDuplicatePair_IsRejected()
        {
            _settings.ApplyFactionsForAuthoring(DefaultFactions(), new List<MobFactionPair>
            {
                MobFactionPair.Create(MobFaction.Creatures, MobFaction.Wildlife),
                MobFactionPair.Create(MobFaction.Wildlife, MobFaction.Creatures).WithRelation(MobFactionRelation.Hostile)
            });

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains("Duplicate faction pair"));
        }

        [Test]
        public void SameFactionPair_IsRejectedInFavorOfTheExplicitWithinSetting()
        {
            _settings.ApplyFactionsForAuthoring(DefaultFactions(), new List<MobFactionPair>
            {
                MobFactionPair.Create(MobFaction.Creatures, MobFaction.Creatures)
            });

            Assert.That(Validate(), Is.False);
            Assert.That(_errors, Has.Some.Contains("Set the relation within a faction"));
        }

        [TestCase(MobFaction.None, MobFactionRelation.Neutral)]
        [TestCase(MobFaction.Wildlife, (MobFactionRelation)255)]
        public void InvalidPairFactionOrRelation_IsRejected(MobFaction other, MobFactionRelation relation)
        {
            _settings.ApplyFactionsForAuthoring(DefaultFactions(), new List<MobFactionPair>
            {
                MobFactionPair.Create(MobFaction.Creatures, other).WithRelation(relation)
            });

            Assert.That(Validate(), Is.False);
        }

        [Test]
        public void Factory_SnapshotsFactionRelationsAndReplicatesThemToTheViewer()
        {
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            Contexts contexts = new Contexts();

            try
            {
                catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateBaseline());
                _species.WithFaction(MobFaction.Wildlife);
                _settings.FactionById(MobFaction.Wildlife).WithWithinFactionRelation(MobFactionRelation.Friendly);
                MobEntityFactory factory = new MobEntityFactory(contexts, new NetworkIdAllocator(contexts), catalog, _settings);
                GameEntity mob = factory.Create(_species, MobSpawn.At(float3.zero, 0f));
                _settings.FactionById(MobFaction.Wildlife).WithWithinFactionRelation(MobFactionRelation.Hostile);
                ReplicatedComponentCatalog replicated = ReplicatedComponentCatalog.Game;
                ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(replicated);
                ReplicationWriter packet = new ReplicationWriter();
                GameEntity viewer = new Contexts().game.CreateEntity();
                tracker.Track(mob);
                tracker.WriteEverything(packet);
                tracker.Stop();
                ReplicatedChangeApplier.Apply(packet.WrittenBytes, viewer, replicated, ReplicatedChangeApplier.NothingSkipped);

                Assert.That(viewer.mobFaction.Value, Is.EqualTo(MobFaction.Wildlife));
                Assert.That(viewer.mobFaction.FriendlyFactions, Is.EqualTo(MobFactionRules.BitOf(MobFaction.Wildlife)));
                Assert.That(viewer.mobFaction.HostileFactions, Is.Zero);
                Assert.That(MobFactionRules.GetRelation(mob, viewer), Is.EqualTo(MobFactionRelation.Friendly));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        private bool Validate()
        {
            return MobSettingsValidator.TryValidate(_settings, new CombatCatalogData().WithActions(_attack), _errors);
        }

        private static List<MobFactionSettings> DefaultFactions()
        {
            return new List<MobFactionSettings>
            {
                MobFactionSettings.Create(MobFaction.Players),
                MobFactionSettings.Create(MobFaction.Creatures),
                MobFactionSettings.Create(MobFaction.Wildlife)
            };
        }
    }
}
