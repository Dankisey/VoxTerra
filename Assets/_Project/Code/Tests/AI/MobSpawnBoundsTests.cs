using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.AI
{
    /// <summary>Чанковые границы лагеря и защитный пояс действуют по X, Y и Z.</summary>
    [TestFixture]
    public sealed class MobSpawnBoundsTests
    {
        [TestCase(0, -32.001f, false)]
        [TestCase(0, -32f, true)]
        [TestCase(0, 31.999f, true)]
        [TestCase(0, 32f, false)]
        [TestCase(1, -32.001f, false)]
        [TestCase(1, -32f, true)]
        [TestCase(1, 31.999f, true)]
        [TestCase(1, 32f, false)]
        [TestCase(2, -32.001f, false)]
        [TestCase(2, -32f, true)]
        [TestCase(2, 31.999f, true)]
        [TestCase(2, 32f, false)]
        public void SignedChunkBoundaries_UseFloorRatherThanTruncation(int axis, float coordinate, bool isInside)
        {
            MobSpawnBounds bounds = new MobSpawnBounds(new int3(-1), int3.zero);
            float3 feet = float3.zero;
            feet[axis] = coordinate;

            Assert.That(bounds.Contains(feet, 0), Is.EqualTo(isInside));
        }

        [TestCase(0, 0, 0, 0, true)]
        [TestCase(1, 0, 0, 0, false)]
        [TestCase(0, -1, 0, 0, false)]
        [TestCase(0, 0, 1, 0, false)]
        [TestCase(-1, 0, 0, 1, true)]
        [TestCase(1, 0, 0, 1, true)]
        [TestCase(0, -1, 0, 1, true)]
        [TestCase(0, 1, 0, 1, true)]
        [TestCase(0, 0, -1, 1, true)]
        [TestCase(0, 0, 1, 1, true)]
        [TestCase(-1, -1, -1, 1, true)]
        [TestCase(1, 1, 1, 1, true)]
        [TestCase(2, 0, 0, 1, false)]
        [TestCase(0, -2, 0, 1, false)]
        [TestCase(0, 0, 2, 1, false)]
        public void Margin_ExpandsAllFacesAndCornersByWholeChunks(int x, int y, int z, int marginChunks, bool isInside)
        {
            int3 center = new int3(2, 3, -4);
            MobSpawnBounds bounds = new MobSpawnBounds(center, center);
            int3 playerChunk = center + new int3(x, y, z);
            float3 feet = (float3)playerChunk * WorldConstants.CHUNK_SIZE + new float3(WorldConstants.CHUNK_SIZE * 0.5f);

            Assert.That(bounds.Contains(feet, marginChunks), Is.EqualTo(isInside));
        }

        [TestCase(31.999f, false)]
        [TestCase(32f, true)]
        [TestCase(159.999f, true)]
        [TestCase(160f, false)]
        public void PlayerAboveOrBelowCamp_UsesVerticalChunkRange(float height, bool isInside)
        {
            MobSpawnBounds bounds = new MobSpawnBounds(new int3(0, 2, 0), new int3(0, 3, 0));
            float3 feet = new float3(16f, height, 16f);

            Assert.That(bounds.Contains(feet, 1), Is.EqualTo(isInside));
        }

        [Test]
        public void FullBodyCrossingChunkFaces_IncludesEveryTouchedChunkVolume()
        {
            MovementBody body = new MovementBody { Radius = 0.6f, Height = 2f };
            float3 feet = new float3(31.5f, 31f, -31.5f);
            MobSpawnBounds bounds = MobSpawnBounds.OfBody(feet, body);

            Assert.That(bounds.MinChunk, Is.EqualTo(new int3(0, 0, -2)));
            Assert.That(bounds.MaxChunk, Is.EqualTo(new int3(1, 1, -1)));
        }

        [Test]
        public void BodyOnlyTouchingFarChunkFace_DoesNotOccupyTheNextChunk()
        {
            MovementBody body = new MovementBody { Radius = 0.5f, Height = 1f };
            MobSpawnBounds bounds = MobSpawnBounds.OfBody(new float3(31.5f, 31f, 31.5f), body);

            Assert.That(bounds.MinChunk, Is.EqualTo(int3.zero));
            Assert.That(bounds.MaxChunk, Is.EqualTo(int3.zero));
        }

        [Test]
        public void NegativeBodyAtExactChunkFace_KeepsSignedCoordinates()
        {
            MovementBody body = new MovementBody { Radius = 0.5f, Height = 1f };
            MobSpawnBounds bounds = MobSpawnBounds.OfBody(new float3(-31.5f, -32f, -31.5f), body);

            Assert.That(bounds.MinChunk, Is.EqualTo(new int3(-1)));
            Assert.That(bounds.MaxChunk, Is.EqualTo(new int3(-1)));
        }

        [Test]
        public void AuthoredCastleBounds_CoverTheWholeWideAndTallStructure()
        {
            int3 first = new int3(-3, 1, -5);
            int3 last = new int3(7, 4, 9);
            MobSpawnBounds bounds = new MobSpawnBounds(first, last);
            float3 firstCorner = (float3)first * WorldConstants.CHUNK_SIZE;
            float3 lastCorner = (float3)(last + 1) * WorldConstants.CHUNK_SIZE - new float3(0.01f);
            float3 marginCorner = (float3)(last + 1) * WorldConstants.CHUNK_SIZE;
            float3 outside = (float3)(last + 2) * WorldConstants.CHUNK_SIZE;

            Assert.That(bounds.Contains(firstCorner, 0), Is.True);
            Assert.That(bounds.Contains(lastCorner, 0), Is.True);
            Assert.That(bounds.Contains(marginCorner, 1), Is.True);
            Assert.That(bounds.Contains(outside, 1), Is.False);
        }

        [Test]
        public void SecondPlayerInsideProtectionBand_PausesRegardlessOfPlayerOrder()
        {
            Contexts contexts = new Contexts();
            GameEntity far = contexts.game.CreateEntity();
            far.AddPosition(new float3(200f));
            GameEntity near = contexts.game.CreateEntity();
            near.AddPosition(new float3(63.999f));
            List<GameEntity> players = new List<GameEntity> { far, near };
            MobSpawnBounds bounds = new MobSpawnBounds(int3.zero, int3.zero);

            Assert.That(bounds.IsNearPlayers(new List<GameEntity>(), 1), Is.False);
            Assert.That(bounds.IsNearPlayers(new List<GameEntity> { far }, 1), Is.False);
            Assert.That(bounds.IsNearPlayers(players, 1), Is.True);
            players.Reverse();
            Assert.That(bounds.IsNearPlayers(players, 1), Is.True);
        }

        [Test]
        public void Encapsulate_PreservesBothVolumesAndDoesNotMutateOriginalBounds()
        {
            MobSpawnBounds first = new MobSpawnBounds(int3.zero, int3.zero);
            MobSpawnBounds second = new MobSpawnBounds(new int3(-2, 1, -3), new int3(3, 5, 2));
            MobSpawnBounds combined = first.Encapsulate(second);
            MobSpawnBounds reverse = second.Encapsulate(first);

            Assert.That(combined.MinChunk, Is.EqualTo(new int3(-2, 0, -3)));
            Assert.That(combined.MaxChunk, Is.EqualTo(new int3(3, 5, 2)));
            Assert.That(reverse.MinChunk, Is.EqualTo(combined.MinChunk));
            Assert.That(reverse.MaxChunk, Is.EqualTo(combined.MaxChunk));
            Assert.That(first.MinChunk, Is.EqualTo(int3.zero));
            Assert.That(first.MaxChunk, Is.EqualTo(int3.zero));
        }
    }
}
