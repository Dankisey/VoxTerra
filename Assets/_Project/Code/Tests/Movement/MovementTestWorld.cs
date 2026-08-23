using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Net;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Tests.Movement
{
    /// <summary>
    /// Минимальная симуляция движения для тестов: контекст, конвейер систем и один тик.
    /// </summary>
    /// <remarks>
    /// Ни сцены, ни игрока, ни Unity-объектов здесь нет, и это главная выгода от того,
    /// что вся логика живёт в системах: тест создаёт контекст, кладёт данные, прогоняет
    /// тики и смотрит на числа. Такой тест идёт доли секунды и остаётся единственной
    /// реальной страховкой от расхождений, когда в вехе M5 клиент начнёт переигрывать тики.
    ///
    /// Порядок систем повторяет MovementFeature. Меняешь порядок там — меняй и здесь,
    /// иначе тесты перестанут проверять то, что реально выполняется в игре.
    /// </remarks>
    public sealed class MovementTestWorld
    {
        public const float CHARACTER_RADIUS = 0.5f;
        public const float CHARACTER_HEIGHT = 2f;

        private readonly Systems _systems;

        private uint _nextNetworkId = 1;

        public MovementTestWorld()
        {
            Contexts = new Contexts();

            _systems = new Systems();
            _systems.Add(new ApplyInputToMovementSystem(Contexts));
            _systems.Add(new ApplyMoveDirectionSystem(Contexts));
            _systems.Add(new ApplyJumpSystem(Contexts));
            _systems.Add(new ApplyGravitySystem(Contexts));
            _systems.Add(new MovePositionSystem(Contexts));
            _systems.Add(new ResolveGroundCollisionSystem(Contexts));
            _systems.Add(new ResolveCapsuleOverlapsSystem(Contexts));
            _systems.Add(new MarkGroundedSystem(Contexts));
            _systems.Add(new RotateTowardsMoveDirectionSystem(Contexts));
            _systems.Add(new CleanupJumpRequestSystem(Contexts));
            _systems.Initialize();
        }

        public Contexts Contexts { get; }

        public GameContext Game => Contexts.game;

        public GameEntity CreateCharacter(float3 position, float speed, float jumpSpeed, bool isGrounded)
        {
            GameEntity entity = Game.CreateEntity();

            entity.AddNetworkId(_nextNetworkId);
            _nextNetworkId++;

            entity.AddPosition(position);
            entity.AddRotation(quaternion.identity);
            entity.AddVelocity(float3.zero);
            entity.AddDirection(float3.zero);
            entity.AddSpeed(speed);
            entity.AddJumpSpeed(jumpSpeed);
            entity.AddCapsuleShape(CHARACTER_RADIUS, CHARACTER_HEIGHT);
            entity.AddInput(default(InputCommand));
            entity.isGrounded = isGrounded;

            return entity;
        }

        public void SetInput(GameEntity entity, float2 moveAxis, bool isJumpRequested, float yaw = 0f)
        {
            entity.ReplaceInput(new InputCommand(0, moveAxis, yaw, isJumpRequested));
        }

        public void RunTicks(int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                _systems.Execute();
                _systems.Cleanup();
            }
        }
    }
}
