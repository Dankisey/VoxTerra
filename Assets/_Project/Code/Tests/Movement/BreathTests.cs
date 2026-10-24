using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Breath.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Breath;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class BreathTests
    {
        private const int POOL_DEPTH_BLOCKS = 4;
        private const int POOL_HALF_WIDTH = 4;
        private const uint NETWORK_ID = 1u;
        private const uint START_TICK = 100u;
        private const int SPENT_TICKS = 10;
        private const float SMALL_MAX_BREATH = 100f;

        private MovementTestWorld _world;
        private SwimSettings _swim;
        private CombatCatalog _catalog;
        private Systems _systems;
        private uint _tick;
        private readonly BreathRules _breathRules;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatCatalogTestFactory _combatCatalogTestFactory;
        private readonly CombatEffectEmitter _combatEffectEmitter;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public BreathTests()
        {
            _breathRules = _testComposition.Get<BreathRules>();
            _combatAimOrigin = _testComposition.Get<CombatAimOrigin>();
            _combatCatalogTestFactory = _testComposition.Get<CombatCatalogTestFactory>();
            _combatEffectEmitter = _testComposition.Get<CombatEffectEmitter>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _swim = ScriptableObject.CreateInstance<SwimSettings>();
            _world.MovementSettings.ApplySwimForAuthoring(_swim);
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _combatCatalogTestFactory.ApplyBaseline(_catalog);

            _systems = new Systems();
            _systems.Add(new UpdateBreathSystem(_world.Contexts, _world, _world.MovementSettings, _catalog,
                    breathRulesDependency: _breathRules,
                    combatAimOriginDependency: _combatAimOrigin,
                    combatEffectEmitterDependency: _combatEffectEmitter
                ));
            _systems.Initialize();
            _tick = START_TICK;
            DigPool();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _world.Dispose();
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_swim);
        }

        [Test]
        public void UnderWater_SpendsOneTickOfBreathPerTick()
        {
            GameEntity diver = CreateBreather(AtPoolBottom());
            int fullBreath = diver.breath.TicksLeft;

            RunTicks(SPENT_TICKS);

            Assert.That(fullBreath, Is.EqualTo(600), "Breath is a catalog stat, 20 s");
            Assert.That(diver.breath.TicksLeft, Is.EqualTo(fullBreath - SPENT_TICKS));
            Assert.That(DrowningRequests(), Is.EqualTo(0));
        }

        [Test]
        public void OutOfBreath_DrownsInPortionsOncePerPeriod()
        {
            GameEntity diver = CreateBreather(AtPoolBottom());
            diver.ReplaceBreath(1, 0u);
            int period = _swim.DrowningPeriodTicks;

            RunTicks(1);
            RunTicks(period - 1);
            int beforeFirstPortion = DrowningRequests();
            RunTicks(1);
            int afterFirstPortion = DrowningRequests();
            RunTicks(period);

            Assert.That(beforeFirstPortion, Is.EqualTo(0), "First damage comes one period after breath runs out");
            Assert.That(afterFirstPortion, Is.EqualTo(1));
            Assert.That(DrowningRequests(), Is.EqualTo(2));

            foreach (GameEntity request in _world.Game.GetGroup(GameMatcher.DamageRequest).GetEntities())
            {
                Assert.That(request.damageRequest.TargetNetworkId, Is.EqualTo(NETWORK_ID));
                Assert.That(request.damageRequest.Amount, Is.EqualTo(_swim.DrowningDamage));
                Assert.That(request.damageRequest.IsIndirect, Is.True, "Drowning keeps invisibility and protection");
                Assert.That(request.damageRequest.SourceKind, Is.EqualTo(CombatSourceKind.Environment));
            }
        }

        [Test]
        public void AboveWater_RecoversUpToTheStat()
        {
            GameEntity breather = CreateBreather(new GroundPositionFinder().At(0.5f, POOL_HALF_WIDTH + 3.5f));
            CombatStatBuffer stats = breather.combatStats.Value;
            stats.SetBaseIfPresent(CombatStatKind.MaxBreath, SMALL_MAX_BREATH);
            stats.Resolve(default(CombatStatModifierBuffer));
            breather.ReplaceCombatStats(stats);
            breather.ReplaceBreath(0, 0u);

            RunTicks(1);
            int afterOneTick = breather.breath.TicksLeft;
            RunTicks((int)SMALL_MAX_BREATH);

            Assert.That(afterOneTick, Is.EqualTo(_swim.BreathRecoveryPerTick));
            Assert.That(breather.breath.TicksLeft, Is.EqualTo((int)SMALL_MAX_BREATH));
        }

        [Test]
        public void SwimmerWithTheEyesAboveWater_KeepsBreathing()
        {
            float restingFeet = MovementTestWorld.GROUND_HEIGHT - MovementTestWorld.CHARACTER_HEIGHT * _swim.FloatDepthShare;
            GameEntity swimmer = CreateBreather(new float3(0.5f, restingFeet, 0.5f));
            int fullBreath = swimmer.breath.TicksLeft;

            RunTicks(SPENT_TICKS);

            Assert.That(swimmer.breath.TicksLeft, Is.EqualTo(fullBreath));
        }

        private GameEntity CreateBreather(float3 feet)
        {
            CombatStatBuffer stats = new CombatStatBuffer(_catalog.Definitions.Stats);
            stats.Resolve(default(CombatStatModifierBuffer));
            GameEntity entity = _world.Game.CreateEntity();

            entity.AddNetworkId(NETWORK_ID);
            entity.AddPosition(feet);
            entity.AddBodyYaw(0f);
            entity.AddCombatStats(stats);
            entity.AddBreath((int)math.round(stats.ValueOf(CombatStatKind.MaxBreath)), 0u);
            entity.isAlive = true;

            return entity;
        }

        private int DrowningRequests()
        {
            return _world.Game.GetGroup(GameMatcher.DamageRequest).count;
        }

        private float3 AtPoolBottom()
        {
            return new float3(0.5f, MovementTestWorld.FLAT_SURFACE_HEIGHT - POOL_DEPTH_BLOCKS + 1, 0.5f);
        }

        private void DigPool()
        {
            int top = MovementTestWorld.FLAT_SURFACE_HEIGHT;
            int bottom = top - POOL_DEPTH_BLOCKS + 1;
            _world.PlaceBlocksInBox(new int3(-POOL_HALF_WIDTH, bottom, -POOL_HALF_WIDTH), new int3(POOL_HALF_WIDTH, top, POOL_HALF_WIDTH), BlockType.Water);
        }

        private void RunTicks(int count)
        {
            for (int index = 0; index < count; index++)
            {
                _tick++;
                _world.Game.ReplaceSimulationTick((int)_tick);
                _systems.Execute();
            }
        }
    }
}
