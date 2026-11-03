using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatantShapeLinesTests
    {
        private const float RADIUS = 0.4f;
        private const float HEIGHT = CharacterRigConstants.SHAPE_HEIGHT;
        private const float TOLERANCE = 0.0001f;
        private readonly float3 _feet = new float3(10f, 20f, 30f);
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();

        [TestCase(CombatantShapeMode.Hitboxes)]
        [TestCase(CombatantShapeMode.Collision)]
        [TestCase(CombatantShapeMode.All)]
        public void GameShapes_FollowEachDisplayedFrame_WhileEcsStaysAtTheSameTick(CombatantShapeMode mode)
        {
            GameEntity body = CreateBody();
            GameObject model = new GameObject("DisplayedBody") { hideFlags = HideFlags.HideAndDontSave };

            try
            {
                CombatantShapeLines lines = new CombatantShapeLines(bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>());
                model.transform.position = _feet;
                lines.AddBody(body, mode, model.transform);
                Vector3 first = lines.Lines[0].Start;
                Vector3 frameMove = new Vector3(0.075f, -0.05f, 0.1f);
                model.transform.position += frameMove;
                lines.Clear();
                lines.AddBody(body, mode, model.transform);
                Vector3 actualMove = lines.Lines[0].Start - first;

                Assert.That(Vector3.Distance(actualMove, frameMove), Is.LessThan(TOLERANCE), "Movement shapes read tick position instead of the model's current frame");
                Assert.That(body.position.Value, Is.EqualTo(_feet), "Presentation must not change simulation");
            }
            finally
            {
                Object.DestroyImmediate(model);
            }
        }

        [Test]
        public void Collision_StaysAtSimulationFeet_WhenHitboxesFollowTheModel()
        {
            GameEntity body = CreateBody();
            CombatantShapeLines lines = new CombatantShapeLines(bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>());
            Vector3 displayedFeet = (Vector3)_feet + Vector3.right * 5f;
            lines.AddVoxelCollision(body, body.position.Value);
            Bounds collision = BoundsOf(lines);
            lines.Clear();
            lines.AddHitboxes(body, displayedFeet, body.rotation.Value);
            Bounds hitboxes = BoundsOf(lines);

            Assert.That(collision.center.x, Is.EqualTo(_feet.x).Within(TOLERANCE));
            Assert.That(collision.min.y, Is.EqualTo(_feet.y).Within(TOLERANCE));
            Vector3 expectedSize = new Vector3(RADIUS * 2f, HEIGHT, RADIUS * 2f);
            Assert.That(Vector3.Distance(collision.size, expectedSize), Is.LessThan(TOLERANCE));
            Assert.That(hitboxes.center.x, Is.EqualTo(displayedFeet.x).Within(TOLERANCE));
        }

        [Test]
        public void GameHitboxes_UseDisplayedYaw_WhileCollisionKeepsWorldAxes()
        {
            GameEntity body = CreateBody();
            body.ReplaceBodyHitbox(new BodyHitbox(new BodyBox(new float3(0f, 1f, 2f), new float3(1f, 1f, 3f)), default));
            GameObject model = new GameObject("DisplayedBody") { hideFlags = HideFlags.HideAndDontSave };

            try
            {
                model.transform.SetPositionAndRotation(_feet, Quaternion.Euler(0f, 90f, 0f));
                CombatantShapeLines lines = new CombatantShapeLines(bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>());
                lines.AddBody(body, CombatantShapeMode.Hitboxes, model.transform);
                Bounds hitboxes = BoundsOf(lines);
                lines.Clear();
                lines.AddBody(body, CombatantShapeMode.Collision, model.transform);
                Bounds collision = BoundsOf(lines);

                Assert.That(hitboxes.center.x, Is.EqualTo(_feet.x + 2f).Within(TOLERANCE));
                Assert.That(hitboxes.size.x, Is.EqualTo(3f).Within(TOLERANCE));
                Assert.That(hitboxes.size.z, Is.EqualTo(1f).Within(TOLERANCE));
                Assert.That(collision.size.x, Is.EqualTo(RADIUS * 2f).Within(TOLERANCE));
                Assert.That(collision.size.z, Is.EqualTo(RADIUS * 2f).Within(TOLERANCE));
                Assert.That(body.rotation.Value, Is.EqualTo(quaternion.identity));
            }
            finally
            {
                Object.DestroyImmediate(model);
            }
        }

        [Test]
        public void GameShapes_UseEcsPosition_WhileDisplayedBodyIsMissing()
        {
            GameEntity body = CreateBody();
            CombatantShapeLines lines = new CombatantShapeLines(bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>());
            lines.AddBody(body, CombatantShapeMode.All, null);
            Bounds bounds = BoundsOf(lines);

            Assert.That(bounds.center.x, Is.EqualTo(_feet.x).Within(TOLERANCE));
            Assert.That(bounds.center.z, Is.EqualTo(_feet.z).Within(TOLERANCE));
            Assert.That(bounds.min.y, Is.EqualTo(_feet.y).Within(TOLERANCE));
            Assert.That(bounds.max.y, Is.EqualTo(_feet.y + HEIGHT).Within(TOLERANCE));
        }

        [Test]
        public void Separation_HasFlatEndsAtTheFeetAndFullHeight()
        {
            GameEntity body = CreateBody();
            CombatantShapeLines lines = new CombatantShapeLines(bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>());
            lines.AddSeparation(body, body.position.Value);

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
            CombatantShapeLines lines = new CombatantShapeLines(bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>());
            lines.AddVoxelCollision(body, body.position.Value);
            Bounds collision = BoundsOf(lines);
            lines.Clear();
            lines.AddHitboxes(body, _feet, body.rotation.Value);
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
            body.AddBodyHitbox(new BodyHitbox(RADIUS, HEIGHT));

            return body;
        }

        [Test]
        public void StrikeBox_IsDrawnWhereTheServerPlacesIt_TurnedByTheStrikeCourse()
        {
            CombatHitShapeDefinition volume = new CombatHitShapeDefinition(new Vector3(0f, 1.25f, 3f), new Vector3(1.5f, 2.5f, 5f), 1f);
            CombatHitShape shape = volume.ToWorld(_feet, math.PI * 0.5f);
            CombatantShapeLines lines = new CombatantShapeLines(bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>());

            lines.AddStrikeVolume(shape, Color.red);
            Bounds bounds = BoundsOf(lines);

            Assert.That(bounds.center.x, Is.EqualTo(_feet.x + 3f).Within(TOLERANCE));
            Assert.That(bounds.size.x, Is.EqualTo(5f).Within(TOLERANCE));
            Assert.That(bounds.size.z, Is.EqualTo(1.5f).Within(TOLERANCE));
            Assert.That(bounds.min.y, Is.EqualTo(_feet.y).Within(TOLERANCE));
            Assert.That(lines.Lines[0].Color, Is.EqualTo(Color.red));
        }

        [Test]
        public void StrikeSector_SpansItsReachAndHeight()
        {
            const float REACH = 2f;
            const float SECTOR_HEIGHT = 1.5f;
            CombatHitShape sector = new CombatHitShape(CombatHitShapeType.YawSector, _feet, 0f, REACH, SECTOR_HEIGHT, math.radians(60f), 0, 1f);
            CombatantShapeLines lines = new CombatantShapeLines(bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>());

            lines.AddStrikeVolume(sector, Color.white);
            Bounds bounds = BoundsOf(lines);

            Assert.That(bounds.max.z, Is.EqualTo(_feet.z + REACH).Within(TOLERANCE), "Arc extends forward to full reach");
            Assert.That(bounds.min.z, Is.EqualTo(_feet.z).Within(TOLERANCE), "Sector starts at the combatant");
            Assert.That(bounds.size.y, Is.EqualTo(SECTOR_HEIGHT).Within(TOLERANCE));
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
            Assert.That(isBottom || isTop, Is.True, "Cylinder must not have rounded caps");
        }
    }
}
