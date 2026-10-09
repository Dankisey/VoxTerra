using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Movement
{
    /// <summary>Подъём у внутреннего угла не удерживает тело в воздухе перед занятой точкой посадки.</summary>
    [TestFixture]
    public sealed class StepUpCornerTests
    {
        private const float WOLF_RADIUS = 0.45f;
        private const float WOLF_HEIGHT = 1.25f;
        private const float WOLF_SPEED = 5f;
        private const float PLAYER_SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const float STEP_HEIGHT = 1f;
        private const float STEP_SPEED = 6f;
        private const float FEET_HEIGHT = 11.79999f;
        private const float CORNER_Z = 0.44900036f;
        private const float FULL_STAMINA = 100f;
        private const float MIN_ADVANCE = 0.5f;
        private const int REPLAY_TICKS = 30;
        private const uint START_TICK = 100u;

        private static readonly float3 OldStep = new float3(-0.9999707f, 0f, -0.00765912654f);
        private static readonly float3 NewDirection = new float3(-0.2682f, 0f, 0.2967f);
        private static readonly float2 PlayerInput = new float2(0f, 1f);

        private MovementTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [TestCase(WOLF_RADIUS, WOLF_HEIGHT, WOLF_SPEED)]
        [TestCase(MovementTestWorld.CHARACTER_RADIUS, CharacterRigConstants.SHAPE_HEIGHT, PLAYER_SPEED)]
        public void SupportedButBlockedLanding_CancelsTheOldStep(float radius, float height, float speed)
        {
            PlaceCorner();
            MovementBody body = Body(radius, height, speed);
            float3 feet = CornerFeet(body);
            float3 nextFeet = feet + OldStep * (speed * SimulationTime.TICK_DELTA);
            AssertIsFree(feet, body);
            Assert.That(VoxelBox.IsSupported(_world, nextFeet, radius), Is.True, "мешающий блок одновременно даёт щупу опору");
            Assert.That(VoxelBox.IsBlocked(_world, nextFeet, radius, height, out _, out _), Is.True);

            bool keepsRising = StepUpRules.TryRise(_world, body, feet, speed, NewDirection, false, false, OldStep,
                out float3 stepDirection, out float riseSpeed
            );

            Assert.That(keepsRising, Is.False, "опора не разрешает удерживать высоту перед занятой коробкой");
            Assert.That(stepDirection, Is.EqualTo(float3.zero));
            Assert.That(riseSpeed, Is.EqualTo(0f));
        }

        [TestCase(WOLF_RADIUS, WOLF_HEIGHT, WOLF_SPEED)]
        [TestCase(MovementTestWorld.CHARACTER_RADIUS, CharacterRigConstants.SHAPE_HEIGHT, PLAYER_SPEED)]
        public void FreeSupportedLanding_KeepsHeightUntilTheBodyReachesTheStep(float radius, float height, float speed)
        {
            _world.PlaceBlock(new int3(-1, 11, 0), BlockType.Stone);
            MovementBody body = Body(radius, height, speed);
            float3 feet = CornerFeet(body);
            feet.y = MovementTestWorld.GROUND_HEIGHT + STEP_HEIGHT;
            Assert.That(VoxelBox.IsSupported(_world, feet, radius), Is.False, "тело ещё над краем");

            bool keepsRising = StepUpRules.TryRise(_world, body, feet, speed, float3.zero, false, false, OldStep,
                out float3 stepDirection, out float riseSpeed
            );
            float3 velocity = stepDirection * speed;
            velocity.y = riseSpeed;
            float3 landedFeet = feet;
            MovementStep.MoveThroughVoxels(_world, _world.MovementSettings, radius, height, ref landedFeet, ref velocity);

            Assert.That(keepsRising, Is.True, "свободный перенос над краем должен сохраниться");
            Assert.That(riseSpeed, Is.EqualTo(0f));
            Assert.That(landedFeet.y, Is.EqualTo(feet.y));
            Assert.That(math.distance(landedFeet, feet), Is.GreaterThan(0f));
            AssertIsFree(landedFeet, body);
            Assert.That(VoxelBox.IsSupported(_world, landedFeet, radius), Is.True);
        }

        [Test]
        public void MobAtTheCorner_ReleasesTheOldStepAndFollowsItsNewDirection_WithRepeatableTicks()
        {
            PlaceCorner();
            MovementBody body = Body(WOLF_RADIUS, WOLF_HEIGHT, WOLF_SPEED);
            MovementState[] first = RunMob(body);
            MovementState[] replay = RunMob(body);

            Assert.That(first[0].IsSteppingUp, Is.False, "первый же тик должен освободить старое направление");
            Assert.That(first[0].Velocity.y, Is.LessThan(0f), "отменённый подъём больше не подавляет гравитацию");
            Assert.That(first[1].Position.z, Is.GreaterThan(first[0].Position.z), "следующий тик следует новому намерению");
            Assert.That(math.distance(first[REPLAY_TICKS - 1].Position.xz, CornerFeet(body).xz), Is.GreaterThan(MIN_ADVANCE));
            AssertReplay(first, replay);
        }

        [Test]
        public void PlayerAtTheCorner_ReleasesTheOldStepAndReturnsToInput_WithRepeatableTicks()
        {
            PlaceCorner();
            MovementBody body = Body(MovementTestWorld.CHARACTER_RADIUS, CharacterRigConstants.SHAPE_HEIGHT, PLAYER_SPEED);
            MovementState[] first = RunPlayer(body);
            MovementState[] replay = RunPlayer(body);

            Assert.That(first[0].IsSteppingUp, Is.False);
            Assert.That(first[0].Velocity.y, Is.LessThan(0f));
            Assert.That(first[1].Direction, Is.EqualTo(new float3(0f, 0f, 1f)), "после отмены подъёма ввод снова управляет движением");
            Assert.That(first[1].Position.z, Is.GreaterThan(first[0].Position.z));
            Assert.That(first[REPLAY_TICKS - 1].Position.z - CornerFeet(body).z, Is.GreaterThan(MIN_ADVANCE));
            AssertReplay(first, replay);
        }

        private MovementState[] RunMob(MovementBody body)
        {
            GameEntity mob = _world.Game.CreateEntity();
            mob.isMob = true;
            mob.AddNetworkId(1u);
            mob.AddPosition(CornerFeet(body));
            mob.AddRotation(quaternion.identity);
            mob.AddVelocity(OldStep * body.Speed);
            mob.AddDirection(NewDirection);
            mob.AddMoveSpeed(body.Speed);
            mob.AddCapsuleShape(body.Radius, body.Height);
            mob.AddStepUp(body.StepHeight, body.StepSpeed);
            mob.AddSteppingUp(OldStep);
            MovementState[] states = new MovementState[REPLAY_TICKS];

            for (int index = 0; index < REPLAY_TICKS; index++)
            {
                _world.Game.ReplaceSimulationTick((int)START_TICK + index);
                _world.RunTicks(1);
                AssertIsFree(mob.position.Value, body);
                states[index] = new MovementState
                {
                    Position = mob.position.Value,
                    Velocity = mob.velocity.Value,
                    Direction = mob.direction.Value,
                    Rotation = mob.rotation.Value,
                    IsGrounded = mob.isGrounded,
                    StepUpDirection = mob.hasSteppingUp ? mob.steppingUp.Direction : float3.zero
                };
            }

            mob.Destroy();

            return states;
        }

        private MovementState[] RunPlayer(MovementBody body)
        {
            PlayerSimulationState state = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = CornerFeet(body),
                    Velocity = OldStep * body.Speed,
                    Rotation = quaternion.identity,
                    StepUpDirection = OldStep
                },
                Stamina = FULL_STAMINA
            };
            MovementState[] states = new MovementState[REPLAY_TICKS];

            for (int index = 0; index < REPLAY_TICKS; index++)
            {
                uint tick = START_TICK + (uint)index;
                InputCommand input = new InputCommand(tick, PlayerInput, 0f, 0f, false);
                state = PlayerSimulationStep.Execute(state, input, body, _world, _world.MovementSettings, new PlayerCombatContent(DodgeDefinition.Default));
                AssertIsFree(state.Movement.Position, body);
                states[index] = state.Movement;
            }

            return states;
        }

        private void PlaceCorner()
        {
            _world.PlaceWall(new int3(-4, 11, -1), new int3(4, 16, -1), BlockType.Stone);
            _world.PlaceBlock(new int3(-1, 11, 0), BlockType.Stone);
        }

        private void AssertIsFree(float3 feet, MovementBody body)
        {
            bool isBlocked = VoxelBox.IsBlocked(_world, feet, body.Radius, body.Height, out _, out _);

            Assert.That(isBlocked, Is.False, $"тело пересекло блок на {feet}");
        }

        private static void AssertReplay(MovementState[] first, MovementState[] replay)
        {
            for (int index = 0; index < first.Length; index++)
                Assert.That(replay[index], Is.EqualTo(first[index]), $"повтор отличается на тике {index}");
        }

        private static MovementBody Body(float radius, float height, float speed)
        {
            return new MovementBody
            {
                Radius = radius,
                Height = height,
                Speed = speed,
                JumpSpeed = JUMP_SPEED,
                StepHeight = STEP_HEIGHT,
                StepSpeed = STEP_SPEED
            };
        }

        private static float3 CornerFeet(MovementBody body)
        {
            // У игрока тот же зазор от стены; высота — настоящая форма из CharacterRigConstants, не тестовые 2 м.
            float z = CORNER_Z + body.Radius - WOLF_RADIUS;

            return new float3(body.Radius, FEET_HEIGHT, z);
        }
    }
}
