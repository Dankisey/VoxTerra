using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatantShapeLinesTests
    {
        private const float RADIUS = 0.4f;
        private const float HEIGHT = 1.9375f;
        private const float TOLERANCE = 0.0001f;
        private static readonly float3 _feet = new float3(10f, 20f, 30f);

        [Test]
        public void Collision_StaysAtSimulationFeet_WhenHitboxesFollowTheModel()
        {
            GameEntity body = CreateBody();
            CombatantShapeLines lines = new CombatantShapeLines();
            Vector3 displayedFeet = (Vector3)_feet + Vector3.right * 5f;
            lines.AddVoxelCollision(body);
            Bounds collision = BoundsOf(lines);
            lines.Clear();
            lines.AddHitboxes(body, displayedFeet);
            Bounds hitboxes = BoundsOf(lines);

            Assert.That(collision.center.x, Is.EqualTo(_feet.x).Within(TOLERANCE));
            Assert.That(collision.min.y, Is.EqualTo(_feet.y).Within(TOLERANCE));
            Vector3 expectedSize = new Vector3(RADIUS * 2f, HEIGHT, RADIUS * 2f);
            Assert.That(Vector3.Distance(collision.size, expectedSize), Is.LessThan(TOLERANCE));
            Assert.That(hitboxes.center.x, Is.EqualTo(displayedFeet.x).Within(TOLERANCE));
        }

        [Test]
        public void Separation_HasFlatEndsAtTheFeetAndFullHeight()
        {
            GameEntity body = CreateBody();
            CombatantShapeLines lines = new CombatantShapeLines();
            lines.AddSeparation(body);

            foreach (CombatantShapeLines.Line line in lines.Lines)
            {
                AssertOnEnd(line.Start.y);
                AssertOnEnd(line.End.y);
            }

            Bounds bounds = BoundsOf(lines);
            Assert.That(bounds.min.y, Is.EqualTo(_feet.y).Within(TOLERANCE));
            Assert.That(bounds.max.y, Is.EqualTo(_feet.y + HEIGHT).Within(TOLERANCE));
        }

        [Test]
        public void Collision_IsWorldAligned_WhileHitboxesTurnWithEcsYaw()
        {
            GameEntity body = CreateBody();
            body.ReplaceRotation(quaternion.RotateY(math.PI * 0.5f));
            body.ReplaceBodyHitbox(new BodyHitbox(new BodyBox(new float3(0f, 1f, 2f), new float3(1f, 1f, 3f)), default));
            CombatantShapeLines lines = new CombatantShapeLines();
            lines.AddVoxelCollision(body);
            Bounds collision = BoundsOf(lines);
            lines.Clear();
            lines.AddHitboxes(body, _feet);
            Bounds hitboxes = BoundsOf(lines);

            Assert.That(collision.center.x, Is.EqualTo(_feet.x).Within(TOLERANCE));
            Assert.That(collision.size.x, Is.EqualTo(RADIUS * 2f).Within(TOLERANCE));
            Assert.That(hitboxes.center.x, Is.EqualTo(_feet.x + 2f).Within(TOLERANCE));
            Assert.That(hitboxes.size.x, Is.EqualTo(3f).Within(TOLERANCE));
            Assert.That(hitboxes.size.z, Is.EqualTo(1f).Within(TOLERANCE));
        }

        private GameEntity CreateBody()
        {
            GameContext game = new GameContext();
            GameEntity body = game.CreateEntity();
            body.AddPosition(_feet);
            body.AddRotation(quaternion.identity);
            body.AddCapsuleShape(RADIUS, HEIGHT);
            body.AddBodyHitbox(BodyHitbox.Standing(RADIUS, HEIGHT));

            return body;
        }

        private Bounds BoundsOf(CombatantShapeLines lines)
        {
            Assert.That(lines.Lines.Count, Is.GreaterThan(0));
            Bounds bounds = new Bounds(lines.Lines[0].Start, Vector3.zero);

            foreach (CombatantShapeLines.Line line in lines.Lines)
            {
                bounds.Encapsulate(line.Start);
                bounds.Encapsulate(line.End);
            }

            return bounds;
        }

        private void AssertOnEnd(float height)
        {
            bool isBottom = Mathf.Abs(height - _feet.y) <= TOLERANCE;
            bool isTop = Mathf.Abs(height - (_feet.y + HEIGHT)) <= TOLERANCE;
            Assert.That(isBottom || isTop, Is.True, "цилиндр не должен иметь округлых крышек");
        }
    }
}
