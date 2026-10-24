using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobSpawnSystemsTests
    {
        private readonly MobSpawnLayout _mobSpawnLayout;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobSpawnSystemsTests()
        {
            _mobSpawnLayout = _testComposition.Get<MobSpawnLayout>();
        }

        [Test]
        public void RepeatedChecks_AndOverlappingPlayers_DoNotDuplicateSlots()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                scene.AddPlayer(Feet(0f, 0f));
                scene.AddPlayer(Feet(2f, 0f));
                scene.Step(10u);
                List<GameEntity> first = scene.Mobs();
                Assert.That(first.Count, Is.EqualTo(18));
                scene.Step(11u);
                List<GameEntity> second = scene.Mobs();
                Assert.That(second, Is.EqualTo(first));

                foreach (GameEntity mob in second)
                {
                    Assert.That(scene.Game.GetEntityWithMobSpawnKey(mob.mobSpawnKey.Value), Is.SameAs(mob));
                    Assert.That(mob.hasMobHome, Is.True);
                }
            }
        }

        [Test]
        public void SharedCountdown_PausesNearPlayersAndRestartsAfterEachDeath()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                GameEntity player = scene.AddPlayer(Feet(0f, 0f));
                scene.Step(10u);
                MobSpawnKey deadKey = KeyOf(scene, new int2(0, 0), 0);
                MobSpawnKey livingKey = KeyOf(scene, new int2(0, 0), 1);
                Kill(scene, deadKey, 11u);
                scene.Step(11u);
                GameEntity group = scene.Game.GetEntityWithMobSpawnGroupKey(deadKey.ToGroupKey());
                Assert.That(group.mobRespawnCountdown.RemainingTicks, Is.EqualTo(100));
                Assert.That(group.mobRespawnCountdown.IsPaused, Is.True);
                player.ReplacePosition(Feet(-33f, 0f));
                scene.Step(12u);
                Assert.That(group.mobRespawnCountdown.RemainingTicks, Is.EqualTo(99));
                scene.Step(40u);
                Assert.That(group.mobRespawnCountdown.RemainingTicks, Is.EqualTo(71));
                Kill(scene, livingKey, 50u);
                scene.Step(50u);
                Assert.That(group.mobRespawnCountdown.RemainingTicks, Is.EqualTo(100));
                scene.Step(149u);
                Assert.That(group.mobRespawnCountdown.RemainingTicks, Is.EqualTo(1));
                player.ReplacePosition(Feet(0f, 0f));
                scene.Step(150u);
                scene.Step(250u);
                Assert.That(group.mobRespawnCountdown.RemainingTicks, Is.EqualTo(1));
                Assert.That(group.mobRespawnCountdown.IsPaused, Is.True);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(deadKey), Is.Null);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(livingKey), Is.Null);
                player.ReplacePosition(Feet(-33f, 0f));
                scene.Step(251u);
                Assert.That(scene.Game.GetEntityWithMobSpawnGroupKey(deadKey.ToGroupKey()), Is.Null);
                player.ReplacePosition(Feet(0f, 0f));
                scene.Step(252u);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(deadKey), Is.Not.Null);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(livingKey), Is.Not.Null);
                Assert.That(scene.Game.GetEntityWithDefeatedMobSpawnKey(deadKey), Is.Null);
            }
        }

        [Test]
        public void LongLivedCorpse_OccupiesSlotAfterMemoryExpiresWithoutRenewingIt()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                scene.Settings.Spawning.WithRespawnTicks(2);
                scene.Settings.SetCorpseTicksForAuthoring(10);
                GameEntity player = scene.AddPlayer(Feet(0f, 0f));
                scene.Step(10u);
                MobSpawnKey key = KeyOf(scene, new int2(0, 0), 0);
                GameEntity corpse = scene.Game.GetEntityWithMobSpawnKey(key);
                uint corpseId = corpse.networkId.Value;
                GameEntity living = scene.Game.GetEntityWithMobSpawnKey(KeyOf(scene, new int2(0, 0), 1));
                player.ReplacePosition(Feet(-33f, 0f));
                Kill(scene, key, 11u);
                scene.Step(11u);
                scene.Step(13u);
                Assert.That(scene.Game.GetEntityWithDefeatedMobSpawnKey(key), Is.Null);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(key), Is.SameAs(corpse));
                scene.Step(19u);
                Assert.That(scene.Game.GetEntityWithDefeatedMobSpawnKey(key), Is.Null);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(key), Is.SameAs(corpse));
                player.ReplacePosition(Feet(0f, 0f));
                scene.Step(21u);
                GameEntity restored = scene.Game.GetEntityWithMobSpawnKey(key);
                Assert.That(restored, Is.Not.Null);
                Assert.That(restored.networkId.Value, Is.Not.EqualTo(corpseId));
                Assert.That(restored.isDead, Is.False);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(living.mobSpawnKey.Value), Is.SameAs(living));
            }
        }

        [Test]
        public void ExpiredRecords_AreRemovedInDistantInactiveCamp()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                scene.Settings.Spawning.WithEnabled(false);
                MobSpawnKey key = KeyOf(scene, new int2(500, -500), 0);
                GameEntity group = scene.Game.CreateEntity();
                group.AddMobSpawnGroupKey(key.ToGroupKey());
                group.AddMobSpawnBounds(new MobSpawnBounds(new int3(500, 0, -500), new int3(500, 0, -500)));
                group.AddMobRespawnCountdown(1, 99u, false);
                scene.Game.CreateEntity().AddDefeatedMobSpawnKey(key);
                MobSpawnKey second = KeyOf(scene, key.Column, 1);
                scene.Game.CreateEntity().AddDefeatedMobSpawnKey(second);
                scene.Step(99u);
                Assert.That(scene.Game.GetEntityWithDefeatedMobSpawnKey(key), Is.Not.Null);
                scene.Step(100u);
                Assert.That(scene.Game.GetEntityWithDefeatedMobSpawnKey(key), Is.Null);
                Assert.That(scene.Game.GetEntityWithDefeatedMobSpawnKey(second), Is.Null);
                Assert.That(scene.Game.GetEntityWithMobSpawnGroupKey(key), Is.Null);
            }
        }

        [Test]
        public void AnotherNearbyPlayer_KeepsSharedCountdownPaused()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                GameEntity first = scene.AddPlayer(Feet(0f, 0f));
                GameEntity second = scene.AddPlayer(Feet(0f, 0f));
                scene.Step(10u);
                MobSpawnKey key = KeyOf(scene, new int2(0, 0), 0);
                Kill(scene, key, 11u);
                scene.Step(11u);
                first.ReplacePosition(Feet(-33f, 0f));
                scene.Step(1000u);
                GameEntity group = scene.Game.GetEntityWithMobSpawnGroupKey(key.ToGroupKey());
                Assert.That(group.mobRespawnCountdown.RemainingTicks, Is.EqualTo(100));
                second.ReplacePosition(new float3(0f, 64f, 0f));
                scene.Step(1001u);
                Assert.That(group.mobRespawnCountdown.IsPaused, Is.False);
                Assert.That(group.mobRespawnCountdown.RemainingTicks, Is.EqualTo(99));
            }
        }

        [Test]
        public void PartiallyClearedCamp_DoesNotRecreateUnloadedSurvivorsBeforeCountdownExpires()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                GameEntity player = scene.AddPlayer(Feet(0f, 0f));
                scene.Step(10u);
                MobSpawnKey deadKey = KeyOf(scene, new int2(0, 0), 0);
                MobSpawnKey livingKey = KeyOf(scene, new int2(0, 0), 1);
                Kill(scene, deadKey, 11u);
                scene.Step(11u);
                player.ReplacePosition(Feet(1000f, 1000f));
                scene.Step(12u);
                player.ReplacePosition(Feet(0f, 0f));
                scene.Step(13u);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(deadKey), Is.Null);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(livingKey), Is.Null);
                player.ReplacePosition(Feet(1000f, 1000f));
                scene.Step(112u);
                player.ReplacePosition(Feet(0f, 0f));
                scene.Step(113u);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(deadKey), Is.Not.Null);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(livingKey), Is.Not.Null);
            }
        }

        [Test]
        public void WholeCamp_RestoresSixMobsTogetherDespiteBudgetOfTwo()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                scene.UseCampSize(6);
                scene.Settings.Spawning.WithMaxSpawnsPerCheck(2).WithRespawnTicks(3);
                GameEntity player = scene.AddPlayer(Feet(0f, 0f));
                scene.Step(10u);
                List<GameEntity> camp = scene.Mobs();
                Assert.That(camp.Count, Is.EqualTo(6));
                int2 column = camp[0].mobSpawnKey.Value.Column;

                foreach (GameEntity mob in camp)
                    Kill(scene, mob.mobSpawnKey.Value, 11u);

                scene.Step(11u);
                player.ReplacePosition(Feet(1000f, 1000f));
                scene.Step(12u);
                scene.Step(14u);
                player.ReplacePosition(Feet(0f, 0f));
                scene.Step(15u);
                Assert.That(scene.Mobs().Count, Is.EqualTo(6));

                for (ushort slot = 0; slot < 6; slot++)
                    Assert.That(scene.Game.GetEntityWithMobSpawnKey(KeyOf(scene, column, slot)), Is.Not.Null);
            }
        }

        [Test]
        public void OneBlockedSlot_DefersWholeCampUntilAllSlotsAreFree()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                scene.UseCampSize(6);
                scene.AddPlayer(Feet(0f, 0f));
                int2 column = new int2(-1, -1);
                MobSpawnKey key = KeyOf(scene, column, 5);
                float2 point = _mobSpawnLayout.ColumnOf(key, scene.Settings.Spawning);
                int3 block = new int3((int)math.floor(point.x), 12, (int)math.floor(point.y));
                scene.World.PlaceBlocksInBox(block, block);
                scene.Step(10u);

                for (ushort slot = 0; slot < 6; slot++)
                    Assert.That(scene.Game.GetEntityWithMobSpawnKey(KeyOf(scene, column, slot)), Is.Null);

                scene.World.RemoveBlock(block);
                scene.Step(11u);

                for (ushort slot = 0; slot < 6; slot++)
                    Assert.That(scene.Game.GetEntityWithMobSpawnKey(KeyOf(scene, column, slot)), Is.Not.Null);
            }
        }

        [Test]
        public void DensePreparedSlots_DoNotCreateOverlappingMobs()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                scene.Settings.Spawning.WithMobSpacing(0.1f);
                scene.AddPlayer(Feet(0f, 0f));
                scene.Step(10u);
                Assert.That(scene.Mobs(), Is.Empty);
            }
        }

        [Test]
        public void Pursuer_StillOccupiesHomeSlotWhileCurrentChunkIsActive()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                GameEntity player = scene.AddPlayer(Feet(0f, 0f));
                scene.Step(10u);
                MobSpawnKey key = KeyOf(scene, new int2(0, 0), 0);
                GameEntity mob = scene.Game.GetEntityWithMobSpawnKey(key);
                scene.Settings.Spawning.WithEnabled(false);
                mob.ReplacePosition(Feet(160f, 0f));
                player.ReplacePosition(Feet(162f, 0f));
                scene.Step(11u);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(key), Is.SameAs(mob));
                scene.AddPlayer(Feet(0f, 0f));
                scene.Settings.Spawning.WithEnabled(true);
                scene.Step(12u);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(key), Is.SameAs(mob));
            }
        }

        [Test]
        public void Unload_UsesServerRadiusAndHysteresisEvenWhenAllVisualChunksAreResident()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                scene.AddPlayer(Feet(0f, 0f));
                scene.Step(10u);
                MobSpawnKey key = KeyOf(scene, new int2(0, 0), 0);
                GameEntity mob = scene.Game.GetEntityWithMobSpawnKey(key);
                scene.Settings.Spawning.WithEnabled(false);
                mob.ReplacePosition(Feet(95.9f, 0f));
                scene.Step(11u);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(key), Is.SameAs(mob));
                mob.ReplacePosition(Feet(96f, 0f));
                scene.Step(12u);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(key), Is.Null);
                Assert.That(scene.Game.GetEntityWithDefeatedMobSpawnKey(key), Is.Null);
            }
        }

        [Test]
        public void UnknownGround_RetriesAfterChunkBecomesResident()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                scene.AddPlayer(Feet(0f, 0f));
                MobSpawnKey key = KeyOf(scene, new int2(0, 0), 0);
                scene.World.ExcludeChunk(new int3(0, 0, 0));
                scene.Step(10u);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(key), Is.Null);
                scene.World.IncludeChunk(new int3(0, 0, 0));
                scene.Step(11u);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(key), Is.Not.Null);
            }
        }

        [Test]
        public void Budget_LimitsOneCheckAndEventuallyFillsRemainingSlots()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                scene.Settings.Spawning.WithMaxSpawnsPerCheck(2);
                scene.AddPlayer(Feet(0f, 0f));
                scene.Step(10u);
                Assert.That(scene.Mobs().Count, Is.EqualTo(2));

                for (uint tick = 11u; tick <= 18u; tick++)
                    scene.Step(tick);

                Assert.That(scene.Mobs().Count, Is.EqualTo(18));
            }
        }

        [Test]
        public void OppositeArrivalOrder_ProducesSameSeededCompositionAndPoints()
        {
            Dictionary<MobSpawnKey, float3> first;

            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                scene.AddPlayer(Feet(-32f, 0f));
                scene.Step(10u);
                scene.AddPlayer(Feet(32f, 0f));
                scene.Step(11u);
                first = PointsOf(scene);
            }

            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                scene.AddPlayer(Feet(32f, 0f));
                scene.Step(10u);
                scene.AddPlayer(Feet(-32f, 0f));
                scene.Step(11u);
                Dictionary<MobSpawnKey, float3> second = PointsOf(scene);
                Assert.That(second.Count, Is.EqualTo(first.Count));

                foreach (KeyValuePair<MobSpawnKey, float3> point in first)
                    Assert.That(math.all(second[point.Key] == point.Value), Is.True);
            }
        }

        [Test]
        public void Wanderer_IsCreatedWithoutHomeOnlyAfterAllPlayersLookAway()
        {
            using (MobSpawnTestScene scene = new MobSpawnTestScene())
            {
                scene.Settings.Spawning.WithCampChance(0f).WithWandererChance(1f);
                GameEntity player = scene.AddPlayer(Feet(0f, 0f));
                MobSpawnKey key = new MobSpawnKey(scene.Seed.Value, new int2(0, 1), MobSpawnKind.Wanderer, 0);
                float2 column = _mobSpawnLayout.ColumnOf(key, scene.Settings.Spawning);
                player.ReplacePosition(Feet(column.x, column.y - 30f));
                scene.Step(10u);
                Assert.That(scene.Game.GetEntityWithMobSpawnKey(key), Is.Null);
                _Project.Code.Shared.Net.Input.InputCommand command = player.input.Value;
                command.Yaw = math.PI;
                player.ReplaceInput(command);
                scene.Step(11u);
                GameEntity wanderer = scene.Game.GetEntityWithMobSpawnKey(key);
                Assert.That(wanderer, Is.Not.Null);
                Assert.That(wanderer.hasMobHome, Is.False);
            }
        }

        private MobSpawnKey KeyOf(MobSpawnTestScene scene, int2 column, ushort slot)
        {
            return new MobSpawnKey(scene.Seed.Value, column, MobSpawnKind.Camp, slot);
        }

        private void Kill(MobSpawnTestScene scene, MobSpawnKey key, uint tick)
        {
            GameEntity mob = scene.Game.GetEntityWithMobSpawnKey(key);
            Assert.That(mob, Is.Not.Null);
            mob.isDead = true;
            mob.ReplaceDeathTick(tick);
        }

        private float3 Feet(float x, float z)
        {
            return new float3(x, MobSpawnTestWorld.FEET, z);
        }

        private Dictionary<MobSpawnKey, float3> PointsOf(MobSpawnTestScene scene)
        {
            Dictionary<MobSpawnKey, float3> points = new Dictionary<MobSpawnKey, float3>();

            foreach (GameEntity mob in scene.Mobs())
                points.Add(mob.mobSpawnKey.Value, mob.position.Value);

            return points;
        }
    }
}
