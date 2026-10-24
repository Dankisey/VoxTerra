using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Scatter;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Zones;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class GroundScatterVisualTests
    {
        private const uint SEED = 7u;
        private const int GROUND_TOP = 3;
        private const int WATER_TOP = GROUND_TOP + 3;
        private const int CUBES = 12;
        private const float CUBE_SIZE = 0.2f;
        private const float SPREAD_RADIUS = 0.5f;
        private const float HALF = 0.5f;
        private const float TOLERANCE = 0.0001f;
        private const float COLOUR_TOLERANCE = 0.01f;
        private const float FALL_SECONDS = 3f;

        private GameObjectPool _pool;
        private ActionVisualPlayer _player;
        private ColumnWorld _world;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        [SetUp]
        public void SetUp()
        {
            DestroyScatters();
            _pool = new GameObjectPool(new PreloadedAssetsLoader());
            _world = new ColumnWorld();
            _player = new ActionVisualPlayer(null, null, _pool, _world,
                areaMeshDependency: _testComposition.Get<AreaMesh>(),
                blockPropertiesDependency: _testComposition.Get<BlockProperties>(),
                scatterLaunchDependency: _testComposition.Get<ScatterLaunch>(),
                seededFractionDependency: _testComposition.Get<SeededFraction>(),
                sparkMeshDependency: _testComposition.Get<SparkMesh>()
            );
        }

        [TearDown]
        public void TearDown()
        {
            DestroyScatters();
            _pool.Dispose();
        }

        private void DestroyScatters()
        {
            GameObject scatter = GameObject.Find(VoxelScatter.ROOT_NAME);

            while (scatter != null)
            {
                Object.DestroyImmediate(scatter.GetComponent<MeshFilter>().sharedMesh);
                Object.DestroyImmediate(scatter);
                scatter = GameObject.Find(VoxelScatter.ROOT_NAME);
            }
        }

        [TestCase(BlockType.Grass)]
        [TestCase(BlockType.Sand)]
        [TestCase(BlockType.Stone)]
        public void Scatter_SitsOnTheGroundUnderThePoint_InTheColourOfItsBlock(BlockType ground)
        {
            _world.Ground = ground;
            Vector3 point = new Vector3(0.5f, GROUND_TOP + 1.4f, 0.5f);

            _player.Show(Scatter(), new PointView(point), SEED);

            AssertScatterOn(GROUND_TOP + 1f, ground);
        }

        [Test]
        public void Splash_OverWater_SitsOnTheWaterSurface_InTheColourOfWater()
        {
            _world.HasWater = true;
            Vector3 point = new Vector3(0.5f, WATER_TOP + 1.4f, 0.5f);

            _player.Show(Scatter(), new PointView(point), SEED);

            AssertScatterOn(WATER_TOP + 1f, BlockType.Water);
        }

        [Test]
        public void Splash_FromUnderTheWater_RisesToItsSurface()
        {
            _world.HasWater = true;
            Vector3 point = new Vector3(0.5f, GROUND_TOP + 1.5f, 0.5f);

            _player.Show(Scatter(), new PointView(point), SEED);

            AssertScatterOn(WATER_TOP + 1f, BlockType.Water);
        }

        [Test]
        public void NoGroundWithinTheSearch_ShowsNothing()
        {
            Vector3 point = new Vector3(0.5f, GROUND_TOP + 10f, 0.5f);

            _player.Show(Scatter(), new PointView(point), SEED);

            Assert.That(GameObject.Find(VoxelScatter.ROOT_NAME), Is.Null);
        }

        [Test]
        public void Scatterer_PutsCubesAroundTheHitPoint_FlyingAwayFromItAndUp()
        {
            Vector3 hitPoint = new Vector3(0.5f, GROUND_TOP + 1f, 0.5f);
            List<ScatterCube> cubes = new List<ScatterCube>();

            new GroundScatterer(
                scatterLaunchDependency: _testComposition.Get<ScatterLaunch>(),
                seededFractionDependency: _testComposition.Get<SeededFraction>()
            ).Scatter(Scatter(), hitPoint, Color.white, false, SEED, cubes);

            Assert.That(cubes.Count, Is.EqualTo(CUBES));

            foreach (ScatterCube cube in cubes)
            {
                Vector3 sideways = cube.Position - hitPoint;
                sideways.y = 0f;
                Vector3 flight = cube.Velocity;
                flight.y = 0f;

                Assert.That(cube.Position.y, Is.EqualTo(hitPoint.y + CUBE_SIZE * HALF).Within(TOLERANCE), "Cube rests on the face");
                Assert.That(sideways.magnitude, Is.LessThanOrEqualTo(SPREAD_RADIUS + TOLERANCE), "Within scatter radius");
                Assert.That(Vector3.Dot(sideways, flight), Is.GreaterThan(0f), "Flies away from impact");
                Assert.That(cube.Velocity.y, Is.GreaterThan(0f), "And upward");
                Assert.That(cube.Size, Is.EqualTo(CUBE_SIZE));
            }
        }

        [Test]
        public void Splash_VanishesFallingBackIntoTheWater_WhileAGroundCubeSinksToTheBottom()
        {
            _world.HasWater = true;
            ScatterCubeMover mover = new ScatterCubeMover(_world, new VoxelScatterMotion());
            Vector3 start = new Vector3(0.5f, WATER_TOP + 1f + CUBE_SIZE * HALF, 0.5f);
            ScatterCube splash = new ScatterCube { Position = start, Size = CUBE_SIZE, Velocity = Vector3.up, VanishesInWater = true };
            ScatterCube stone = new ScatterCube { Position = start, Size = CUBE_SIZE, Velocity = Vector3.up };

            mover.Move(ref splash, FALL_SECONDS);
            mover.Move(ref stone, FALL_SECONDS);

            Assert.That(splash.IsGone, Is.True, "Splashes vanished in water");
            Assert.That(stone.IsGone, Is.False);
            Assert.That(stone.Position.y, Is.EqualTo(GROUND_TOP + 1f + CUBE_SIZE * HALF).Within(TOLERANCE), "Normal cube settled on the bottom");
        }

        [Test]
        public void GoneCubes_AreDrawnAsNothing_AndTheScatterEndsWhenAllAreGone()
        {
            _world.HasWater = true;
            ScatterCubeMover mover = new ScatterCubeMover(_world, new VoxelScatterMotion());
            Vector3 start = new Vector3(0.5f, WATER_TOP + 1f + CUBE_SIZE * HALF, 0.5f);
            ScatterCube splash = new ScatterCube { Position = start, Size = CUBE_SIZE, VanishesInWater = true, LifetimeSeconds = FALL_SECONDS };
            VoxelScatter scatter = new VoxelScatter(new[] { splash }, mover, new VoxelScatterMotion(), null);

            scatter.Advance(HALF);

            Assert.That(scatter.ScaleOf(0), Is.Zero);
            Assert.That(scatter.IsFinished, Is.True);
        }

        private void AssertScatterOn(float surfaceHeight, BlockType block)
        {
            GameObject scatter = GameObject.Find(VoxelScatter.ROOT_NAME);
            Assert.That(scatter, Is.Not.Null, "No scatter");
            Mesh mesh = scatter.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.bounds.min.y, Is.EqualTo(surfaceHeight).Within(TOLERANCE), "Cubes rest on the block top face");

            Color expected = _testComposition.Get<BlockProperties>().Colors[(int)block];

            foreach (Color colour in mesh.colors)
            {
                Assert.That(colour.r, Is.EqualTo(expected.r).Within(COLOUR_TOLERANCE));
                Assert.That(colour.g, Is.EqualTo(expected.g).Within(COLOUR_TOLERANCE));
                Assert.That(colour.b, Is.EqualTo(expected.b).Within(COLOUR_TOLERANCE));
            }
        }

        private GroundScatterActionVisualData Scatter()
        {
            ActionVisualPoint point = new ActionVisualPoint(CreatureBone.RightHand, Vector3.zero);

            return new GroundScatterActionVisualData(point, CUBES, CUBE_SIZE).WithSpreadRadius(SPREAD_RADIUS);
        }

        private sealed class ColumnWorld : IBlockReader
        {
            public BlockType Ground = BlockType.Grass;
            public bool HasWater;

            public BlockType GetBlock(int3 position)
            {
                if (position.y <= GROUND_TOP)
                    return Ground;

                bool isInWater = HasWater && position.y <= WATER_TOP;

                return isInWater ? BlockType.Water : BlockType.Air;
            }

            public bool IsSolid(int3 position)
            {
                return position.y <= GROUND_TOP;
            }
        }

        private sealed class PointView : ICombatantView
        {
            private readonly Vector3 _point;

            public PointView(Vector3 point)
            {
                _point = point;
            }

            public bool ExistsInScene => true;
            public CombatantRenderParts RenderParts { get; } = new CombatantRenderParts();
            public uint NetworkId => 1u;
            public bool IsOwner => false;
            public float3 FeetPosition => float3.zero;
            public float3 VisibleFeetPosition => float3.zero;
            public Transform VisibleBody => null;
            public Transform HeadBone => null;
            public Transform TorsoBone => null;
            public Vector3 VisibleHeadTop => Vector3.zero;
            public Vector3 VisibleLaunchPoint => Vector3.zero;

            public MovementBody Shape => default(MovementBody);

            public void AddZoneMeshesTo(byte zone, List<MeshFilter> meshes)
            {
            }

            public bool TryGetVisibleActionDefinition(out VisibleCombatAction action, out CombatActionDefinition definition)
            {
                action = default(VisibleCombatAction);
                definition = null;

                return false;
            }

            public bool TryGetPointNearBone(CreatureBone bone, Vector3 offset, out Vector3 position, out Quaternion rotation)
            {
                position = _point + offset;
                rotation = Quaternion.identity;

                return true;
            }

            public void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings)
            {
            }
        }
    }
}
