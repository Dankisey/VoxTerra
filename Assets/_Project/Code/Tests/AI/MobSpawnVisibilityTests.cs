using System.Collections.Generic;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.Net.Input;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobSpawnVisibilityTests
    {
        private MobSpawnTestWorld _world;
        private Contexts _contexts;
        private List<GameEntity> _players;
        private MovementBody _body;
        private readonly CombatAimParamsCreator _combatAimParamsCreator;
        private readonly MobSpawnVisibility _mobSpawnVisibility;
        private readonly VoxelRaycast _voxelRaycast;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobSpawnVisibilityTests()
        {
            _combatAimParamsCreator = _testComposition.Get<CombatAimParamsCreator>();
            _mobSpawnVisibility = _testComposition.Get<MobSpawnVisibility>();
            _voxelRaycast = _testComposition.Get<VoxelRaycast>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MobSpawnTestWorld();
            _contexts = new Contexts();
            _players = new List<GameEntity>();
            _body = new MovementBody { Radius = 0.4f, Height = 1.2f };
            AddPlayer(new float3(0f, MobSpawnTestWorld.FEET, 0f), 0f, 0f);
        }

        [Test]
        public void InFront_IsBlockedButBehindIsAllowed()
        {
            Assert.That(IsAllowed(new float3(0f, MobSpawnTestWorld.FEET, 40f)), Is.False);
            Assert.That(IsAllowed(new float3(0f, MobSpawnTestWorld.FEET, -40f)), Is.True);
        }

        [TestCase(23.99f, false)]
        [TestCase(24f, true)]
        public void MinimumDistance_AppliesBehindAndIgnoresVerticalGap(float distance, bool allowed)
        {
            Assert.That(IsAllowed(new float3(0f, MobSpawnTestWorld.FEET - 0.1f, -distance)), Is.EqualTo(allowed));
            Assert.That(IsAllowed(new float3(0f, 200f, -distance)), Is.EqualTo(allowed));
        }

        [Test]
        public void SecondPlayer_CanBlockFirstPlayersBlindSpot()
        {
            float3 point = new float3(0f, MobSpawnTestWorld.FEET, -40f);
            Assert.That(IsAllowed(point), Is.True);
            AddPlayer(new float3(0f, MobSpawnTestWorld.FEET, -80f), 0f, 0f);

            Assert.That(IsAllowed(point), Is.False);
        }

        [Test]
        public void KnownWall_AllowsHiddenWanderer()
        {
            _world.PlaceBlocksInBox(new int3(-2, 11, 20), new int3(2, 15, 20));

            Assert.That(IsAllowed(new float3(0f, MobSpawnTestWorld.FEET, 40f)), Is.True);
        }

        [Test]
        public void UnknownStone_DoesNotProveOcclusion()
        {
            _world.ExcludeChunk(new int3(0, 0, 1));

            Assert.That(IsAllowed(new float3(0f, MobSpawnTestWorld.FEET, 70f)), Is.False);
        }

        [Test]
        public void VisibleHead_StillBlocksSpawnWhenLowerBodyIsHidden()
        {
            _body.Height = 4f;
            _world.PlaceBlocksInBox(new int3(-2, 11, 20), new int3(2, 12, 20));

            Assert.That(IsAllowed(new float3(0f, MobSpawnTestWorld.FEET, 40f)), Is.False);
        }

        [Test]
        public void HiddenAxis_StillBlocksSpawnWhenSideOfBodyIsVisible()
        {
            _players.Clear();
            AddPlayer(new float3(0.9f, MobSpawnTestWorld.FEET, -30f), 0f, 0f);
            _body.Radius = 0.45f;
            _body.Height = 1.25f;
            _world.PlaceBlocksInBox(new int3(0, 11, 0), new int3(0, 15, 0));

            Assert.That(IsAllowed(new float3(0.9f, MobSpawnTestWorld.FEET, 5f)), Is.False);
        }

        [Test]
        public void VisibleTopEdge_BlocksSpawnWhenInnerBodyRowsAreHidden()
        {
            const float HOVER_HEIGHT = 1.5f;
            const int WALL_Z = 28;
            const int TARGET_Z = 40;
            float height = MobSpawnTestWorld.FEET + HOVER_HEIGHT;
            InputCommand command = _players[0].input.Value;
            command.CameraPosition = new float3(0f, height, 0f);
            _players[0].ReplaceInput(command);
            _body.Radius = 0.35f;
            _body.Height = 0.75f;
            _world.PlaceBlocksInBox(new int3(-2, MobSpawnTestWorld.SURFACE + 1, WALL_Z), new int3(2, MobSpawnTestWorld.SURFACE + 2, WALL_Z));
            float3 feet = new float3(0f, height, TARGET_Z);
            float3 top = feet + new float3(0f, _body.Height, 0f);
            float3 ray = top - command.CameraPosition;
            bool isTopHidden = _voxelRaycast.TryFirstSolid(_world, command.CameraPosition, ray, math.length(ray), out _);

            Assert.That(isTopHidden, Is.False, "The upper body edge is exposed above the wall");
            Assert.That(IsAllowed(feet), Is.False);
        }

        [Test]
        public void MissingInput_DoesNotAssumePlayerIsLookingAway()
        {
            _players[0].RemoveInput();

            Assert.That(IsAllowed(new float3(0f, MobSpawnTestWorld.FEET, -40f)), Is.False);
        }

        [Test]
        public void BodyAtConeEdge_IsCountedAsVisible()
        {
            float angle = math.radians(80.4f);
            float3 point = new float3(math.sin(angle) * 40f, MobSpawnTestWorld.FEET, math.cos(angle) * 40f);

            Assert.That(IsAllowed(point), Is.False);
        }

        [Test]
        public void PitchAndCameraOrigin_AreReadFromServerInput()
        {
            GameEntity player = _players[0];
            InputCommand command = new InputCommand(1u, float2.zero, 0f, -math.PI * 0.5f, false);
            command.CameraPosition = new float3(0f, MobSpawnTestWorld.FEET + 1.5f, -12f);
            player.ReplaceInput(command);

            Assert.That(IsAllowed(new float3(0f, 100f, 25f)), Is.False);
        }

        private void AddPlayer(float3 feet, float yaw, float pitch)
        {
            GameEntity player = _contexts.game.CreateEntity();
            player.AddPosition(feet);
            player.AddInput(new InputCommand(1u, float2.zero, yaw, pitch, false));
            _players.Add(player);
        }

        private bool IsAllowed(float3 feet)
        {
            return _mobSpawnVisibility.IsAllowed(feet, _body, _players, _world, _combatAimParamsCreator.Create(), 24f, 160f);
        }
    }
}
