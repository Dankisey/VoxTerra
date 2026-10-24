using System.Collections.Generic;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatHitQueryTests
    {
        private readonly CombatHitQuery _combatHitQuery;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatHitQueryTests()
        {
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
        }

        [Test]
        public void TryHit_YawSectorAcceptsFrontAndRejectsSide()
        {
            CombatHitShape attack = new CombatHitShape(
                CombatHitShapeType.YawSector,
                float3.zero,
                0f,
                2f,
                2f,
                math.radians(45f),
                0,
                1f
            );
            HitboxPose front = Pose(7u, new CombatHitShape(new float3(0f, 0f, 1.5f), 0.3f, 1.7f, 0, 1f));
            HitboxPose side = Pose(8u, new CombatHitShape(new float3(1.8f, 0f, 0f), 0.3f, 1.7f, 0, 1f));

            Assert.That(_combatHitQuery.TryHit(attack, front, out CombatHitResult frontHit), Is.True);
            Assert.That(frontHit.TargetNetworkId, Is.EqualTo(7u));
            Assert.That(_combatHitQuery.TryHit(attack, side, out _), Is.False);
        }

        [Test]
        public void TryHit_ChoosesHighestMultiplierThenStableZoneIndex()
        {
            CombatHitShape attack = new CombatHitShape(
                CombatHitShapeType.Sphere,
                float3.zero,
                0f,
                2f,
                0f,
                0f,
                0,
                1f
            );
            HitboxPose pose = new HitboxPose(9u, new List<CombatHitShape>
            {
                new CombatHitShape(CombatHitShapeType.Sphere, new float3(0.5f, 0f, 0f), 0f, 0.2f, 0f, 0f, 3, 1.5f),
                new CombatHitShape(CombatHitShapeType.Sphere, new float3(0.6f, 0f, 0f), 0f, 0.2f, 0f, 0f, 1, 1.5f),
                new CombatHitShape(CombatHitShapeType.Sphere, new float3(0.7f, 0f, 0f), 0f, 0.2f, 0f, 0f, 0, 1f)
            });

            Assert.That(_combatHitQuery.TryHit(attack, pose, out CombatHitResult hit), Is.True);
            Assert.That(hit.ZoneIndex, Is.EqualTo(1));
            Assert.That(hit.DamageMultiplier, Is.EqualTo(1.5f));
        }

        [Test]
        public void TryHit_CapsuleVolumeIntersectsSphereAndCapsuleTargets()
        {
            CombatHitShape attack = new CombatHitShape(float3.zero, 0.4f, 1.5f, 0, 1f);
            HitboxPose sphere = Pose(4u, new CombatHitShape(
                CombatHitShapeType.Sphere,
                new float3(0.6f, 0.75f, 0f),
                0f,
                0.25f,
                0f,
                0f,
                0,
                1f
            ));
            HitboxPose capsule = Pose(5u, new CombatHitShape(new float3(0.65f, 0f, 0f), 0.25f, 1.5f, 0, 1f));

            Assert.That(_combatHitQuery.TryHit(attack, sphere, out _), Is.True);
            Assert.That(_combatHitQuery.TryHit(attack, capsule, out _), Is.True);
        }

        [Test]
        public void HasVoxelVisibility_WallBeforeTargetBlocksButWallBeyondTargetDoesNot()
        {
            CombatHitShape attack = new CombatHitShape(CombatHitShapeType.Sphere, new float3(0.5f, 0.5f, 0.5f), 0f, 1f, 0f, 0f, 0, 1f);
            CombatHitResult hit = new CombatHitResult(4u, 0, 1f, new float3(0.5f, 0.5f, 3.5f));
            TestWorld blocked = new TestWorld(new int3(0, 0, 1));
            TestWorld clear = new TestWorld(new int3(0, 0, 4));

            Assert.That(_combatHitQuery.HasVoxelVisibility(blocked, attack, hit), Is.False);
            Assert.That(_combatHitQuery.HasVoxelVisibility(clear, attack, hit), Is.True);
        }

        private HitboxPose Pose(uint networkId, CombatHitShape shape)
        {
            return new HitboxPose(networkId, new List<CombatHitShape> { shape });
        }

        private sealed class TestWorld : IWorld
        {
            private readonly int3 _solid;

            public TestWorld(int3 solid)
            {
                _solid = solid;
            }

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return math.all(worldPosition == _solid);
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
