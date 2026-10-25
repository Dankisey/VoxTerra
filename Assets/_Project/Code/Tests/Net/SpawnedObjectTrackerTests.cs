using System.Collections.Generic;
using _Project.Code.Client.Net;
using FishNet.Object;
using NUnit.Framework;

namespace _Project.Code.Tests.Net
{
    public sealed class SpawnedObjectTrackerTests
    {
        private const int FIRST_OBJECT_ID = 3;
        private const int SECOND_OBJECT_ID = 7;
        private const int FIRST_ITEM = 30;
        private const int SECOND_ITEM = 70;

        private readonly List<int> _destroyed = new List<int>();

        private SpawnedObjectTracker<int> _tracker;

        [SetUp]
        public void SetUp()
        {
            _destroyed.Clear();
            _tracker = new SpawnedObjectTracker<int>(null, RefuseEveryObject, _destroyed.Add);
            _tracker.AddWithoutNetwork(FIRST_OBJECT_ID, FIRST_ITEM);
            _tracker.AddWithoutNetwork(SECOND_OBJECT_ID, SECOND_ITEM);
        }

        [Test]
        public void Despawn_DestroysOnlyTheItemOfThatObject()
        {
            _tracker.OnSpawnedRemove(FIRST_OBJECT_ID, null);

            Assert.That(_destroyed, Is.EqualTo(new[] { FIRST_ITEM }));
            Assert.That(_tracker.Items, Is.EquivalentTo(new[] { SECOND_ITEM }));
        }

        [Test]
        public void Despawn_OfAnUntrackedObject_DestroysNothing()
        {
            _tracker.OnSpawnedRemove(FIRST_OBJECT_ID + SECOND_OBJECT_ID, null);

            Assert.That(_destroyed, Is.Empty);
        }

        [Test]
        public void Disconnect_DestroysEveryItemBeforeReportingCleared()
        {
            int destroyedWhenCleared = -1;
            _tracker.Cleared += () => destroyedWhenCleared = _destroyed.Count;

            _tracker.OnSpawnedClear();

            Assert.That(_destroyed, Is.EquivalentTo(new[] { FIRST_ITEM, SECOND_ITEM }));
            Assert.That(destroyedWhenCleared, Is.EqualTo(_destroyed.Count));
            Assert.That(_tracker.Items, Is.Empty);
        }

        private bool RefuseEveryObject(NetworkObject networkObject, out int item)
        {
            item = 0;

            return false;
        }
    }
}
