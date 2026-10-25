using _Project.Code.Client.Presentation.WorldDebug;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.World
{
    [TestFixture]
    public sealed class ChunkBoundaryLifetimeTests
    {
        private readonly TestContentFinder _contentFinder = new TestContentFinder();

        [Test]
        public void SceneDestroysViewBeforeService_HideAndRepeatedDisposeRemainSafe()
        {
            GameContext game = new GameContext();
            GameEntity camp = game.CreateEntity();
            camp.AddMobSpawnGroupKey(new MobSpawnKey(12345, int2.zero, MobSpawnKind.Camp, 0));
            camp.AddMobSpawnBounds(new MobSpawnBounds(int3.zero, int3.zero));
            Material material = _contentFinder.LoadGameplayAssets().AreaMaterial;
            MobCampBoundaries boundaries = new MobCampBoundaries(game, material, chunkBoundaryViewFactoryDependency: new ChunkBoundaryViewFactory());

            try
            {
                boundaries.Show();
                ChunkBoundaryView view = Object.FindFirstObjectByType<ChunkBoundaryView>();
                Assert.That(view, Is.Not.Null);
                Object.DestroyImmediate(view.gameObject);
                Assert.DoesNotThrow(boundaries.Hide);
                Assert.DoesNotThrow(boundaries.Dispose);
                Assert.DoesNotThrow(boundaries.Dispose);
            }
            finally
            {
                boundaries.Dispose();
                game.DestroyAllEntities();
            }
        }
    }
}
