using _Project.Code.Shared.Gameplay.Features.Spawn;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.AI
{
    /// <summary>Изменённая опора не меняет область лагеря, пока сохранился хотя бы один исходный участник.</summary>
    [TestFixture]
    public sealed class MobSpawnBoundsConsistencyTests
    {
        private const int CAMP_MOBS = 2;
        private const int SUPPORT_TOP = 16;
        private const float HOVER_HEIGHT = 16f;
        private const float FAR_PLAYER_HEIGHT = 128f;
        private const ushort FIRST_SLOT = 0;
        private const ushort SECOND_SLOT = 1;
        private const uint SPAWN_TICK = 10u;
        private const uint DEATH_TICK = 11u;
        private const uint EXPIRY_TICK = 13u;

        [Test]
        public void LoweredSupportOutsideOriginalChunks_DefersPartialCamp()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                GameEntity player = CreateRaisedCamp(scene);
                GameEntity survivor = scene.Game.GetEntityWithMobSpawnKey(KeyOf(scene, SECOND_SLOT));
                MobSpawnBounds original = survivor.mobSpawnBounds.Value;
                Assert.That(original.MinChunk.y, Is.EqualTo(1));
                Kill(scene, FIRST_SLOT);
                scene.Step(DEATH_TICK);
                RemoveSupport(scene, FIRST_SLOT, SUPPORT_TOP);
                player.ReplacePosition(new float3(0f, FAR_PLAYER_HEIGHT, 0f));
                scene.Step(EXPIRY_TICK);

                Assert.That(scene.Game.GetEntityWithMobSpawnGroupKey(KeyOf(scene, FIRST_SLOT).ToGroupKey()), Is.Null);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(KeyOf(scene, FIRST_SLOT)), Is.Null,
                    "Новая точка ушла в нижний чанк; частичное восстановление не должно расширять область лагеря.");
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(KeyOf(scene, SECOND_SLOT)), Is.SameAs(survivor));
                AssertBounds(survivor, original);
            }
        }

        [Test]
        public void LoweredSupportInsideOriginalChunks_RestoresWithSameBounds()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                GameEntity player = CreateRaisedCamp(scene);
                GameEntity survivor = scene.Game.GetEntityWithMobSpawnKey(KeyOf(scene, SECOND_SLOT));
                MobSpawnBounds original = survivor.mobSpawnBounds.Value;
                Kill(scene, FIRST_SLOT);
                scene.Step(DEATH_TICK);
                RemoveSupport(scene, FIRST_SLOT, SUPPORT_TOP, SUPPORT_TOP);
                player.ReplacePosition(new float3(0f, FAR_PLAYER_HEIGHT, 0f));
                scene.Step(EXPIRY_TICK);
                GameEntity restored = scene.Game.GetEntityWithMobSpawnKey(KeyOf(scene, FIRST_SLOT));

                Assert.That(restored, Is.Not.Null);
                Assert.That(restored.position.Value.y, Is.EqualTo(32f));
                AssertBounds(restored, original);
                AssertBounds(survivor, original);

                Kill(scene, FIRST_SLOT, EXPIRY_TICK + 1u);
                scene.Step(EXPIRY_TICK + 1u);
                GameEntity memory = scene.Game.GetEntityWithMobSpawnGroupKey(KeyOf(scene, FIRST_SLOT).ToGroupKey());
                Assert.That(memory, Is.Not.Null);
                AssertBounds(memory, original);
            }
        }

        [Test]
        public void FullCampAfterOriginalMembersDisappear_CanReceiveNewBounds()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                GameEntity player = CreateRaisedCamp(scene);

                for (ushort slot = FIRST_SLOT; slot < CAMP_MOBS; slot++)
                {
                    Kill(scene, slot);
                    RemoveSupport(scene, slot, SUPPORT_TOP);
                }

                scene.Step(DEATH_TICK);
                player.ReplacePosition(new float3(0f, FAR_PLAYER_HEIGHT, 0f));
                scene.Step(EXPIRY_TICK);
                GameEntity first = scene.Game.GetEntityWithMobSpawnKey(KeyOf(scene, FIRST_SLOT));
                GameEntity second = scene.Game.GetEntityWithMobSpawnKey(KeyOf(scene, SECOND_SLOT));

                Assert.That(first, Is.Not.Null);
                Assert.That(second, Is.Not.Null);
                Assert.That(first.position.Value.y, Is.EqualTo(MobSpawnTestWorld.FEET + HOVER_HEIGHT));
                Assert.That(first.mobSpawnBounds.Value.MinChunk.y, Is.EqualTo(0));
                Assert.That(first.mobSpawnBounds.Value.MaxChunk.y, Is.EqualTo(0));
                AssertBounds(second, first.mobSpawnBounds.Value);
            }
        }

        /// <remarks>Опора поднимает оба места с 27 м до 33 м: первоначальная полная коробка лежит в верхнем чанке.</remarks>
        private static GameEntity CreateRaisedCamp(MobSpawnTestScene scene)
        {
            scene.Settings.Spawning.WithRespawnTicks(2);
            scene.Species.ApplyFlightForAuthoring(HOVER_HEIGHT, 2f, 4f);

            for (ushort slot = FIRST_SLOT; slot < CAMP_MOBS; slot++)
            {
                SupportRange(scene, slot, out int3 min, out int3 max);
                scene.World.PlaceWall(min, max);
            }

            GameEntity player = scene.AddPlayer(new float3(0f, MobSpawnTestWorld.FEET, 0f));
            scene.Step(SPAWN_TICK);

            for (ushort slot = FIRST_SLOT; slot < CAMP_MOBS; slot++)
            {
                GameEntity mob = scene.Game.GetEntityWithMobSpawnKey(KeyOf(scene, slot));
                Assert.That(mob, Is.Not.Null);
                Assert.That(mob.position.Value.y, Is.EqualTo(SUPPORT_TOP + 1f + HOVER_HEIGHT));
            }

            return player;
        }

        private static void RemoveSupport(MobSpawnTestScene scene, ushort slot, int top, int bottom = (int)MobSpawnTestWorld.FEET)
        {
            SupportRange(scene, slot, out int3 min, out int3 max);

            for (int y = bottom; y <= top; y++)
            {
                for (int z = min.z; z <= max.z; z++)
                {
                    for (int x = min.x; x <= max.x; x++)
                        scene.World.RemoveBlock(new int3(x, y, z));
                }
            }
        }

        private static void SupportRange(MobSpawnTestScene scene, ushort slot, out int3 min, out int3 max)
        {
            float2 point = MobSpawnLayout.ColumnOf(KeyOf(scene, slot), scene.Settings.Spawning);
            float radius = scene.Species.Radius;
            min = new int3((int)math.floor(point.x - radius), (int)MobSpawnTestWorld.FEET, (int)math.floor(point.y - radius));
            max = new int3((int)math.ceil(point.x + radius) - 1, SUPPORT_TOP, (int)math.ceil(point.y + radius) - 1);
        }

        private static MobSpawnKey KeyOf(MobSpawnTestScene scene, ushort slot)
        {
            return new MobSpawnKey(scene.Seed.Value, int2.zero, MobSpawnKind.Camp, slot);
        }

        private static void Kill(MobSpawnTestScene scene, ushort slot, uint tick = DEATH_TICK)
        {
            GameEntity mob = scene.Game.GetEntityWithMobSpawnKey(KeyOf(scene, slot));
            mob.isDead = true;
            mob.ReplaceDeathTick(tick);
        }

        private static void AssertBounds(GameEntity entity, MobSpawnBounds expected)
        {
            Assert.That(entity.mobSpawnBounds.Value.MinChunk, Is.EqualTo(expected.MinChunk));
            Assert.That(entity.mobSpawnBounds.Value.MaxChunk, Is.EqualTo(expected.MaxChunk));
        }
    }
}
