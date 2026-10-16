using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Death;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class DeathShatterTests
    {
        private const string BODY_MATERIAL_PATH = "Assets/_Project/Art/Materials/Character.mat";
        private const uint SEED = 7u;
        private const float FRAME_SECONDS = 1f / 60f;
        private const float COLOR_TOLERANCE = 0.001f;
        private const float POSITION_TOLERANCE = 0.0001f;
        private const float PART_SIZE = 0.5f;
        private const float HUGE_PART_SIZE = 10f;
        private const float DROP_HEIGHT = 3f;
        private const float SETTLE_SECONDS = 3f;
        private const float BLOCK_CENTER = 0.5f;
        private const float HALF = 0.5f;
        private const int CUBE_FACES = 6;
        private const int WALL_X = 3;
        private const int WALL_HALF_WIDTH = 2;
        private const int WALL_HEIGHT = 3;
        private const float FAST_SPEED = 20f;
        private const float MIN_SIDEWAYS_OFFSET = 0.01f;

        private static readonly Color HeadColor = new Color(1f, 0f, 0f, 1f);
        private static readonly Color HeadTint = new Color(0.5f, 1f, 1f, 1f);
        private static readonly Color TorsoColor = new Color(0f, 0f, 1f, 1f);

        private readonly List<Object> _owned = new List<Object>();
        private readonly List<ShatterCube> _cubes = new List<ShatterCube>();
        private readonly HashSet<int> _existingShatters = new HashSet<int>();

        private Material _bodyMaterial;
        private DeathShatterVisual _visual;
        private BodyShatterer _shatterer;
        private MovementTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _bodyMaterial = AssetDatabase.LoadAssetAtPath<Material>(BODY_MATERIAL_PATH);
            Assert.That(_bodyMaterial, Is.Not.Null);
            _visual = new DeathShatterVisual();
            _shatterer = new BodyShatterer();
            _world = new MovementTestWorld();

            foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (candidate.name == DeathShatter.ROOT_NAME)
                    _existingShatters.Add(candidate.GetInstanceID());
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                bool isCreatedShatter = candidate.name == DeathShatter.ROOT_NAME && _existingShatters.Contains(candidate.GetInstanceID()) == false;

                if (isCreatedShatter == false)
                    continue;

                Object.DestroyImmediate(candidate.GetComponent<MeshFilter>().sharedMesh);
                Object.DestroyImmediate(candidate);
            }

            for (int index = _owned.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(_owned[index]);

            _owned.Clear();
            _existingShatters.Clear();
            _world.Dispose();
        }

        [Test]
        public void Shatterer_PutsCubesInsideTheBodyInItsColors()
        {
            Vector3 torsoCenter = Vector3.up * PART_SIZE;
            Vector3 headCenter = torsoCenter + Vector3.up * PART_SIZE * 2f;
            MeshRenderer head = CreatePart(headCenter, PART_SIZE, HeadColor, _bodyMaterial);
            SetTint(head, HeadTint);
            MeshRenderer torso = CreatePart(torsoCenter, PART_SIZE, TorsoColor, _bodyMaterial);

            _shatterer.Shatter(new[] { head, torso }, _bodyMaterial, _visual, SEED, _cubes);

            Color tintedHead = HeadColor * HeadTint;
            Assert.That(_cubes.Count, Is.GreaterThan(0));

            foreach (ShatterCube cube in _cubes)
            {
                bool isInHead = IsInside(cube.Position, headCenter, PART_SIZE);
                bool isInTorso = IsInside(cube.Position, torsoCenter, PART_SIZE);
                Assert.That(isInHead || isInTorso, Is.True, "Cube outside the body at " + cube.Position);

                Color expected = isInHead ? tintedHead : TorsoColor;
                AssertSameColor(cube.Color, expected);
            }
        }

        [Test]
        public void Shatterer_CountFollowsBodySurfaceUpToTheLimit()
        {
            MeshRenderer small = CreatePart(Vector3.zero, PART_SIZE, TorsoColor, _bodyMaterial);
            float smallArea = PART_SIZE * PART_SIZE * CUBE_FACES;
            int expectedSmallCount = Mathf.CeilToInt(smallArea * _visual.CubesPerSquareMeter);

            _shatterer.Shatter(new[] { small }, _bodyMaterial, _visual, SEED, _cubes);
            Assert.That(expectedSmallCount, Is.LessThan(_visual.MaxCubes));
            Assert.That(_cubes.Count, Is.EqualTo(expectedSmallCount));

            MeshRenderer huge = CreatePart(Vector3.zero, HUGE_PART_SIZE, TorsoColor, _bodyMaterial);
            _shatterer.Shatter(new[] { huge }, _bodyMaterial, _visual, SEED, _cubes);
            Assert.That(_cubes.Count, Is.EqualTo(_visual.MaxCubes));
        }

        [Test]
        public void Shatterer_IgnoresHiddenPartsAndPartsOfOtherMaterials()
        {
            Material otherMaterial = new Material(_bodyMaterial);
            _owned.Add(otherMaterial);
            MeshRenderer outline = CreatePart(Vector3.zero, PART_SIZE, TorsoColor, otherMaterial);
            MeshRenderer hidden = CreatePart(Vector3.zero, PART_SIZE, TorsoColor, _bodyMaterial);
            hidden.forceRenderingOff = true;

            _shatterer.Shatter(new[] { outline, hidden }, _bodyMaterial, _visual, SEED, _cubes);

            Assert.That(_cubes.Count, Is.EqualTo(0));
        }

        [Test]
        public void Shatterer_SameSeed_GivesSameCubes()
        {
            MeshRenderer part = CreatePart(Vector3.zero, PART_SIZE, TorsoColor, _bodyMaterial);
            List<ShatterCube> first = new List<ShatterCube>();

            _shatterer.Shatter(new[] { part }, _bodyMaterial, _visual, SEED, first);
            _shatterer.Shatter(new[] { part }, _bodyMaterial, _visual, SEED, _cubes);

            Assert.That(_cubes.Count, Is.EqualTo(first.Count));

            for (int index = 0; index < first.Count; index++)
            {
                Assert.That(_cubes[index].Position, Is.EqualTo(first[index].Position));
                Assert.That(_cubes[index].Velocity, Is.EqualTo(first[index].Velocity));
            }
        }

        [Test]
        public void Shatterer_LaunchesCubesUpAndAwayFromTheBody()
        {
            MeshRenderer part = CreatePart(Vector3.zero, PART_SIZE, TorsoColor, _bodyMaterial);

            _shatterer.Shatter(new[] { part }, _bodyMaterial, _visual, SEED, _cubes);

            foreach (ShatterCube cube in _cubes)
            {
                Vector3 sideways = new Vector3(cube.Position.x, 0f, cube.Position.z);
                Vector3 sidewaysVelocity = new Vector3(cube.Velocity.x, 0f, cube.Velocity.z);
                Assert.That(cube.Velocity.y, Is.GreaterThanOrEqualTo(_visual.MinUpSpeed - POSITION_TOLERANCE));

                // Над самой серединой тела направление в сторону случайное.
                if (sideways.magnitude > MIN_SIDEWAYS_OFFSET)
                    Assert.That(Vector3.Dot(sideways, sidewaysVelocity), Is.GreaterThanOrEqualTo(0f));
            }
        }

        [Test]
        public void Mover_LandsCubeOnTheBlockTopWithoutSinking()
        {
            ShatterCubeMover mover = new ShatterCubeMover(_world, _visual);
            ShatterCube cube = CubeAt(new Vector3(BLOCK_CENTER, MovementTestWorld.GROUND_HEIGHT + DROP_HEIGHT, BLOCK_CENTER), Vector3.zero);
            float restingHeight = MovementTestWorld.GROUND_HEIGHT + _visual.CubeSize * HALF;

            for (float seconds = 0f; seconds < SETTLE_SECONDS; seconds += FRAME_SECONDS)
            {
                mover.Move(ref cube, FRAME_SECONDS);
                Assert.That(cube.Position.y, Is.GreaterThanOrEqualTo(restingHeight - POSITION_TOLERANCE));
            }

            Assert.That(cube.IsLying, Is.True);
            Assert.That(cube.Position.y, Is.EqualTo(restingHeight).Within(POSITION_TOLERANCE));
        }

        [Test]
        public void Mover_LongFrame_DoesNotPassThroughTheGround()
        {
            ShatterCubeMover mover = new ShatterCubeMover(_world, _visual);
            ShatterCube cube = CubeAt(new Vector3(BLOCK_CENTER, MovementTestWorld.GROUND_HEIGHT + DROP_HEIGHT, BLOCK_CENTER), Vector3.down * FAST_SPEED);

            mover.Move(ref cube, SETTLE_SECONDS);

            Assert.That(cube.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT + _visual.CubeSize * HALF).Within(POSITION_TOLERANCE));
        }

        [Test]
        public void Mover_BouncesOffAWallAndStopsSliding()
        {
            int groundTop = (int)MovementTestWorld.GROUND_HEIGHT;
            _world.PlaceBlocksInBox(
                new int3(WALL_X, groundTop, -WALL_HALF_WIDTH),
                new int3(WALL_X, groundTop + WALL_HEIGHT, WALL_HALF_WIDTH),
                BlockType.Stone
            );
            ShatterCubeMover mover = new ShatterCubeMover(_world, _visual);
            ShatterCube cube = CubeAt(new Vector3(BLOCK_CENTER, MovementTestWorld.GROUND_HEIGHT + HALF, BLOCK_CENTER), Vector3.right * FAST_SPEED);

            for (float seconds = 0f; seconds < SETTLE_SECONDS; seconds += FRAME_SECONDS)
            {
                mover.Move(ref cube, FRAME_SECONDS);
                Assert.That(cube.Position.x, Is.LessThan(WALL_X));
            }

            Assert.That(cube.IsLying, Is.True);
            Assert.That(cube.Velocity.magnitude, Is.LessThan(POSITION_TOLERANCE));
        }

        [Test]
        public void Shatter_DropsCubesInsideBlocks()
        {
            ShatterCubeMover mover = new ShatterCubeMover(_world, _visual);
            ShatterCube free = CubeAt(new Vector3(BLOCK_CENTER, MovementTestWorld.GROUND_HEIGHT + DROP_HEIGHT, BLOCK_CENTER), Vector3.zero);
            ShatterCube buried = CubeAt(new Vector3(BLOCK_CENTER, MovementTestWorld.GROUND_HEIGHT - HALF, BLOCK_CENTER), Vector3.zero);

            DeathShatter shatter = new DeathShatter(new[] { free, buried }, mover, _visual, _bodyMaterial);

            Assert.That(shatter.Cubes.Count, Is.EqualTo(1));
            Assert.That(shatter.Cubes[0].Position, Is.EqualTo(free.Position));
        }

        [Test]
        public void Shatter_CubesShrinkAwayAndShatterEndsAfterLifetime()
        {
            ShatterCubeMover mover = new ShatterCubeMover(_world, _visual);
            ShatterCube cube = CubeAt(new Vector3(BLOCK_CENTER, MovementTestWorld.GROUND_HEIGHT + DROP_HEIGHT, BLOCK_CENTER), Vector3.up);
            DeathShatter shatter = new DeathShatter(new[] { cube }, mover, _visual, _bodyMaterial);
            float shrinkStartSeconds = _visual.LifetimeSeconds - _visual.ShrinkSeconds;
            bool isGone = false;
            float seconds = 0f;

            while (isGone == false)
            {
                bool isBeforeShrink = seconds < shrinkStartSeconds - FRAME_SECONDS;

                if (isBeforeShrink)
                    Assert.That(shatter.ScaleOf(0), Is.EqualTo(1f));

                shatter.Advance(FRAME_SECONDS);
                isGone = shatter.IsFinished;
                seconds += FRAME_SECONDS;
            }

            Assert.That(seconds, Is.EqualTo(_visual.LifetimeSeconds).Within(FRAME_SECONDS * 2f));
            Assert.That(shatter.ScaleOf(0), Is.EqualTo(0f));
        }

        private ShatterCube CubeAt(Vector3 position, Vector3 velocity)
        {
            return new ShatterCube
            {
                Position = position,
                Velocity = velocity,
                Color = TorsoColor,
                LifetimeSeconds = _visual.LifetimeSeconds
            };
        }

        private MeshRenderer CreatePart(Vector3 center, float size, Color color, Material material)
        {
            CubeMeshBuilder builder = new CubeMeshBuilder(1);
            builder.AddCube(Vector3.zero, size, color);
            Mesh mesh = builder.Build("Part");
            _owned.Add(mesh);

            GameObject part = new GameObject("Part");
            _owned.Add(part);
            part.transform.position = center;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;

            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            return renderer;
        }

        private static void SetTint(MeshRenderer part, Color tint)
        {
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetColor(Shader.PropertyToID("_Tint"), tint);
            part.SetPropertyBlock(properties);
        }

        private static bool IsInside(Vector3 position, Vector3 center, float size)
        {
            Vector3 offset = position - center;
            float half = size * HALF + POSITION_TOLERANCE;

            return Mathf.Abs(offset.x) <= half && Mathf.Abs(offset.y) <= half && Mathf.Abs(offset.z) <= half;
        }

        private static void AssertSameColor(Color actual, Color expected)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(COLOR_TOLERANCE));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(COLOR_TOLERANCE));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(COLOR_TOLERANCE));
        }
    }
}
