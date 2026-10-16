using _Project.Code.Server.Net;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Breath;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Object;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Server.Features.Players
{
    /// <summary>Создаёт и уничтожает игрока на сервере: сущность симуляции и её сетевой объект.</summary>
    /// <remarks>Объект спавнится с владельцем — иначе клиент не сможет присылать за него ввод.</remarks>
    public sealed class PlayerFactory
    {
        private const bool PVP_ENABLED_ON_SPAWN = false;

        private readonly GameContext _game;
        private readonly NetworkIdAllocator _networkIds;
        private readonly NetworkManager _network;
        private readonly NetworkObjectRegistry _objects;
        private readonly PlayerSettings _settings;
        private readonly IWorld _world;
        private readonly MovementSettings _movement;
        private readonly CombatCatalog _combatCatalog;
        private readonly AppearanceAuthority _appearance;
        private readonly SpawnPointFinder _spawnPoints;
        private readonly PlayerPrefabProvider _prefabs;
        private readonly PlayerTeamPicker _teams;

        public PlayerFactory(
            Contexts contexts,
            NetworkIdAllocator networkIds,
            NetworkManager network,
            NetworkObjectRegistry objects,
            WorldSeed seed,
            PlayerSettings settings,
            SpawnSettings spawn,
            IWorld world,
            MovementSettings movement,
            CombatCatalog combatCatalog,
            AppearanceAuthority appearance
        )
        {
            _game = contexts.game;
            _networkIds = networkIds;
            _network = network;
            _objects = objects;
            _settings = settings;
            _world = world;
            _movement = movement;
            _combatCatalog = combatCatalog;
            _appearance = appearance;
            _spawnPoints = new SpawnPointFinder(seed, spawn);
            _prefabs = new PlayerPrefabProvider(network);
            _teams = new PlayerTeamPicker(contexts);

            StartingAbilitiesValidator.Require(settings.StartingAbilities, combatCatalog.Definitions);
        }

        public void Create(NetworkConnection connection)
        {
            int clientId = connection.ClientId;
            uint networkId = _networkIds.Allocate();
            float3 spawnPosition = _spawnPoints.FindFor(clientId);
            AppearanceSet appearance = _appearance.AppearanceOf(clientId);
            byte teamId = _teams.FreeTeam();
            GameEntity entity = CreateEntity(networkId, clientId, spawnPosition, appearance, teamId);

            NetworkObject instance = Object.Instantiate(_prefabs.Prefab, spawnPosition, Quaternion.identity);
            PlayerNetworkBridge bridge = instance.GetComponent<PlayerNetworkBridge>();

            bridge.LinkEntity(entity, _game, _world, _movement, _combatCatalog);
            bridge.WriteAbilityLoadout(_settings.StartingAbilities);
            bridge.WriteBody(CreateBody());
            bridge.WriteAppearance(appearance);
            instance.GetComponent<EntityReplicator>().TrackServerEntity(entity);
            _objects.Register(networkId, instance.transform, bridge);
            _network.ServerManager.Spawn(instance, connection);
        }

        public void Destroy(int clientId)
        {
            GameEntity entity = _game.GetEntityWithOwnerConnectionId(clientId);

            if (entity == null)
                return;

            uint networkId = entity.networkId.Value;

            if (_objects.TryGet(networkId, out Transform objectTransform))
                _network.ServerManager.Despawn(objectTransform.gameObject);

            _objects.Unregister(networkId);
            entity.Destroy();
        }

        private MovementBody CreateBody()
        {
            return new MovementBody
            {
                Radius = _settings.CapsuleRadius,
                Height = _settings.CapsuleHeight,
                Speed = _settings.Speed,
                JumpSpeed = _settings.JumpSpeed,
                StepHeight = _settings.StepHeight,
                StepSpeed = _settings.StepSpeed
            };
        }

        private GameEntity CreateEntity(uint networkId, int clientId, float3 spawnPosition, AppearanceSet appearance, byte teamId)
        {
            GameEntity entity = _game.CreateEntity();

            entity.AddNetworkId(networkId);
            entity.AddOwnerConnectionId(clientId);
            entity.isPlayer = true;
            entity.AddAppearance(appearance);

            AddMovement(entity, spawnPosition);
            AddCombatAction(entity, teamId);
            AddHealth(entity, spawnPosition);
            AddStatsAndAbilities(entity);
            GiveSpawnProtection(entity);

            return entity;
        }

        /// <remarks>
        /// Движение игрока ведёт предсказание, а не системы, — без тега оно применилось бы дважды.
        /// Флаг земли выставит проверка опоры на первом тике.
        /// </remarks>
        private void AddMovement(GameEntity entity, float3 spawnPosition)
        {
            entity.AddPosition(spawnPosition);
            entity.AddRotation(quaternion.identity);
            entity.AddBodyYaw(0f);
            entity.AddVelocity(float3.zero);
            entity.AddDirection(float3.zero);
            entity.AddJumpSpeed(_settings.JumpSpeed);
            entity.AddCapsuleShape(_settings.CapsuleRadius, _settings.CapsuleHeight);
            entity.AddInput(default(InputCommand));
            entity.AddPendingImpulse(float3.zero);
            entity.AddClimb(default(ClimbState));
            entity.AddGlide(default(GlideState));
            entity.isPredictedMovement = true;
            entity.isGrounded = false;
        }

        /// <remarks>
        /// Команда у каждого своя: союзник — это совпадающий номер, и общая команда делала бы
        /// союзниками всех, кто вошёл в игру. Встать к другому игроку можно отладочной клавишей смены команды.
        /// </remarks>
        private void AddCombatAction(GameEntity entity, byte teamId)
        {
            float maxStamina = _combatCatalog.Definitions.Dodge.StaminaMax;

            entity.AddCombatModeUntilTick(0u);
            entity.AddEquippedWeaponId((ushort)CombatActionId.Katana);
            entity.AddCombatActionState(CombatActionStateMachine.Idle);
            entity.AddCombatInputBuffer(0u, PlayerInputButtons.None, 0f);
            entity.AddStamina(maxStamina);
            entity.AddStaminaRegenBlockedUntilTick(0u);
            entity.AddTeamId(teamId);
            entity.AddPvPEnabled(PVP_ENABLED_ON_SPAWN);
        }

        private void AddHealth(GameEntity entity, float3 spawnPosition)
        {
            HealthDefinition health = _combatCatalog.Definitions.Health;

            entity.AddHealth(health.MaxHealth, health.MaxHealth);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddRespawnAtTick(0u);
            entity.AddSpawnPosition(spawnPosition);
        }

        /// <remarks>После статов и статусов: защита появления — статус, и без набора ей некуда лечь.</remarks>
        private void GiveSpawnProtection(GameEntity entity)
        {
            uint currentTick = (uint)_game.simulationTick.Value;

            SpawnProtectionGiver.Give(entity, _combatCatalog.Definitions.Health, currentTick);
        }

        /// <remarks>
        /// Базовая скорость берётся из настроек игрока, а не из каталога: она едет по сети вместе
        /// с габаритами, и её же читает предсказание владельца.
        /// </remarks>
        private void AddStatsAndAbilities(GameEntity entity)
        {
            CombatCatalogData definitions = _combatCatalog.Definitions;
            AbilityLoadout loadout = _settings.StartingAbilities;
            CombatStatBuffer stats = CombatStatBuffer.FromDefinitions(definitions.Stats);
            stats.SetBaseIfPresent(CombatStatKind.MoveSpeed, _settings.Speed);
            stats.Resolve(default(CombatStatModifierBuffer));

            entity.AddCombatStats(stats);
            entity.AddCombatStatModifiers(default(CombatStatModifierBuffer));
            entity.AddCombatStatuses(default(CombatStatusBuffer));
            entity.AddMoveSpeed(stats.ValueOf(CombatStatKind.MoveSpeed));
            entity.AddSwimSpeedShare(stats.MultiplierOf(CombatStatKind.SwimSpeedShare));
            entity.AddBreath(BreathRules.MaxTicksOf(stats), 0u);
            entity.AddAbilityLoadout(loadout.FirstId, loadout.SecondId, loadout.ThirdId);
            entity.AddAbilityCooldowns(0u, 0u, 0u);
            entity.AddAbilityCharges(
                FullChargesOf(definitions, loadout.FirstId),
                FullChargesOf(definitions, loadout.SecondId),
                FullChargesOf(definitions, loadout.ThirdId)
            );
        }

        /// <summary>Пустой слот получает ноль зарядов и не запускается.</summary>
        private static byte FullChargesOf(CombatCatalogData definitions, ushort abilityId)
        {
            AbilityDefinition definition = definitions.AbilityById(abilityId);

            return definition == null ? (byte)0 : (byte)definition.MaxCharges;
        }
    }
}
