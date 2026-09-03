using System;
using _Project.Code.Server.Net;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Object;
using FishNet.Object;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Server.Features.Players
{
    /// <summary>
    /// Создаёт и уничтожает игроков на сервере: сущность симуляции и её сетевой объект.
    /// </summary>
    /// <remarks>
    /// Фабрика отвечает за то, чтобы состав компонентов совпадал с тем, чего ждут группы
    /// систем: сущность без нужного компонента просто не попадёт в группу, и никакой ошибки
    /// при этом не будет.
    ///
    /// Сетевой объект создаётся здесь же и обязательно спавнится с указанием соединения —
    /// без владельца клиент не сможет прислать за него ввод.
    ///
    /// Префаб берётся из коллекции сетевых префабов FishNet, а не через Addressables.
    /// Это не вкусовщина: в билде обе ссылки дают <b>разные копии</b> одного ассета, и объект,
    /// созданный из копии Addressables, для FishNet чужой — у него нет ни идентификатора
    /// префаба, ни инициализации, и спавн ломается. В редакторе обе ссылки ведут на один
    /// и тот же ассет, поэтому ошибка проявляется только в собранной игре.
    /// </remarks>
    public sealed class PlayerFactory
    {
        private readonly GameContext _game;
        private readonly NetworkIdAllocator _networkIds;
        private readonly NetworkManager _network;
        private readonly NetworkObjectRegistry _objects;
        private readonly WorldSeed _seed;
        private readonly PlayerSettings _settings;
        private readonly SpawnSettings _spawn;
        private readonly IWorld _world;
        private readonly MovementSettings _movement;
        private readonly CombatCatalog _combatCatalog;
        private readonly AppearanceAuthority _appearance;

        private NetworkObject _prefab;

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
            AppearanceAuthority appearance)
        {
            _game = contexts.game;
            _networkIds = networkIds;
            _network = network;
            _objects = objects;
            _seed = seed;
            _settings = settings;
            _spawn = spawn;
            _world = world;
            _movement = movement;
            _combatCatalog = combatCatalog;
            _appearance = appearance;

            ValidateStartingAbilities();
        }

        /// <summary>
        /// Проверяет, что стартовый набор из конфига вообще существует в каталоге.
        /// </summary>
        /// <remarks>
        /// Номер способности в конфиге — тихая связь: опечатка не ломает ни компиляцию,
        /// ни загрузку, а на экране выглядит как способность, которая просто не запускается.
        /// Ответ тот же, что у <c>CombatContentBroadcaster</c> на невалидный каталог: сервер
        /// с испорченным контентом не поднимается вовсе.
        ///
        /// Ноль при этом законен и означает пустой слот: способности будут открываться
        /// постепенно, и пустой стартовый набор — нормальное состояние.
        /// </remarks>
        private void ValidateStartingAbilities()
        {
            AbilityLoadout loadout = _settings.StartingAbilities;

            RequireAbility(loadout.FirstId, 1);
            RequireAbility(loadout.SecondId, 2);
            RequireAbility(loadout.ThirdId, 3);
        }

        private void RequireAbility(ushort abilityId, int slot)
        {
            if (abilityId == 0 || _combatCatalog.Definitions.AbilityById(abilityId) != null)
                return;

            throw new InvalidOperationException(
                "PlayerSettings: в слоте " + slot + " стоит способность " + abilityId + ", которой нет в CombatCatalog.");
        }

        public void Create(NetworkConnection connection)
        {
            uint networkId = _networkIds.Allocate();
            float3 spawnPosition = SpawnPositionOf(connection.ClientId);
            AppearanceSet appearance = _appearance.AppearanceOf(connection.ClientId);
            GameEntity entity = CreateEntity(networkId, connection.ClientId, spawnPosition, appearance);

            NetworkObject instance = UnityEngine.Object.Instantiate(PlayerPrefab(), spawnPosition, Quaternion.identity);

            PlayerNetworkBridge bridge = instance.GetComponent<PlayerNetworkBridge>();

            bridge.LinkEntity(entity, _world, _movement, _combatCatalog);
            bridge.WriteNetworkId(networkId);
            bridge.WriteAbilityLoadout(_settings.StartingAbilities);
            bridge.WriteBody(BodyOf());
            bridge.WriteAppearance(appearance);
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

        private NetworkObject PlayerPrefab()
        {
            if (_prefab != null)
                return _prefab;

            PrefabObjects prefabs = _network.SpawnablePrefabs;

            for (int i = 0; i < prefabs.GetObjectCount(); i++)
            {
                NetworkObject candidate = prefabs.GetObject(true, i);

                if (candidate == null || candidate.GetComponent<PlayerNetworkBridge>() == null)
                    continue;

                _prefab = candidate;

                return _prefab;
            }

            throw new InvalidOperationException(
                $"В коллекции сетевых префабов FishNet нет префаба с компонентом {nameof(PlayerNetworkBridge)}.");
        }

        /// <summary>
        /// Точка появления: ступни ровно на поверхности рельефа, а не в воздухе над ним.
        /// </summary>
        /// <remarks>
        /// Чанк ради этого не генерируется: высота поверхности — чистая функция от координаты
        /// и сида, считается за микросекунды и не требует ни хранилища, ни задания. Ровно
        /// ради этого она и сделана публичной статической.
        ///
        /// Если под точкой вода, точка сдвигается по спирали, пока не найдётся суша. Не нашлась
        /// за отведённое число проб — появляемся на уровне моря: игрок выйдет на берег сам,
        /// и это лучше, чем зависший старт.
        /// </remarks>
        private float3 SpawnPositionOf(int clientId)
        {
            float2 origin = new float2(clientId * _spawn.SpacingBetweenPlayers, 0f);

            for (int step = 0; step < _spawn.SearchSteps; step++)
            {
                float2 column = origin + SpiralOffsetOf(step) * _spawn.SearchStepDistance;
                int surfaceHeight = TerrainShape.SurfaceHeight(column, _seed.Value, _seed.Terrain);

                if (surfaceHeight > _seed.Terrain.SeaLevel)
                    return new float3(column.x, surfaceHeight + 1, column.y);
            }

            return new float3(origin.x, _seed.Terrain.SeaLevel + 1, origin.y);
        }

        /// <summary>Смещение шага квадратной спирали: шаг 0 — центр, дальше кольцами наружу.</summary>
        private static float2 SpiralOffsetOf(int step)
        {
            int x = 0;
            int z = 0;
            int stepX = 0;
            int stepZ = -1;

            for (int i = 0; i < step; i++)
            {
                bool isCorner = x == z || (x < 0 && x == -z) || (x > 0 && x == 1 - z);

                if (isCorner)
                {
                    int turned = stepX;
                    stepX = -stepZ;
                    stepZ = turned;
                }

                x += stepX;
                z += stepZ;
            }

            return new float2(x, z);
        }

        /// <summary>Габариты и подвижность в том виде, в котором они едут к клиенту.</summary>
        private MovementBody BodyOf()
        {
            return new MovementBody
            {
                Radius = _settings.CapsuleRadius,
                Height = _settings.CapsuleHeight,
                Speed = _settings.Speed,
                JumpSpeed = _settings.JumpSpeed
            };
        }

        private GameEntity CreateEntity(uint networkId, int clientId, float3 spawnPosition, AppearanceSet appearance)
        {
            GameEntity entity = _game.CreateEntity();

            entity.AddNetworkId(networkId);
            entity.AddOwnerConnectionId(clientId);
            entity.isPlayer = true;

            entity.AddPosition(spawnPosition);
            entity.AddRotation(quaternion.identity);
            entity.AddBodyYaw(0f);
            entity.AddVelocity(float3.zero);
            entity.AddDirection(float3.zero);
            entity.AddJumpSpeed(_settings.JumpSpeed);
            entity.AddCapsuleShape(_settings.CapsuleRadius, _settings.CapsuleHeight);
            entity.AddInput(default(InputCommand));
            entity.AddAppearance(appearance);
            entity.AddCombatModeUntilTick(0u);
            entity.AddEquippedWeaponId((ushort)CombatActionId.Katana);
            entity.AddCombatActionState((ushort)CombatActionId.None, (byte)CombatActionPhase.Neutral, 0u, 0u, 0u, 0u, 0, 0f, 0u, 0);
            entity.AddCombatInputBuffer(0u, PlayerInputButtons.None, 0f);
            entity.AddStamina(_combatCatalog.Definitions.Dodge.StaminaMax);
            entity.AddStaminaRegenBlockedUntilTick(0u);
            entity.AddDodgeIFramesUntilTick(0u);
            entity.AddHealth(_combatCatalog.Definitions.Health.MaxHealth, _combatCatalog.Definitions.Health.MaxHealth);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddRespawnAtTick(0u);
            entity.AddSpawnProtectionUntilTick((uint)_game.simulationTick.Value + (uint)_combatCatalog.Definitions.Health.SpawnProtectionTicks);
            entity.AddSpawnPosition(spawnPosition);
            entity.AddTeamId(0);
            entity.AddPvPEnabled(false);
            AddCombatState(entity);

            // Движение игрока ведёт предсказание, а не системы: тег заставляет их пропустить
            // эту сущность, иначе движение применится дважды за тик.
            entity.isPredictedMovement = true;

            // Флаг земли выставит система проверки опоры на первом же тике: она смотрит
            // на воксели под ногами, а фабрика в эту проверку лезть не должна.
            entity.isGrounded = false;

            return entity;
        }

        /// <summary>
        /// Заводит статы, статусы и способности из общего боевого каталога.
        /// </summary>
        /// <remarks>
        /// Базовая скорость приезжает из настроек игрока, а не из каталога: по сети она едет
        /// вместе с габаритами и её же читает предсказание владельца. Каталог задаёт только
        /// идентификатор стата, его вид и запасное значение.
        /// </remarks>
        /// <summary>Полный запас зарядов слота. Пустой слот получает ноль и не запускается.</summary>
        private static byte FullChargesOf(CombatCatalogData definitions, ushort abilityId)
        {
            AbilityDefinition definition = definitions.AbilityById(abilityId);

            return definition == null ? (byte)0 : (byte)definition.MaxCharges;
        }

        private void AddCombatState(GameEntity entity)
        {
            CombatCatalogData definitions = _combatCatalog.Definitions;
            CombatStatBuffer stats = CombatStatBuffer.FromDefinitions(definitions.Stats);
            stats.SetBase(CombatStatKind.MoveSpeed, _settings.Speed);
            stats.Resolve(default(CombatStatModifierBuffer));

            AbilityLoadout loadout = _settings.StartingAbilities;

            entity.AddCombatStats(stats);
            entity.AddCombatStatModifiers(default(CombatStatModifierBuffer));
            entity.AddCombatStatuses(default(CombatStatusBuffer));
            entity.AddMoveSpeed(stats.ValueOf(CombatStatKind.MoveSpeed));
            entity.AddPendingImpulse(float3.zero);
            entity.AddAbilityLoadout(loadout.FirstId, loadout.SecondId, loadout.ThirdId);
            entity.AddAbilityCooldowns(0u, 0u, 0u);
            entity.AddAbilityCharges(
                FullChargesOf(definitions, loadout.FirstId),
                FullChargesOf(definitions, loadout.SecondId),
                FullChargesOf(definitions, loadout.ThirdId));
        }
    }
}
