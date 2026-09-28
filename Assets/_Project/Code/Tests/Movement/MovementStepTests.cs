using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Movement
{
    /// <summary>
    /// Шаг движения одной сущности обязан давать то же, что и конвейер систем.
    /// </summary>
    /// <remarks>
    /// Это главная страховка предсказания. Сервер двигает персонажа системами, клиент
    /// переигрывает те же тики вызовом <see cref="MovementStep.Execute"/>, и любое расхождение
    /// между двумя дорогами превращается в постоянную коррекцию — снаружи она выглядит как
    /// дёрганье персонажа назад. Здесь обе дороги гоняются по одному и тому же миру
    /// с одним и тем же вводом и сверяются по числам.
    ///
    /// Расталкивание капсул в сверку не входит и входить не может: оно многосущностное,
    /// и в предсказании его нет намеренно. Поэтому персонаж в тестах один.
    /// </remarks>
    [TestFixture]
    public sealed class MovementStepTests
    {
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;

        /// <summary>Допуск нулевой: обе дороги считают одни и те же строки на одной машине.</summary>
        private const float TOLERANCE = 0f;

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

        [Test]
        public void Step_Walking_MatchesTheSystems()
        {
            AssertMatchesSystems(new float2(1f, 0.5f), isJumpRequested: false, ticks: SimulationTime.TICK_RATE);
        }

        [Test]
        public void Step_JumpingAndLanding_MatchesTheSystems()
        {
            AssertMatchesSystems(new float2(0f, 1f), isJumpRequested: true, ticks: SimulationTime.TICK_RATE * 2);
        }

        [Test]
        public void Step_RunningIntoWall_MatchesTheSystems()
        {
            int wallBottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;

            _world.PlaceWall(
                new int3(3, wallBottom, -3),
                new int3(3, wallBottom + 1, 3),
                _Project.Code.Shared.World.BlockType.Stone
            );

            AssertMatchesSystems(new float2(1f, 0f), isJumpRequested: false, ticks: SimulationTime.TICK_RATE);
        }

        /// <summary>
        /// Гоняет один и тот же ввод по системам и по шагу движения и сверяет состояние
        /// после каждого тика.
        /// </summary>
        /// <remarks>
        /// Сверка идёт каждый тик, а не только в конце: разойдясь на одном тике, дороги
        /// дальше расходятся всё сильнее, и по конечной позиции уже не понять, где именно
        /// это началось.
        /// </remarks>
        private void AssertMatchesSystems(float2 moveAxis, bool isJumpRequested, int ticks)
        {
            float3 start = MovementTestWorld.GroundPosition(0.5f, 0.5f);

            GameEntity character = _world.CreateCharacter(start, SPEED, JUMP_SPEED, isGrounded: true);
            _world.SetInput(character, moveAxis, isJumpRequested);

            MovementState predicted = new MovementState
            {
                Position = start,
                Velocity = float3.zero,
                Direction = float3.zero,
                Rotation = quaternion.identity,
                IsGrounded = true,
                IsJumpRequested = false
            };

            MovementBody body = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };

            InputCommand input = new InputCommand(0, moveAxis, 0f, 0f, isJumpRequested);

            for (int tick = 0; tick < ticks; tick++)
            {
                _world.RunTicks(1);
                predicted = MovementStep.Execute(predicted, input, body, _world, _world.MovementSettings);

                AssertSame(character, predicted, tick);
            }
        }

        private static void AssertSame(GameEntity character, MovementState predicted, int tick)
        {
            string where = "Тик " + tick;

            Assert.That(character.position.Value.x, Is.EqualTo(predicted.Position.x).Within(TOLERANCE), where);
            Assert.That(character.position.Value.y, Is.EqualTo(predicted.Position.y).Within(TOLERANCE), where);
            Assert.That(character.position.Value.z, Is.EqualTo(predicted.Position.z).Within(TOLERANCE), where);

            Assert.That(character.velocity.Value.x, Is.EqualTo(predicted.Velocity.x).Within(TOLERANCE), where);
            Assert.That(character.velocity.Value.y, Is.EqualTo(predicted.Velocity.y).Within(TOLERANCE), where);
            Assert.That(character.velocity.Value.z, Is.EqualTo(predicted.Velocity.z).Within(TOLERANCE), where);

            Assert.That(character.isGrounded, Is.EqualTo(predicted.IsGrounded), where);
        }
    }
}
