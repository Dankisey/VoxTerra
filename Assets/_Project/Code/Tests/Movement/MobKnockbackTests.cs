using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Movement
{
    /// <summary>Толчок сносит существо и на бегу: направление ходьбы его не стирает.</summary>
    /// <remarks>
    /// Регрессия M7: толчок ложился в скорость один раз, а следующий тик ходьба перезаписывала горизонталь —
    /// бегущего волколака пинок не сдвигал вовсе. Теперь, как у игрока, толчок копится в <c>PendingImpulse</c>,
    /// прибавляется поверх ходьбы каждый тик и гаснет на земле.
    /// </remarks>
    [TestFixture]
    public sealed class MobKnockbackTests
    {
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const float KICK_SPEED = 8f;
        private const int TICKS_AFTER_KICK = 15;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobSettings _mobSettings;
        private MobEntityFactory _mobs;
        private Systems _systems;
        private uint _tick = 100u;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateM5Baseline());
            _mobSettings = ScriptableObject.CreateInstance<MobSettings>();
            _mobs = new MobEntityFactory(_world.Contexts, new NetworkIdAllocator(_world.Contexts), _catalog, _mobSettings);

            Contexts contexts = _world.Contexts;
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(contexts));
            _systems.Add(new ApplyMoveDirectionSystem(contexts));
            _systems.Add(new ApplyGravitySystem(contexts, _world, _world.MovementSettings));
            _systems.Add(new MoveWithVoxelCollisionSystem(contexts, _world, _world.MovementSettings));
            _systems.Add(new MarkGroundedSystem(contexts, _world));
            _systems.Add(new DecayPendingImpulsesSystem(contexts, _world.MovementSettings));
            _systems.Add(new ApplyKnockbackRequestsSystem(contexts));
            _systems.Add(new CleanupCombatEffectRequestsSystem(contexts));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _world.Dispose();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void RunningMob_IsPushedSidewaysByAKick()
        {
            GameEntity wolf = CreateRunningWolf();
            float startX = wolf.position.Value.x;

            Kick(wolf, new float3(1f, 0f, 0f));
            RunTicks(TICKS_AFTER_KICK);

            Assert.That(wolf.position.Value.x - startX, Is.GreaterThan(0.5f), "пинок не сдвинул бегущего волколака");
        }

        [Test]
        public void Kick_FadesOnTheGround()
        {
            GameEntity wolf = CreateRunningWolf();

            Kick(wolf, new float3(1f, 0f, 0f));
            RunTicks(TICKS_AFTER_KICK * 4);
            float xBefore = wolf.position.Value.x;
            RunTicks(TICKS_AFTER_KICK);

            Assert.That(wolf.position.Value.x - xBefore, Is.LessThan(0.05f), "толчок не гаснет");
        }

        private GameEntity CreateRunningWolf()
        {
            MobSpeciesDefinition species = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(WOLF_PATH);
            GameEntity wolf = _mobs.Create(species, MobSpawn.At(MovementTestWorld.GroundPosition(0.5f, -20.5f), 0f));
            RunTicks(2);
            wolf.ReplaceDirection(new float3(0f, 0f, 1f));
            RunTicks(2);

            return wolf;
        }

        private void Kick(GameEntity target, float3 direction)
        {
            _world.Game.CreateEntity().AddKnockbackRequest(target.networkId.Value, direction, KICK_SPEED);
        }

        private void RunTicks(int ticks)
        {
            for (int index = 0; index < ticks; index++)
            {
                _tick++;

                if (_world.Game.hasSimulationTick)
                    _world.Game.ReplaceSimulationTick((int)_tick);
                else
                    _world.Game.SetSimulationTick((int)_tick);

                _systems.Execute();
                _systems.Cleanup();
            }
        }
    }
}
