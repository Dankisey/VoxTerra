using _Project.Code.Client.Presentation;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.Mob;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class MobStatusPresentationTests
    {
        private const ushort STATUS_ID = 501;
        private const ushort SPECIES_ID = 8;
        private const uint START_TICK = 100u;
        private const int DURATION_TICKS = 450;
        private const float BODY_HEIGHT = 2f;
        private const float BODY_RADIUS = 0.4f;
        private const float DELTA_SECONDS = 0.1f;
        private const float FLASH = 0.7f;

        private Contexts _contexts;
        private MobVisualCatalog _catalog;
        private MobSpeciesDefinition _species;
        private StatusDefinition _status;
        private MobStatusLook _look;
        private Material _material;
        private GameObject _body;
        private MeshRenderer _renderer;
        private MobStatusPresentation _presentation;
        private GameEntity _mob;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly StatusDefinition.StatusDefinitionCreator _statusDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobStatusPresentationTests()
        {
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
            _statusDefinitionCreator = _testComposition.Get<StatusDefinition.StatusDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _mob = _contexts.game.CreateEntity();
            _mob.AddNetworkId(1u);
            _status = _statusDefinitionCreator.Create(STATUS_ID, DURATION_TICKS, 1);
            _catalog = ScriptableObject.CreateInstance<MobVisualCatalog>();
            _species = _mobSpeciesDefinitionCreator.Create(SPECIES_ID, null);
            _catalog.ApplyVisualForAuthoring(_species, null).ApplyPhaseLookForAuthoring(new MobPhaseLook());
            _look = new MobStatusLook();
            _catalog.ApplyStatusForAuthoring(_status, _look);
            _body = new GameObject("Status test body");
            _renderer = _body.AddComponent<MeshRenderer>();
            _material = new Material(Shader.Find(ShaderNames.CHARACTER_VERTEX_COLOR));
            _renderer.sharedMaterial = _material;
            _properties.SetColor(ShaderPropertyNames.TINT, Color.green);
            _properties.SetFloat(ShaderPropertyNames.DAMAGE_FLASH, FLASH);
            _properties.SetFloat(ShaderPropertyNames.GHOST, FLASH);
            _renderer.SetPropertyBlock(_properties);
            _presentation = new MobStatusPresentation(new[] { _renderer }, _catalog, SPECIES_ID, seededFractionDependency: _testComposition.Get<SeededFraction>());
        }

        [TearDown]
        public void TearDown()
        {
            _presentation?.Destroy();
            Object.DestroyImmediate(_body);
            Object.DestroyImmediate(_material);
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_status);
            _contexts.game.DestroyAllEntities();
        }

        [Test]
        public void Status_RecolorsTheBodyAndShowsSparks_OnlyWithinItsReplicatedLifetime()
        {
            ApplyStatus();
            Update(START_TICK - 1u);
            AssertBlend(0f);
            AssertSparks(false);

            Update(START_TICK);
            AssertBlend(_look.BodyBlend);
            AssertSparks(true);

            Update(START_TICK + DURATION_TICKS - 1u);
            AssertSparks(true);

            Update(START_TICK + DURATION_TICKS);
            AssertBlend(0f);
            AssertSparks(false);
        }

        [Test]
        public void Death_ClearsColourAndSparks_EvenBeforeTheStatusBufferArrives()
        {
            ApplyStatus();
            Update(START_TICK);
            _mob.isDead = true;

            Update(START_TICK + 1u);

            AssertBlend(0f);
            AssertSparks(false);
        }

        [Test]
        public void PhaseColoursTheBodyWithoutSparks_AndResetRestoresTheOriginalBodyProperties()
        {
            _mob.AddMobCombatPhase(1);
            Update(START_TICK);
            AssertBlend(new MobPhaseLook().BodyBlend);
            AssertSparks(false);

            _mob.ReplaceMobCombatPhase(0);
            Update(START_TICK + 1u);

            AssertBlend(0f);
            Assert.That(_properties.GetColor(ShaderPropertyNames.TINT), Is.EqualTo(Color.green));
            Assert.That(_properties.GetFloat(ShaderPropertyNames.DAMAGE_FLASH), Is.EqualTo(FLASH));
            Assert.That(_properties.GetFloat(ShaderPropertyNames.GHOST), Is.EqualTo(FLASH));
        }

        [Test]
        public void RepeatedFramesReuseSparks_AndDestroyRemovesTheirObjects()
        {
            ApplyStatus();
            Update(START_TICK);
            GameObject root = GameObject.Find(RisingStatusSparks.ROOT_NAME);
            Assert.That(root, Is.Not.Null);
            Update(START_TICK + 1u);
            Assert.That(GameObject.Find(RisingStatusSparks.ROOT_NAME), Is.SameAs(root));
            Assert.That(root.transform.childCount, Is.EqualTo(_look.SparkCount));

            _presentation.Destroy();

            Assert.That(root == null, Is.True);
        }

        private void ApplyStatus()
        {
            CombatStatusBuffer buffer = default;
            buffer.Apply(_status, 2u, 1f, START_TICK);
            _mob.AddCombatStatuses(buffer);
        }

        private void Update(uint tick)
        {
            _presentation.Update(_mob, tick, DELTA_SECONDS, Vector3.zero, BODY_HEIGHT, BODY_RADIUS);
        }

        private void AssertBlend(float expected)
        {
            _renderer.GetPropertyBlock(_properties);
            Assert.That(_properties.GetFloat(ShaderPropertyNames.STATUS_BLEND), Is.EqualTo(expected));
        }

        private void AssertSparks(bool active)
        {
            GameObject root = GameObject.Find(RisingStatusSparks.ROOT_NAME);
            Assert.That(root != null, Is.EqualTo(active));
        }
    }
}
