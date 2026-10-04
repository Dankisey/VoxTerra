using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Navigation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Собирает сущность существа: номер, тело, здоровье, команду, статы и состояние действия.</summary>
    /// <remarks>
    /// Только сущность — сетевой объект к ней приставляет серверная фабрика. Разделены они ради
    /// тестов: сборку можно проверить без сети. Состав обязан совпадать с тем, чего ждут группы
    /// систем, иначе существо молча выпадет из них: без вращения и капсулы его не запишет история
    /// лаг-компенсации и катана сквозь него пройдёт, без статусов на него не ляжет ни метка, ни
    /// замедление. Направление нулевое — существо стоит, пока его не поведёт поведение.
    /// </remarks>
    public sealed class MobEntityFactory
    {
        private readonly GameContext _game;
        private readonly NetworkIdAllocator _networkIds;
        private readonly CombatCatalog _catalog;

        public MobEntityFactory(Contexts contexts, NetworkIdAllocator networkIds, CombatCatalog catalog)
        {
            _game = contexts.game;
            _networkIds = networkIds;
            _catalog = catalog;
        }

        /// <param name="feet">Ступни на поверхности появления; полёт добавляет высоту вида.</param>
        /// <param name="yaw">Курс корпуса в радианах.</param>
        /// <param name="packId">Номер стаи; ноль — существо само по себе.</param>
        public GameEntity Create(MobSpeciesDefinition species, float3 feet, float yaw, uint packId)
        {
            float3 spawnFeet = feet;

            if (species.IsFlying)
                spawnFeet.y += species.HoverHeight;

            GameEntity entity = _game.CreateEntity();

            entity.AddNetworkId(_networkIds.Allocate());
            entity.isMob = true;
            entity.AddMobSpeciesId(species.Id);
            entity.AddMobHome(spawnFeet);
            entity.AddMobPackId(packId);

            AddBody(entity, species, spawnFeet, yaw);
            AddCombat(entity, species);
            AddStats(entity, species);

            return entity;
        }

        private static void AddBody(GameEntity entity, MobSpeciesDefinition species, float3 feet, float yaw)
        {
            entity.AddPosition(feet);
            entity.AddRotation(quaternion.RotateY(yaw));
            entity.AddBodyYaw(yaw);
            entity.AddVelocity(float3.zero);
            entity.AddDirection(float3.zero);
            entity.AddCapsuleShape(species.Radius, species.Height);
            entity.AddStepUp(species.StepHeight, species.StepSpeed);

            if (species.CanJump)
                entity.AddJumpSpeed(species.JumpSpeed);

            entity.isSwimmer = species.CanSwim;
            entity.isGrounded = false;

            // Без настроек пути существо не ищет дорогу; у настоящих видов их требует валидатор.
            if (species.PathSettings != null)
                entity.AddPathAgent(species.ToPathAgent());

            if (species.IsFlying)
                entity.AddFlight(feet.y, species.VerticalSpeed, species.VerticalAcceleration);
        }

        /// <remarks>Все существа в одной команде: союзники друг другу и враги каждому игроку.</remarks>
        private static void AddCombat(GameEntity entity, MobSpeciesDefinition species)
        {
            entity.AddHealth(species.MaxHealth, species.MaxHealth);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddTeamId(CombatTeams.CREATURES);
            entity.AddCombatActionState(CombatActionStateMachine.Idle);
        }

        /// <remarks>Скорость ложится в базу статов: владелец числа — статы, как у игрока.</remarks>
        private void AddStats(GameEntity entity, MobSpeciesDefinition species)
        {
            CombatStatBuffer stats = CombatStatBuffer.FromDefinitions(_catalog.Definitions.Stats);
            stats.SetBase(CombatStatKind.MoveSpeed, species.MoveSpeed);
            stats.Resolve(default(CombatStatModifierBuffer));

            entity.AddCombatStats(stats);
            entity.AddCombatStatModifiers(default(CombatStatModifierBuffer));
            entity.AddCombatStatuses(default(CombatStatusBuffer));
            entity.AddMoveSpeed(stats.ValueOf(CombatStatKind.MoveSpeed));
            entity.AddSwimSpeedShare(stats.MultiplierOf(CombatStatKind.SwimSpeedShare));
        }
    }
}
