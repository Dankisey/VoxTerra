using _Project.Code.Client.Presentation.Characters.Rig;
using System.Collections.Generic;
using _Project.Code.Client.Presentation;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Death;
using _Project.Code.Client.Presentation.Combat.Scatter;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class DeathShatterTests
    {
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
        private const float STANDARD_BODY = 1f;
        private const float BIG_BODY = 2f;

        private readonly Color _headColor = new Color(1f, 0f, 0f, 1f);
        private readonly Color _headTint = new Color(0.5f, 1f, 1f, 1f);
        private readonly Color _torsoColor = new Color(0f, 0f, 1f, 1f);

        private readonly List<Object> _owned = new List<Object>();
        private readonly List<ScatterCube> _cubes = new List<ScatterCube>();
        private readonly HashSet<int> _existingShatters = new HashSet<int>();
        private readonly TestContentFinder _contentFinder = new TestContentFinder();

        private Material _bodyMaterial;
        private DeathShatterVisual _visual;
        private BodyShatterer _shatterer;
        private MovementTestWorld _world;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        [SetUp]
        public void SetUp()
        {
            _bodyMaterial = _contentFinder.LoadGameplayAssets().CharacterMaterial;
            Assert.That(_bodyMaterial, Is.Not.Null);
            _visual = new DeathShatterVisual();
            _shatterer = new BodyShatterer(
                scatterLaunchDependency: _testComposition.Get<ScatterLaunch>(),
                seededFractionDependency: _testComposition.Get<SeededFraction>(),
                colorGroupPainter: _testComposition.Get<ColorGroupPainter>()
            );
            _world = new MovementTestWorld();

            foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (candidate.name == VoxelScatter.ROOT_NAME)
                    _existingShatters.Add(candidate.GetInstanceID());
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                bool isCreatedShatter = candidate.name == VoxelScatter.ROOT_NAME && _existingShatters.Contains(candidate.GetInstanceID()) == false;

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
            MeshRenderer head = CreatePart(headCenter, PART_SIZE, _headColor, _bodyMaterial);
            SetTint(head, _headTint);
            MeshRenderer torso = CreatePart(torsoCenter, PART_SIZE, _torsoColor, _bodyMaterial);

            _shatterer.Shatter(new[] { head, torso }, _bodyMaterial, _visual, STANDARD_BODY, SEED, _cubes);

            Color tintedHead = _headColor * _headTint;
            Assert.That(_cubes.Count, Is.GreaterThan(0));

            foreach (ScatterCube cube in _cubes)
            {
                bool isInHead = IsInside(cube.Position, headCenter, PART_SIZE);
                bool isInTorso = IsInside(cube.Position, torsoCenter, PART_SIZE);
                Assert.That(isInHead || isInTorso, Is.True, "Cube outside the body at " + cube.Position);

                Color expected = isInHead ? tintedHead : _torsoColor;
                AssertSameColor(cube.Color, expected);
            }
        }

        [Test]
        public void Shatterer_CountFollowsBodySurfaceUpToTheLimit()
        {
            MeshRenderer small = CreatePart(Vector3.zero, PART_SIZE, _torsoColor, _bodyMaterial);
            float smallArea = PART_SIZE * PART_SIZE * CUBE_FACES;
            int expectedSmallCount = Mathf.CeilToInt(smallArea * _visual.CubesPerSquareMeter);

            _shatterer.Shatter(new[] { small }, _bodyMaterial, _visual, STANDARD_BODY, SEED, _cubes);
            Assert.That(expectedSmallCount, Is.LessThan(_visual.MaxCubes));
            Assert.That(_cubes.Count, Is.EqualTo(expectedSmallCount));

            MeshRenderer huge = CreatePart(Vector3.zero, HUGE_PART_SIZE, _torsoColor, _bodyMaterial);
            _shatterer.Shatter(new[] { huge }, _bodyMaterial, _visual, STANDARD_BODY, SEED, _cubes);
            Assert.That(_cubes.Count, Is.EqualTo(_visual.MaxCubes));

            _shatterer.Shatter(new[] { huge }, _bodyMaterial, _visual, BIG_BODY, SEED, _cubes);
            Assert.That(_cubes.Count, Is.EqualTo(Mathf.RoundToInt(_visual.MaxCubes * BIG_BODY)), "Large body limit grows with body size");
        }

        [Test]
        public void Shatterer_IgnoresHiddenPartsAndPartsOfOtherMaterials()
        {
            Material otherMaterial = new Material(_bodyMaterial);
            _owned.Add(otherMaterial);
            MeshRenderer outline = CreatePart(Vector3.zero, PART_SIZE, _torsoColor, otherMaterial);
            MeshRenderer hidden = CreatePart(Vector3.zero, PART_SIZE, _torsoColor, _bodyMaterial);
            hidden.forceRenderingOff = true;

            _shatterer.Shatter(new[] { outline, hidden }, _bodyMaterial, _visual, STANDARD_BODY, SEED, _cubes);

            Assert.That(_cubes.Count, Is.EqualTo(0));
        }

        [Test]
        public void Shatterer_SameSeed_GivesSameCubes()
        {
            MeshRenderer part = CreatePart(Vector3.zero, PART_SIZE, _torsoColor, _bodyMaterial);
            List<ScatterCube> first = new List<ScatterCube>();

            _shatterer.Shatter(new[] { part }, _bodyMaterial, _visual, STANDARD_BODY, SEED, first);
            _shatterer.Shatter(new[] { part }, _bodyMaterial, _visual, STANDARD_BODY, SEED, _cubes);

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
            MeshRenderer part = CreatePart(Vector3.zero, PART_SIZE, _torsoColor, _bodyMaterial);

            _shatterer.Shatter(new[] { part }, _bodyMaterial, _visual, STANDARD_BODY, SEED, _cubes);

            foreach (ScatterCube cube in _cubes)
            {
                Vector3 sideways = new Vector3(cube.Position.x, 0f, cube.Position.z);
                Vector3 sidewaysVelocity = new Vector3(cube.Velocity.x, 0f, cube.Velocity.z);
                Assert.That(cube.Velocity.y, Is.GreaterThanOrEqualTo(_visual.Motion.MinUpSpeed - POSITION_TOLERANCE));

                if (sideways.magnitude > MIN_SIDEWAYS_OFFSET)
                    Assert.That(Vector3.Dot(sideways, sidewaysVelocity), Is.GreaterThanOrEqualTo(0f));
            }
        }

        [Test]
        public void Shatterer_BigBodyCubes_GrowWithTheBodyAndSitHalfTheirSizeInsideIt()
        {
            Vector3 center = Vector3.up * PART_SIZE;
            MeshRenderer torso = CreatePart(center, PART_SIZE, _torsoColor, _bodyMaterial);
            float bigCube = _visual.CubeSize * BIG_BODY;

            _shatterer.Shatter(new[] { torso }, _bodyMaterial, _visual, BIG_BODY, SEED, _cubes);

            Assert.That(_cubes.Count, Is.GreaterThan(0));
            float insideFace = PART_SIZE * HALF - bigCube * HALF;

            foreach (ScatterCube cube in _cubes)
            {
                Vector3 offset = cube.Position - center;
                bool isHalfInsideAFace = IsAt(offset.x, insideFace) || IsAt(offset.y, insideFace) || IsAt(offset.z, insideFace);
                Assert.That(cube.Size, Is.EqualTo(bigCube).Within(POSITION_TOLERANCE));
                Assert.That(isHalfInsideAFace, Is.True, "Cube is half its size inside its face: " + offset);
                Assert.That(IsInside(cube.Position, center, PART_SIZE), Is.True);
            }
        }

        [Test]
        public void Mover_BigCube_LiesOnTheBlockTopByItsOwnSize()
        {
            ScatterCubeMover mover = new ScatterCubeMover(_world, _visual.Motion);
            ScatterCube cube = CubeAt(new Vector3(BLOCK_CENTER, MovementTestWorld.GROUND_HEIGHT + DROP_HEIGHT, BLOCK_CENTER), Vector3.zero);
            cube.Size = _visual.CubeSize * BIG_BODY;

            mover.Move(ref cube, SETTLE_SECONDS);

            Assert.That(cube.Position.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT + cube.Size * HALF).Within(POSITION_TOLERANCE));
        }

        [Test]
        public void Mover_LandsCubeOnTheBlockTopWithoutSinking()
        {
            ScatterCubeMover mover = new ScatterCubeMover(_world, _visual.Motion);
            ScatterCube cube = CubeAt(new Vector3(BLOCK_CENTER, MovementTestWorld.GROUND_HEIGHT + DROP_HEIGHT, BLOCK_CENTER), Vector3.zero);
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
            ScatterCubeMover mover = new ScatterCubeMover(_world, _visual.Motion);
            ScatterCube cube = CubeAt(new Vector3(BLOCK_CENTER, MovementTestWorld.GROUND_HEIGHT + DROP_HEIGHT, BLOCK_CENTER), Vector3.down * FAST_SPEED);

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
            ScatterCubeMover mover = new ScatterCubeMover(_world, _visual.Motion);
            ScatterCube cube = CubeAt(new Vector3(BLOCK_CENTER, MovementTestWorld.GROUND_HEIGHT + HALF, BLOCK_CENTER), Vector3.right * FAST_SPEED);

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
            ScatterCubeMover mover = new ScatterCubeMover(_world, _visual.Motion);
            ScatterCube free = CubeAt(new Vector3(BLOCK_CENTER, MovementTestWorld.GROUND_HEIGHT + DROP_HEIGHT, BLOCK_CENTER), Vector3.zero);
            ScatterCube buried = CubeAt(new Vector3(BLOCK_CENTER, MovementTestWorld.GROUND_HEIGHT - HALF, BLOCK_CENTER), Vector3.zero);

            VoxelScatter shatter = new VoxelScatter(new[] { free, buried }, mover, _visual.Motion, _bodyMaterial);

            Assert.That(shatter.Cubes.Count, Is.EqualTo(1));
            Assert.That(shatter.Cubes[0].Position, Is.EqualTo(free.Position));
        }

        [Test]
        public void Shatter_CubesShrinkAwayAndShatterEndsAfterLifetime()
        {
            ScatterCubeMover mover = new ScatterCubeMover(_world, _visual.Motion);
            ScatterCube cube = CubeAt(new Vector3(BLOCK_CENTER, MovementTestWorld.GROUND_HEIGHT + DROP_HEIGHT, BLOCK_CENTER), Vector3.up);
            VoxelScatter shatter = new VoxelScatter(new[] { cube }, mover, _visual.Motion, _bodyMaterial);
            float shrinkStartSeconds = _visual.Motion.LifetimeSeconds - _visual.Motion.ShrinkSeconds;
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

            Assert.That(seconds, Is.EqualTo(_visual.Motion.LifetimeSeconds).Within(FRAME_SECONDS * 2f));
            Assert.That(shatter.ScaleOf(0), Is.EqualTo(0f));
        }

        private ScatterCube CubeAt(Vector3 position, Vector3 velocity)
        {
            return new ScatterCube
            {
                Position = position,
                Size = _visual.CubeSize,
                Velocity = velocity,
                Color = _torsoColor,
                LifetimeSeconds = _visual.Motion.LifetimeSeconds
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

        private void SetTint(MeshRenderer part, Color tint)
        {
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetColor(Shader.PropertyToID(ShaderPropertyNames.TINT), tint);
            part.SetPropertyBlock(properties);
        }

        private bool IsAt(float offset, float distanceFromCenter)
        {
            return Mathf.Abs(Mathf.Abs(offset) - distanceFromCenter) <= POSITION_TOLERANCE;
        }

        private bool IsInside(Vector3 position, Vector3 center, float size)
        {
            Vector3 offset = position - center;
            float half = size * HALF + POSITION_TOLERANCE;

            return Mathf.Abs(offset.x) <= half && Mathf.Abs(offset.y) <= half && Mathf.Abs(offset.z) <= half;
        }

        private void AssertSameColor(Color actual, Color expected)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(COLOR_TOLERANCE));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(COLOR_TOLERANCE));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(COLOR_TOLERANCE));
        }
    }
}
