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
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using FishNet.Connection;
using FishNet.Managing;
using Unity.Mathematics;

namespace _Project.Code.Server.Features.Players
{
    public sealed class PlayerFactory
    {
        private const bool PVP_ENABLED_ON_SPAWN = false;

        private readonly GameContext _game;
        private readonly NetworkIdAllocator _networkIds;
        private readonly NetworkObjectSpawner _spawner;
        private readonly PlayerSettings _settings;
        private readonly IWorld _world;
        private readonly MovementSettings _movement;
        private readonly CombatCatalog _combatCatalog;
        private readonly AppearanceAuthority _appearance;
        private readonly SpawnPointFinder _spawnPoints;
        private readonly PlayerPrefabProvider _prefabs;
        private readonly PlayerTeamPicker _teams;
        private readonly PlayerStartingStateWriter _startingState;
        private readonly AbilityRules _abilityRules;
        private readonly BreathRules _breathRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly SpawnablePrefabFinder _spawnablePrefabFinder;
        private readonly SpawnProtectionGiver _spawnProtectionGiver;
        private readonly StartingAbilitiesValidator _startingAbilitiesValidator;
        private readonly MovementStep _movementStep;

        public PlayerFactory(
            Contexts contexts,
            NetworkIdAllocator networkIds,
            NetworkManager network,
            NetworkObjectSpawner spawner,
            WorldSeed seed,
            PlayerSettings settings,
            SpawnSettings spawn,
            IWorld world,
            MovementSettings movement,
            CombatCatalog combatCatalog,
            AppearanceAuthority appearance,
            AbilityRules abilityRulesDependency,
            BreathRules breathRulesDependency,
            CombatActionStateMachine combatActionStateMachineDependency,
            SpawnablePrefabFinder spawnablePrefabFinderDependency,
            SpawnProtectionGiver spawnProtectionGiverDependency,
            StartingAbilitiesValidator startingAbilitiesValidatorDependency,
            MovementStep movementStepDependency
        )
        {
            _movementStep = movementStepDependency;
            _abilityRules = abilityRulesDependency;
            _breathRules = breathRulesDependency;
            _combatActionStateMachine = combatActionStateMachineDependency;
            _spawnablePrefabFinder = spawnablePrefabFinderDependency;
            _spawnProtectionGiver = spawnProtectionGiverDependency;
            _startingAbilitiesValidator = startingAbilitiesValidatorDependency;
            _game = contexts.game;
            _networkIds = networkIds;
            _spawner = spawner;
            _settings = settings;
            _world = world;
            _movement = movement;
            _combatCatalog = combatCatalog;
            _appearance = appearance;
            _spawnPoints = new SpawnPointFinder(seed, spawn);
            _prefabs = new PlayerPrefabProvider(network, spawnablePrefabFinderDependency: _spawnablePrefabFinder);
            _teams = new PlayerTeamPicker(contexts);
            _startingState = new PlayerStartingStateWriter(combatCatalog.Definitions,
                abilityRulesDependency: _abilityRules,
                combatActionStateMachineDependency: _combatActionStateMachine,
                movementStep: _movementStep
            );
            _startingAbilitiesValidator.Require(settings.StartingAbilities, combatCatalog.Definitions);
        }

        public void Create(NetworkConnection connection)
        {
            int clientId = connection.ClientId;
            uint networkId = _networkIds.Allocate();
            float3 spawnPosition = _spawnPoints.FindFor(clientId);
            AppearanceSet appearance = _appearance.AppearanceOf(clientId);
            byte teamId = _teams.FreeTeam();
            GameEntity entity = CreateEntity(networkId, clientId, spawnPosition, appearance, teamId);

            _spawner.Spawn<PlayerNetworkBridge>(
                entity,
                _prefabs.Prefab,
                connection,
                bridge => PrepareBridge(bridge, entity)
            );
        }

        public void Destroy(int clientId)
        {
            GameEntity entity = _game.GetEntityWithOwnerConnectionId(clientId);

            if (entity == null)
                return;

            _spawner.Despawn(entity);
        }

        private void PrepareBridge(PlayerNetworkBridge bridge, GameEntity entity)
        {
            bridge.LinkEntity(entity, _game, _world, _movement, _combatCatalog);
        }

        private GameEntity CreateEntity(uint networkId, int clientId, float3 spawnPosition, AppearanceSet appearance, byte teamId)
        {
            GameEntity entity = _game.CreateEntity();

            entity.AddNetworkId(networkId);
            entity.AddOwnerConnectionId(clientId);
            entity.isPlayer = true;
            entity.AddAppearance(appearance);
            entity.AddTeamId(teamId);
            entity.AddPvPEnabled(PVP_ENABLED_ON_SPAWN);

            AddBody(entity);
            AddStatsAndAbilities(entity);
            _startingState.Write(entity, spawnPosition, quaternion.identity);
            GiveSpawnProtection(entity);

            return entity;
        }

        private void AddBody(GameEntity entity)
        {
            entity.AddCapsuleShape(_settings.CapsuleRadius, _settings.CapsuleHeight);
            entity.AddStepUp(_settings.StepHeight, _settings.StepSpeed);
            entity.AddJumpSpeed(_settings.JumpSpeed);
            entity.AddLook(float2.zero);
        }

        private void AddStatsAndAbilities(GameEntity entity)
        {
            AbilityLoadout loadout = _settings.StartingAbilities;
            CombatStatBuffer stats = new CombatStatBuffer(_combatCatalog.Definitions.Stats);
            stats.SetBaseIfPresent(CombatStatKind.MoveSpeed, _settings.Speed);
            stats.Resolve(default(CombatStatModifierBuffer));

            entity.AddCombatStats(stats);
            entity.AddCombatStatModifiers(default(CombatStatModifierBuffer));
            entity.AddBreath(_breathRules.MaxTicksOf(stats), 0u);
            entity.AddAbilityLoadout(loadout.FirstId, loadout.SecondId, loadout.ThirdId);
        }

        // Spawn protection needs initialized stats and status buffers.
        private void GiveSpawnProtection(GameEntity entity)
        {
            uint currentTick = (uint)_game.simulationTick.Value;
            _spawnProtectionGiver.Give(entity, _combatCatalog.Definitions.Health, currentTick);
        }
    }
}
