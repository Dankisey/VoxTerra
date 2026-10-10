using _Project.Code.Shared.AI;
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
    /// Дом ставится только лагерному: лагерный моб или бродячий — условие спавна (<see cref="MobSpawn"/>).
    /// </remarks>
    public sealed class MobEntityFactory
    {
        private readonly GameContext _game;
        private readonly NetworkIdAllocator _networkIds;
        private readonly CombatCatalog _catalog;
        private readonly MobSettings _settings;

        public MobEntityFactory(Contexts contexts, NetworkIdAllocator networkIds, CombatCatalog catalog, MobSettings settings)
        {
            _game = contexts.game;
            _networkIds = networkIds;
            _catalog = catalog;
            _settings = settings;
        }

        public GameEntity Create(MobSpeciesDefinition species, MobSpawn spawn)
        {
            float3 spawnFeet = spawn.Feet;

            if (species.IsFlying)
                spawnFeet.y += species.HoverHeight;

            GameEntity entity = _game.CreateEntity();

            entity.AddNetworkId(_networkIds.Allocate());
            entity.isMob = true;
            entity.AddMobSpeciesId(species.Id);
            entity.AddMobFaction(species.Faction, _settings.FriendlyMaskOf(species.Faction), _settings.HostileMaskOf(species.Faction));
            entity.AddMobPackId(spawn.PackId);

            if (spawn.HasHome)
                entity.AddMobHome(spawnFeet);

            AddBody(entity, species, spawnFeet, spawn.Yaw);
            AddCombat(entity, species);
            AddStats(entity, species);
            AddBehaviourIfAny(entity, species);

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
            if (species.PersonalSpaceRadius > 0f)
                entity.AddPersonalSpace(species.PersonalSpaceRadius);

            entity.AddBodyHitbox(species.Hitbox);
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

        /// <remarks>Отношения задаёт MobFaction; TeamId существа сохраняется отдельно от команд игроков.</remarks>
        private static void AddCombat(GameEntity entity, MobSpeciesDefinition species)
        {
            entity.AddHealth(species.MaxHealth, species.MaxHealth);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddTeamId(CombatTeams.CREATURES);
            entity.AddCombatActionState(CombatActionStateMachine.Idle);
        }

        /// <remarks>Без поведения существо стоит; у настоящих видов его требует валидатор.</remarks>
        private static void AddBehaviourIfAny(GameEntity entity, MobSpeciesDefinition species)
        {
            if (species.Behaviour == null)
                return;

            entity.AddMobBehaviourState(MobBrain.NOT_STARTED, 0u, 0u);
            entity.AddMobSteering(0f, 0, 0u, 0u, entity.position.Value, 0u);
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
