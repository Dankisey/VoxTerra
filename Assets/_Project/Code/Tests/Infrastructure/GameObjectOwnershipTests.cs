using System;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.RuntimeSupport;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Infrastructure
{
    [TestFixture]
    public sealed class GameObjectOwnershipTests
    {
        private const string ADDRESS = "prefab";

        private AssetsLoaderTestBackend _backend;
        private AssetsLoader _loader;
        private GameObjectFactory _factory;
        private GameObjectPool _pool;
        private GameObject _prefab;
        private PoolLifecycleCallbacks _callbacks;

        [SetUp]
        public void SetUp()
        {
            _backend = new AssetsLoaderTestBackend();
            _loader = new AssetsLoader(_backend);
            _factory = new GameObjectFactory(_loader);
            _pool = new GameObjectPool(_loader);
            _prefab = new GameObject("prefab");
            _callbacks = ScriptableObject.CreateInstance<PoolLifecycleCallbacks>();
            PoolLifecycleProbe probe = _prefab.AddComponent<PoolLifecycleProbe>();
            Assert.That(probe, Is.Not.Null);
            probe.SetCallbacks(_callbacks);
        }

        [TearDown]
        public void TearDown()
        {
            _callbacks.Enabled = null;
            _callbacks.Disabled = null;
            _pool.Dispose();
            _factory.Dispose();
            _loader.Dispose();
            UnityEngine.Object.DestroyImmediate(_prefab);
            UnityEngine.Object.DestroyImmediate(_callbacks);
        }

        [Test]
        public void Factory_KeepPrefabUntilAllInstancesAreDestroyed()
        {
            _backend.CompleteAutomatically(ADDRESS, _prefab);
            GameObjectLease first = _factory.CreateAsync(ADDRESS).GetAwaiter().GetResult();
            GameObjectLease second = _factory.CreateAsync(ADDRESS).GetAwaiter().GetResult();
            GameObject firstInstance = first.Instance;
            GameObject secondInstance = second.Instance;
            first.Dispose();
            first.Dispose();

            Assert.That(firstInstance == null, Is.True);
            Assert.That(secondInstance != null, Is.True);
            Assert.That(_backend.Operations[0].ReleaseCount, Is.Zero);
            _factory.Dispose();
            Assert.That(secondInstance == null, Is.True);
            Assert.That(second.IsValid, Is.False);
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void FactoryDisposedDuringLoad_ReleasesPrefabWithoutCreatingInstance()
        {
            UniTask<GameObjectLease> pending = _factory.CreateAsync(ADDRESS);
            _factory.Dispose();
            _backend.Operations[0].Complete(_prefab);

            Assert.Throws<ObjectDisposedException>(() => pending.GetAwaiter().GetResult());
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void Pool_DoubleReturnCannotDuplicateOrRevokeNextRental()
        {
            _backend.CompleteAutomatically(ADDRESS, _prefab);
            GameObjectLease first = _pool.RentAsync(ADDRESS).GetAwaiter().GetResult();
            GameObject instance = first.Instance;
            Assert.That(_pool.Return(first), Is.True);
            Assert.That(_pool.Return(first), Is.False);
            GameObjectLease second = _pool.RentAsync(ADDRESS).GetAwaiter().GetResult();
            Assert.That(second.Instance, Is.SameAs(instance));
            first.Dispose();

            Assert.That(second.IsValid, Is.True);
            Assert.That(_pool.Return(first), Is.False);
            GameObjectLease third = _pool.RentAsync(ADDRESS).GetAwaiter().GetResult();
            Assert.That(third.Instance, Is.Not.SameAs(instance));
            Assert.That(_backend.Operations.Count, Is.EqualTo(1));
            Assert.That(_backend.Operations[0].ReleaseCount, Is.Zero);
            second.Dispose();
            third.Dispose();
            _pool.Dispose();
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void PoolDispose_DestroysActiveAndInactiveInstances()
        {
            _backend.CompleteAutomatically(ADDRESS, _prefab);
            GameObjectLease active = _pool.RentAsync(ADDRESS).GetAwaiter().GetResult();
            GameObjectLease inactive = _pool.RentAsync(ADDRESS).GetAwaiter().GetResult();
            GameObject activeInstance = active.Instance;
            GameObject inactiveInstance = inactive.Instance;
            inactive.Dispose();
            Assert.That(inactiveInstance.activeSelf, Is.False);
            _pool.Dispose();

            Assert.That(activeInstance == null, Is.True);
            Assert.That(inactiveInstance == null, Is.True);
            Assert.That(active.IsValid, Is.False);
            Assert.That(_pool.Return(active), Is.False);
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
            active.Dispose();
        }

        [Test]
        public void PoolDisposedDuringLoad_ReleasesPrefabWithoutReturningInstance()
        {
            UniTask<GameObjectLease> pending = _pool.RentAsync(ADDRESS);
            _pool.Dispose();
            _backend.Operations[0].Complete(_prefab);

            Assert.Throws<ObjectDisposedException>(() => pending.GetAwaiter().GetResult());
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void ExternalPrefab_UsesOwnerLifetimeWithoutStartingAssetLoad()
        {
            GameObjectLease created = _factory.Create(_prefab);
            GameObjectLease rented = _pool.Rent(_prefab);
            GameObject instance = rented.Instance;
            rented.Dispose();
            GameObjectLease reused = _pool.Rent(_prefab);

            Assert.That(reused.Instance, Is.SameAs(instance));
            Assert.That(_backend.Operations, Is.Empty);
            created.Dispose();
            reused.Dispose();
        }

        [Test]
        public void PoolDisposedByOnDisable_DestroysReturningInstance()
        {
            GameObjectLease lease = _pool.Rent(_prefab);
            GameObject instance = lease.Instance;
            Assert.That(instance.GetComponent<PoolLifecycleProbe>(), Is.Not.Null);
            _callbacks.Disabled = _ => _pool.Dispose();

            Assert.DoesNotThrow(() => _pool.Return(lease));
            Assert.That(instance == null, Is.True);
            Assert.That(lease.IsValid, Is.False);
            Assert.That(_pool.Return(lease), Is.False);
        }

        [Test]
        public void PoolDisposedByOnEnable_RejectsRentalAndDestroysReusedInstance()
        {
            _backend.CompleteAutomatically(ADDRESS, _prefab);
            GameObjectLease lease = _pool.RentAsync(ADDRESS).GetAwaiter().GetResult();
            GameObject instance = lease.Instance;
            Assert.That(instance.GetComponent<PoolLifecycleProbe>(), Is.Not.Null);
            lease.Dispose();
            _callbacks.Enabled = _ => _pool.Dispose();

            UniTask<GameObjectLease> rejected = _pool.RentAsync(ADDRESS);
            Assert.Throws<ObjectDisposedException>(() => rejected.GetAwaiter().GetResult());
            Assert.That(instance == null, Is.True);
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void FactoryDisposedByOnEnable_DestroysCreatedInstanceAndReleasesPrefab()
        {
            _backend.CompleteAutomatically(ADDRESS, _prefab);
            GameObject createdInstance = null;
            bool hasInvokedCallback = false;
            _callbacks.Enabled = instance =>
            {
                createdInstance = instance;
                hasInvokedCallback = true;
                _factory.Dispose();
            };

            UniTask<GameObjectLease> rejected = _factory.CreateAsync(ADDRESS);
            Assert.Throws<ObjectDisposedException>(() => rejected.GetAwaiter().GetResult());
            Assert.That(hasInvokedCallback, Is.True);
            Assert.That(createdInstance == null, Is.True);
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
        }
    }
}
