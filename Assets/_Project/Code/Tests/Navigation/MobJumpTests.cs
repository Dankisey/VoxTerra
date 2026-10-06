using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Navigation
{
    /// <summary>Волколак прыгает, и прыжок, который разрешает ему путь, он действительно перелетает.</summary>
    [TestFixture]
    public sealed class MobJumpTests
    {
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int SURFACE = MovementTestWorld.FLAT_SURFACE_HEIGHT;
        private const int TAKEOFF_X = 2;
        private const int TRENCH_DEPTH = 5;
        private const int FLIGHT_TICKS = 45;
        private const float TOLERANCE = 0.0001f;
        private const uint FIRST_TICK = 100u;

        private static readonly float3 TowardTheGap = new float3(1f, 0f, 0f);

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobSettings _mobSettings;
        private MobEntityFactory _mobs;
        private Systems _systems;
        private uint _tick;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateM5Baseline());
            _mobSettings = ScriptableObject.CreateInstance<MobSettings>();
            _mobs = new MobEntityFactory(_world.Contexts, new NetworkIdAllocator(_world.Contexts), _catalog, _mobSettings);

            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_world.Contexts);
            _systems = new Systems();
            _systems.Add(capabilities);
            _systems.Add(new AdvanceMobActionsSystem(_world.Contexts, _catalog));
            _systems.Add(capabilities);
            _systems.Add(new ApplyMoveDirectionSystem(_world.Contexts));
            _systems.Add(new ApplyJumpSystem(_world.Contexts));
            _systems.Add(new ApplyGravitySystem(_world.Contexts, _world, _world.MovementSettings));
            _systems.Add(new MoveWithVoxelCollisionSystem(_world.Contexts, _world, _world.MovementSettings));
            _systems.Add(new MarkGroundedSystem(_world.Contexts, _world));
            _systems.Initialize();
            _tick = FIRST_TICK;
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _world.Dispose();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void WolfAsset_CanJumpAndItsPathAllowsJumps()
        {
            MobSpeciesDefinition wolf = LoadWolf();

            Assert.That(wolf.CanJump, Is.True);
            Assert.That(wolf.ToPathAgent().CanJump, Is.True, "путь волколака должен знать о прыжке");
        }

        [Test]
        public void WolfAsset_ClearsTheLongestGapItsPathAllows()
        {
            MobSpeciesDefinition wolf = LoadWolf();
            int jumpBlocks = wolf.ToPathAgent().JumpBlocks;
            int landingX = TAKEOFF_X + jumpBlocks;
            _world.PlaceWall(
                new int3(TAKEOFF_X + 1, SURFACE - TRENCH_DEPTH + 1, -8),
                new int3(landingX - 1, SURFACE, 8),
                BlockType.Air
            );

            GameEntity mob = _mobs.Create(wolf, MobSpawn.At(new float3(TAKEOFF_X + 0.5f, GROUND, 0.5f), 0f));
            RunTicks(2);
            Assert.That(mob.isGrounded, Is.True);

            mob.ReplaceDirection(TowardTheGap);
            mob.isJumpSelfRequest = true;
            RunTicks(FLIGHT_TICKS);

            Assert.That(mob.position.Value.y, Is.EqualTo(GROUND).Within(TOLERANCE), "волколак долетел до края, а не упал в ров");
            Assert.That(mob.position.Value.x, Is.GreaterThan(landingX), "приземлился за разрывом");
        }

        private void RunTicks(int ticks)
        {
            for (int index = 0; index < ticks; index++)
            {
                _tick++;
                _world.Game.ReplaceSimulationTick((int)_tick);
                _systems.Execute();
                _systems.Cleanup();
            }
        }

        private static MobSpeciesDefinition LoadWolf()
        {
            MobSpeciesDefinition wolf = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(WOLF_PATH);
            Assert.That(wolf, Is.Not.Null, WOLF_PATH);
            Assert.That(wolf.PathSettings, Is.Not.Null, "у волколака нет настроек пути");

            return wolf;
        }
    }
}
