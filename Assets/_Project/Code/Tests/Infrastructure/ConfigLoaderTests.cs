using System;
using System.Threading;
using _Project.Code.Shared.Infrastructure;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Infrastructure
{
    [TestFixture]
    public sealed class ConfigLoaderTests
    {
        private const string ADDRESS = "config";

        private AssetsLoaderTestBackend _backend;
        private AssetsLoader _assets;
        private CountingAssetsLoader _requests;
        private ConfigLoader _configs;
        private TestConfig _config;

        [SetUp]
        public void SetUp()
        {
            _backend = new AssetsLoaderTestBackend();
            _assets = new AssetsLoader(_backend);
            _requests = new CountingAssetsLoader(_assets);
            _configs = new ConfigLoader(_requests);
            _config = ScriptableObject.CreateInstance<TestConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            _configs.Dispose();
            _assets.Dispose();
            UnityEngine.Object.DestroyImmediate(_config);
        }

        [Test]
        public void CachedConfig_DoesNotAcquireAnotherAssetReference()
        {
            _backend.CompleteAutomatically(ADDRESS, _config);
            TestConfig first = _configs.LoadAsync<TestConfig>(ADDRESS).GetAwaiter().GetResult();
            TestConfig second = _configs.LoadAsync<TestConfig>(ADDRESS).GetAwaiter().GetResult();

            Assert.That(first, Is.SameAs(_config));
            Assert.That(second, Is.SameAs(first));
            Assert.That(_configs.GetLoaded<TestConfig>(ADDRESS), Is.SameAs(first));
            Assert.That(_requests.LoadCount, Is.EqualTo(1));
            _configs.Dispose();
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void ConcurrentConfigLoads_RetainOnlyOneCacheReference()
        {
            UniTask<TestConfig> first = _configs.LoadAsync<TestConfig>(ADDRESS);
            UniTask<TestConfig> second = _configs.LoadAsync<TestConfig>(ADDRESS);
            _backend.Operations[0].Complete(_config);

            Assert.That(first.GetAwaiter().GetResult(), Is.SameAs(_config));
            Assert.That(second.GetAwaiter().GetResult(), Is.SameAs(_config));
            Assert.That(_backend.Operations.Count, Is.EqualTo(1));
            Assert.That(_backend.Operations[0].ReleaseCount, Is.Zero);
            _configs.Dispose();
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void ReleaseAll_RejectsCachedConfigAccess()
        {
            _backend.CompleteAutomatically(ADDRESS, _config);
            _configs.LoadAsync<TestConfig>(ADDRESS).GetAwaiter().GetResult();
            _assets.ReleaseAll();

            Assert.Throws<ObjectDisposedException>(() => _configs.GetLoaded<TestConfig>(ADDRESS));
            UniTask<TestConfig> rejected = _configs.LoadAsync<TestConfig>(ADDRESS);
            Assert.Throws<ObjectDisposedException>(() => rejected.GetAwaiter().GetResult());
            Assert.That(_requests.LoadCount, Is.EqualTo(1));
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void DisposeDuringConfigLoad_ReleasesReturnedLease()
        {
            UniTask<TestConfig> pending = _configs.LoadAsync<TestConfig>(ADDRESS);
            _configs.Dispose();
            _backend.Operations[0].Complete(_config);

            Assert.Throws<ObjectDisposedException>(() => pending.GetAwaiter().GetResult());
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
        }

        public sealed class TestConfig : ScriptableObject
        {
        }

        private sealed class CountingAssetsLoader : IAssetsLoader
        {
            private readonly IAssetsLoader _assets;

            public CountingAssetsLoader(IAssetsLoader assets)
            {
                _assets = assets;
            }

            public int LoadCount { get; private set; }

            public UniTask<AssetLease<TAsset>> LoadAsync<TAsset>(string address, CancellationToken cancellationToken = default)
                where TAsset : UnityEngine.Object
            {
                LoadCount++;
                return _assets.LoadAsync<TAsset>(address, cancellationToken);
            }

            public UniTask<AssetGroupLease> PreloadLabelAsync(string label, CancellationToken cancellationToken = default)
            {
                return _assets.PreloadLabelAsync(label, cancellationToken);
            }

            public void ReleaseAll()
            {
                _assets.ReleaseAll();
            }

            public void Dispose()
            {
                _assets.Dispose();
            }
        }
    }
}
