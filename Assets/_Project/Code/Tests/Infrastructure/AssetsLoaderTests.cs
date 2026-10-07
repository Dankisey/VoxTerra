using System;
using System.Collections.Generic;
using System.Threading;
using _Project.Code.Shared.Infrastructure;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Infrastructure
{
    [TestFixture]
    public sealed class AssetsLoaderTests
    {
        private const string FIRST_ADDRESS = "first";
        private const string SECOND_ADDRESS = "second";
        private const string LABEL = "content";

        private readonly List<UnityEngine.Object> _objects = new();
        private AssetsLoaderTestBackend _backend;
        private AssetsLoader _loader;

        [SetUp]
        public void SetUp()
        {
            _backend = new AssetsLoaderTestBackend();
            _loader = new AssetsLoader(_backend);
        }

        [TearDown]
        public void TearDown()
        {
            _loader.Dispose();

            foreach (UnityEngine.Object item in _objects)
            {
                if (item != null)
                    UnityEngine.Object.DestroyImmediate(item);
            }

            _objects.Clear();
        }

        [Test]
        public void ConcurrentLoads_KeepOneOperationUntilLastLeaseIsDisposed()
        {
            GameObject asset = CreateAsset();
            UniTask<AssetLease<GameObject>> firstLoad = _loader.LoadAsync<GameObject>(FIRST_ADDRESS);
            UniTask<AssetLease<GameObject>> secondLoad = _loader.LoadAsync<GameObject>(FIRST_ADDRESS);
            Assert.That(_backend.Operations.Count, Is.EqualTo(1));
            AssetsLoaderTestOperation operation = _backend.Operations[0];
            operation.Complete(asset);
            AssetLease<GameObject> first = firstLoad.GetAwaiter().GetResult();
            AssetLease<GameObject> second = secondLoad.GetAwaiter().GetResult();
            first.Dispose();
            first.Dispose();

            Assert.That(second.Asset, Is.SameAs(asset));
            Assert.That(operation.ReleaseCount, Is.Zero);
            second.Dispose();
            Assert.That(operation.ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void CancelOneWaiter_DoesNotReleaseOtherWaitersOperation()
        {
            using CancellationTokenSource cancellation = new();
            UniTask<AssetLease<GameObject>> cancelledLoad = _loader.LoadAsync<GameObject>(FIRST_ADDRESS, cancellation.Token);
            UniTask<AssetLease<GameObject>> liveLoad = _loader.LoadAsync<GameObject>(FIRST_ADDRESS);
            AssetsLoaderTestOperation operation = _backend.Operations[0];
            cancellation.Cancel();

            Assert.Throws<OperationCanceledException>(() => cancelledLoad.GetAwaiter().GetResult());
            Assert.That(operation.ReleaseCount, Is.Zero);
            operation.Complete(CreateAsset());
            AssetLease<GameObject> live = liveLoad.GetAwaiter().GetResult();
            Assert.That(live.IsValid, Is.True);
            Assert.That(operation.ReleaseCount, Is.Zero);
            live.Dispose();
            Assert.That(operation.ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void CancelLastWaiter_PendingOperationIsSharedWithNewWaiter()
        {
            using CancellationTokenSource cancellation = new();
            UniTask<AssetLease<GameObject>> cancelledLoad = _loader.LoadAsync<GameObject>(FIRST_ADDRESS, cancellation.Token);
            AssetsLoaderTestOperation operation = _backend.Operations[0];
            cancellation.Cancel();
            Assert.Throws<OperationCanceledException>(() => cancelledLoad.GetAwaiter().GetResult());
            Assert.That(operation.ReleaseCount, Is.Zero);

            UniTask<AssetLease<GameObject>> retry = _loader.LoadAsync<GameObject>(FIRST_ADDRESS);
            Assert.That(_backend.Operations.Count, Is.EqualTo(1));
            operation.Complete(CreateAsset());
            AssetLease<GameObject> retryLease = retry.GetAwaiter().GetResult();
            Assert.That(operation.ReleaseCount, Is.Zero);
            retryLease.Dispose();
            Assert.That(operation.ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void CancelLastWaiter_WithoutNewOwnerReleasesAfterCompletion()
        {
            using CancellationTokenSource cancellation = new();
            UniTask<AssetLease<GameObject>> pending = _loader.LoadAsync<GameObject>(FIRST_ADDRESS, cancellation.Token);
            AssetsLoaderTestOperation operation = _backend.Operations[0];
            cancellation.Cancel();
            Assert.Throws<OperationCanceledException>(() => pending.GetAwaiter().GetResult());
            Assert.That(operation.ReleaseCount, Is.Zero);
            operation.Complete(CreateAsset());
            Assert.That(operation.ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void FailedLoad_ReleasesExactlyOnceAndAllowsRetry()
        {
            UniTask<AssetLease<GameObject>> first = _loader.LoadAsync<GameObject>(FIRST_ADDRESS);
            UniTask<AssetLease<GameObject>> second = _loader.LoadAsync<GameObject>(FIRST_ADDRESS);
            AssetsLoaderTestOperation failed = _backend.Operations[0];
            failed.Fail(new InvalidOperationException("Failed."));

            Assert.Throws<InvalidOperationException>(() => first.GetAwaiter().GetResult());
            Assert.Throws<InvalidOperationException>(() => second.GetAwaiter().GetResult());
            Assert.That(failed.ReleaseCount, Is.EqualTo(1));
            UniTask<AssetLease<GameObject>> retry = _loader.LoadAsync<GameObject>(FIRST_ADDRESS);
            Assert.That(_backend.Operations.Count, Is.EqualTo(2));
            _backend.Operations[1].Complete(CreateAsset());
            retry.GetAwaiter().GetResult().Dispose();
        }

        [Test]
        public void WrongType_ReleasesOnlyItsOwnReference()
        {
            UniTask<AssetLease<GameObject>> matching = _loader.LoadAsync<GameObject>(FIRST_ADDRESS);
            UniTask<AssetLease<Material>> wrong = _loader.LoadAsync<Material>(FIRST_ADDRESS);
            AssetsLoaderTestOperation operation = _backend.Operations[0];
            operation.Complete(CreateAsset());

            Assert.Throws<InvalidOperationException>(() => wrong.GetAwaiter().GetResult());
            Assert.That(operation.ReleaseCount, Is.Zero);
            AssetLease<GameObject> lease = matching.GetAwaiter().GetResult();
            Assert.That(lease.IsValid, Is.True);
            lease.Dispose();
            Assert.That(operation.ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void ReleaseAll_InvalidatesLeasesWithoutReleasingNewGeneration()
        {
            _backend.CompleteAutomatically(FIRST_ADDRESS, CreateAsset());
            AssetLease<GameObject> old = _loader.LoadAsync<GameObject>(FIRST_ADDRESS).GetAwaiter().GetResult();
            _loader.ReleaseAll();

            Assert.That(old.IsValid, Is.False);
            Assert.Throws<ObjectDisposedException>(() => _ = old.Asset);
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
            AssetLease<GameObject> current = _loader.LoadAsync<GameObject>(FIRST_ADDRESS).GetAwaiter().GetResult();
            old.Dispose();
            Assert.That(current.IsValid, Is.True);
            Assert.That(_backend.Operations[1].ReleaseCount, Is.Zero);
            current.Dispose();
        }

        [Test]
        public void ReleaseAll_DuringPendingLoadFailsWaitersAndReleasesAfterCompletion()
        {
            UniTask<AssetLease<GameObject>> first = _loader.LoadAsync<GameObject>(FIRST_ADDRESS);
            UniTask<AssetLease<GameObject>> second = _loader.LoadAsync<GameObject>(FIRST_ADDRESS);
            AssetsLoaderTestOperation pending = _backend.Operations[0];
            _loader.ReleaseAll();

            Assert.Throws<ObjectDisposedException>(() => first.GetAwaiter().GetResult());
            Assert.Throws<ObjectDisposedException>(() => second.GetAwaiter().GetResult());
            Assert.That(pending.ReleaseCount, Is.Zero);
            UniTask<AssetLease<GameObject>> retry = _loader.LoadAsync<GameObject>(FIRST_ADDRESS);
            AssetsLoaderTestOperation current = _backend.Operations[1];
            pending.Complete(CreateAsset());
            Assert.That(pending.ReleaseCount, Is.EqualTo(1));
            Assert.That(current.ReleaseCount, Is.Zero);
            current.Complete(CreateAsset());
            retry.GetAwaiter().GetResult().Dispose();
        }

        [Test]
        public void ReleaseAll_DuringInitializationDoesNotStartNativeLoad()
        {
            _backend.DelayInitialization();
            UniTask<AssetLease<GameObject>> pending = _loader.LoadAsync<GameObject>(FIRST_ADDRESS);
            _loader.ReleaseAll();
            Assert.Throws<ObjectDisposedException>(() => pending.GetAwaiter().GetResult());
            _backend.CompleteInitialization();
            Assert.That(_backend.Operations, Is.Empty);
        }

        [Test]
        public void CancelLastWaiter_DuringInitializationDoesNotStartNativeLoad()
        {
            _backend.DelayInitialization();
            using CancellationTokenSource cancellation = new();
            UniTask<AssetLease<GameObject>> pending = _loader.LoadAsync<GameObject>(FIRST_ADDRESS, cancellation.Token);
            cancellation.Cancel();
            Assert.Throws<OperationCanceledException>(() => pending.GetAwaiter().GetResult());
            _backend.CompleteInitialization();
            Assert.That(_backend.Operations, Is.Empty);
        }

        [Test]
        public void LabelPreload_DeduplicatesAndSharesReferencesWithDirectLoad()
        {
            _backend.Addresses = new[] { FIRST_ADDRESS, FIRST_ADDRESS, SECOND_ADDRESS };
            _backend.CompleteAutomatically(FIRST_ADDRESS, CreateAsset());
            _backend.CompleteAutomatically(SECOND_ADDRESS, CreateAsset());
            AssetGroupLease group = _loader.PreloadLabelAsync(LABEL).GetAwaiter().GetResult();
            AssetLease<GameObject> direct = _loader.LoadAsync<GameObject>(FIRST_ADDRESS).GetAwaiter().GetResult();
            Assert.That(group.Assets.Count, Is.EqualTo(2));
            Assert.That(_backend.Operations.Count, Is.EqualTo(2));
            group.Dispose();

            Assert.That(_backend.Operations[0].ReleaseCount, Is.Zero);
            Assert.That(_backend.Operations[1].ReleaseCount, Is.EqualTo(1));
            Assert.That(direct.IsValid, Is.True);
            direct.Dispose();
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void FailedLabelPreload_RollsBackOnlyTheGroupReferences()
        {
            _backend.Addresses = new[] { FIRST_ADDRESS, SECOND_ADDRESS };
            _backend.CompleteAutomatically(FIRST_ADDRESS, CreateAsset());
            _backend.FailAutomatically(SECOND_ADDRESS);
            AssetLease<GameObject> direct = _loader.LoadAsync<GameObject>(FIRST_ADDRESS).GetAwaiter().GetResult();
            UniTask<AssetGroupLease> failed = _loader.PreloadLabelAsync(LABEL);

            Assert.Throws<InvalidOperationException>(() => failed.GetAwaiter().GetResult());
            Assert.That(direct.IsValid, Is.True);
            Assert.That(_backend.Operations[0].ReleaseCount, Is.Zero);
            Assert.That(_backend.Operations[1].ReleaseCount, Is.EqualTo(1));
            direct.Dispose();
            Assert.That(_backend.Operations[0].ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void ReleaseAll_DuringLabelLookupDoesNotLoadOutdatedAddresses()
        {
            _backend.Addresses = new[] { FIRST_ADDRESS };
            _backend.DelayAddresses();
            UniTask<AssetGroupLease> pending = _loader.PreloadLabelAsync(LABEL);
            _loader.ReleaseAll();
            _backend.CompleteAddresses();

            Assert.Throws<ObjectDisposedException>(() => pending.GetAwaiter().GetResult());
            Assert.That(_backend.Operations, Is.Empty);
        }

        [Test]
        public void Dispose_RejectsNewLoadsAndInvalidatesEmptyPreload()
        {
            AssetGroupLease empty = _loader.PreloadLabelAsync(LABEL).GetAwaiter().GetResult();
            Assert.That(empty.IsValid, Is.True);
            _loader.Dispose();
            Assert.That(empty.IsValid, Is.False);
            UniTask<AssetLease<GameObject>> rejected = _loader.LoadAsync<GameObject>(FIRST_ADDRESS);
            Assert.Throws<ObjectDisposedException>(() => rejected.GetAwaiter().GetResult());
            empty.Dispose();
        }

        private GameObject CreateAsset()
        {
            GameObject asset = new("asset");
            _objects.Add(asset);
            return asset;
        }
    }
}
