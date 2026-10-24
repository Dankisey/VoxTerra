using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net.Messages;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectileBodyStopTests
    {
        private const uint SOURCE_ID = 30u;
        private const uint TARGET_ID = 40u;
        private const uint KEY = 75u;
        private const float SPEED = 30f;
        private const float WAIT_SECONDS = 0.3f;
        private const float BODY_FRONT = 3f;
        private const float TOLERANCE = 0.001f;

        private readonly List<GameObject> _created = new List<GameObject>();
        private Mesh _mesh;

        [SetUp]
        public void SetUp()
        {
            _mesh = new Mesh { vertices = new[] { Vector3.zero, Vector3.up * 0.8f } };
            _mesh.RecalculateBounds();
        }

        [TearDown]
        public void TearDown()
        {
            MeshFilter[] filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (MeshFilter filter in filters)
            {
                if (filter.sharedMesh == _mesh)
                    Object.DestroyImmediate(filter.gameObject);
            }

            Object.DestroyImmediate(_mesh);
        }

        [Test]
        public void PredictedArrow_StopsAtTheFirstBodyContact_InsteadOfFlyingThrough()
        {
            FlyingProjectile flying = CreatePredicted(new BoxBody());

            for (int frame = 0; frame < 8; frame++)
                flying.Advance(SimulationTime.TICK_DELTA, null, 0u);

            float3 position = VisualTransform().position;
            Assert.That(flying.IsWaitingAtBody, Is.True);
            Assert.That(position.z, Is.LessThanOrEqualTo(BODY_FRONT + TOLERANCE), "Arrow passed through the body: " + position);
            Assert.That(position.z, Is.GreaterThan(BODY_FRONT - 0.2f));
        }

        [Test]
        public void PredictedArrow_WithoutAServerAnswer_FliesOnThroughTheBodyAfterTheWait()
        {
            FlyingProjectile flying = CreatePredicted(new BoxBody());

            for (int frame = 0; frame < 45; frame++)
                flying.Advance(SimulationTime.TICK_DELTA, null, 0u);

            Assert.That(flying.IsWaitingAtBody, Is.False);
            Assert.That(VisualTransform().position.z, Is.GreaterThan(BODY_FRONT + 2f));
        }

        [Test]
        public void PredictedArrow_ServerRestWhileWaiting_TakesTheServerPose()
        {
            FlyingProjectile flying = CreatePredicted(new BoxBody());

            for (int frame = 0; frame < 8; frame++)
                flying.Advance(SimulationTime.TICK_DELTA, null, 0u);

            Vector3 contact = new Vector3(0.1f, 1f, BODY_FRONT);
            flying.ApplyRest(new ProjectileRestMessage(SOURCE_ID, KEY, 2, contact, Vector3.forward, 700u, 0u, contact, Vector3.forward), null, null);

            Assert.That(flying.IsResting, Is.True);
            Assert.That(flying.IsWaitingAtBody, Is.False);
        }

        private FlyingProjectile CreatePredicted(IProjectileBodyFinder bodies)
        {
            ProjectileVisualMessage spawn = new ProjectileVisualMessage(SOURCE_ID, KEY, 2, new Vector3(0f, 1f, 0f), Vector3.forward * SPEED, 0f, 3f);

            return new FlyingProjectile(spawn, null, _mesh, null).WithBodyStop(bodies, WAIT_SECONDS);
        }

        private Transform VisualTransform()
        {
            MeshFilter[] filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (MeshFilter filter in filters)
            {
                if (filter.sharedMesh == _mesh)
                    return filter.transform;
            }

            Assert.Fail("Projectile visual was not created.");

            return null;
        }

        private sealed class BoxBody : IProjectileBodyFinder
        {
            private readonly List<CombatHitShape> _zones = new List<CombatHitShape>
            {
                CombatHitShape.YawBox(new float3(0f, 1f, BODY_FRONT + 0.2f), 0f, new float3(0.3f, 0.6f, 0.2f), 0, 1f)
            };

            public bool TryFindContact(
                float3 start,
                float3 end,
                float radius,
                uint sourceNetworkId,
                uint passedNetworkId,
                uint tick,
                out float3 center,
                out uint bodyNetworkId
            )
            {
                center = end;
                bodyNetworkId = 0u;

                if (passedNetworkId == TARGET_ID)
                    return false;

                HitboxPose pose = new HitboxPose(TARGET_ID, _zones);

                if (CombatHitQuery.TrySweepSphere(start, end, radius, pose, out CombatSweepHit hit) == false)
                    return false;

                center = math.lerp(start, end, hit.Fraction);
                bodyNetworkId = TARGET_ID;

                return true;
            }
        }
    }
}
