using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobSpawnPlacementTests
    {
        private MobSpawnTestWorld _world;
        private MobSpeciesDefinition _species;
        private WorldSeed _seed;
        private readonly MobSpawnPlacement _mobSpawnPlacement;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobSpawnPlacementTests()
        {
            _mobSpawnPlacement = _testComposition.Get<MobSpawnPlacement>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MobSpawnTestWorld();
            _seed = _world.CreateSeed(12345);
            _species = _mobSpeciesDefinitionCreator.Create(1, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_species);
        }

        [Test]
        public void Land_AcceptsKnownFreeSupportedBody()
        {
            Assert.That(TryAt(new float2(4.5f, 4.5f), out float3 feet), Is.True);
            Assert.That(feet.y, Is.EqualTo(MobSpawnTestWorld.FEET));
            Assert.That(default(VoxelBox).IsBlocked(_world, feet, _species.Radius, _species.Height, out _, out _), Is.False);
        }

        [Test]
        public void MissingSupport_DoesNotUseUnknownStoneAsGround()
        {
            _world.ExcludeChunk(new int3(0, 0, 0));

            Assert.That(TryAt(new float2(4.5f, 4.5f), out _), Is.False);
        }

        [Test]
        public void BodyCrossingChunkBorder_WaitsForWholeBodyData()
        {
            _world.ExcludeChunk(new int3(1, 0, 0));

            Assert.That(TryAt(new float2(31.8f, 4.5f), out _), Is.False);
            _world.IncludeChunk(new int3(1, 0, 0));
            Assert.That(TryAt(new float2(31.8f, 4.5f), out _), Is.True);
        }

        [Test]
        public void Ocean_DoesNotUsePlayerSeaLevelFallback()
        {
            TerrainParams terrain = _seed.Terrain;
            terrain.SeaLevel = MobSpawnTestWorld.SURFACE;
            _seed = new WorldSeed();
            _seed.Assign(12345, terrain);

            Assert.That(TryAt(new float2(4.5f, 4.5f), out _), Is.False);
        }

        [Test]
        public void MissingGround_DoesNotLeaveCreatureFloating()
        {
            _world.HasGround = false;

            Assert.That(TryAt(new float2(4.5f, 4.5f), out _), Is.False);
        }

        [Test]
        public void SeparateCeiling_DoesNotMoveCreatureThroughRoof()
        {
            _world.PlaceBlocksInBox(new int3(4, 12, 4), new int3(4, 12, 4));

            Assert.That(TryAt(new float2(4.5f, 4.5f), out _), Is.False);
        }

        [Test]
        public void FlyingMob_RequiresClearCorridorToHoverHeight()
        {
            _species.ApplyBodyForAuthoring(0.4f, 0.8f);
            _species.ApplyFlightForAuthoring(3f, 2f, 4f);
            Assert.That(TryAt(new float2(4.5f, 4.5f), out _), Is.True);
            _world.PlaceBlocksInBox(new int3(4, 13, 4), new int3(4, 13, 4));

            Assert.That(TryAt(new float2(4.5f, 4.5f), out _), Is.False);
        }

        [Test]
        public void FlyingMob_WaitsForAirChunkEvenWhenGroundIsReady()
        {
            _world.SurfaceHeight = 30;
            _seed = _world.CreateSeed(12345);
            _species.ApplyBodyForAuthoring(0.4f, 0.8f);
            _species.ApplyFlightForAuthoring(3f, 2f, 4f);
            _world.ExcludeChunk(new int3(0, 1, 0));

            Assert.That(TryAt(new float2(4.5f, 4.5f), out _), Is.False);
        }

        [Test]
        public void InitialCapsule_DoesNotOverlapPlayerOrCorpse()
        {
            GameEntity other = new Contexts().game.CreateEntity();
            other.AddPosition(new float3(4.5f, MobSpawnTestWorld.FEET, 4.5f));
            other.AddCapsuleShape(0.4f, 2f);
            other.isDead = true;
            List<GameEntity> bodies = new List<GameEntity> { other };
            MovementBody body = new MovementBody { Radius = 0.4f, Height = 1f };

            Assert.That(_mobSpawnPlacement.CanFitWithoutOverlap(other.position.Value, body, bodies), Is.False);
            Assert.That(_mobSpawnPlacement.CanFitWithoutOverlap(other.position.Value + new float3(0.8f, 0f, 0f), body, bodies), Is.True);
            Assert.That(_mobSpawnPlacement.CanFitWithoutOverlap(other.position.Value + new float3(0f, 2f, 0f), body, bodies), Is.True);
        }

        private bool TryAt(float2 column, out float3 feet)
        {
            return _mobSpawnPlacement.TryAt(_world, _seed, column, _species, out feet);
        }
    }
}
