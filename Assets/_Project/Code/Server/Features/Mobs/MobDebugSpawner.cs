using _Project.Code.Server.Features.Players;
using _Project.Code.Shared.AI;
using System;
using System.Collections.Generic;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using Unity.Mathematics;
using Zenject;

namespace _Project.Code.Server.Features.Mobs
{
    /// <summary>Ставит существо или стаю в нескольких метрах перед игроком по его отладочному запросу.</summary>
    /// <remarks>
    /// Нужен, чтобы проверить отдельный тип моба вне естественного лагеря. Дом — место появления каждого.
    /// </remarks>
    public sealed class MobDebugSpawner : IInitializable, IDisposable
    {
        private const float LEVEL_PITCH = 0f;
        private const int PACK_COLUMNS = 4;
        private const int PACK_ROWS = 3;
        private const float PACK_SPACING = 2f;
        private const float CENTER_SHARE = 0.5f;

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly MobFactory _mobs;
        private readonly MobSettings _settings;
        private readonly SpawnPointFinder _surface;
        private readonly IWorld _world;

        public MobDebugSpawner(
            NetworkManager network,
            Contexts contexts,
            MobFactory mobs,
            MobSettings settings,
            WorldSeed seed,
            SpawnSettings spawn,
            IWorld world
        )
        {
            _network = network;
            _game = contexts.game;
            _mobs = mobs;
            _settings = settings;
            _surface = new SpawnPointFinder(seed, spawn);
            _world = world;
        }

        public void Initialize()
        {
            _network.ServerManager.RegisterBroadcast<MobDebugRequestMessage>(OnRequested);
        }

        public void Dispose()
        {
            _network.ServerManager.UnregisterBroadcast<MobDebugRequestMessage>(OnRequested);
        }

        private void OnRequested(NetworkConnection connection, MobDebugRequestMessage message, Channel channel)
        {
            GameEntity player = _game.GetEntityWithOwnerConnectionId(connection.ClientId);
            IReadOnlyList<MobSpeciesDefinition> species = _settings.Species;
            bool canSpawn = LivingEntityFinder.IsLiving(player) && player.hasPosition && species.Count > 0;

            if (canSpawn == false)
                return;

            if (message.Request == MobDebugRequest.SpawnLargeInFront)
            {
                SpawnFirstDebugOnlyInFrontOf(player);

                return;
            }

            bool needsPack = message.Request == MobDebugRequest.SpawnPackInFront
                || message.Request == MobDebugRequest.SpawnFlyingPackInFront
                || message.Request == MobDebugRequest.SpawnRangedPackInFront;
            bool needsRanged = message.Request == MobDebugRequest.SpawnRangedInFront || message.Request == MobDebugRequest.SpawnRangedPackInFront;
            bool isKnownRequest = needsPack || needsRanged || message.Request == MobDebugRequest.SpawnInFront || message.Request == MobDebugRequest.SpawnFlyingInFront;

            if (isKnownRequest == false)
                return;

            bool needsFlight = message.Request == MobDebugRequest.SpawnFlyingInFront || message.Request == MobDebugRequest.SpawnFlyingPackInFront;

            foreach (MobSpeciesDefinition candidate in species)
            {
                bool isWantedSpecies = candidate != null && candidate.IsFlying == needsFlight && HasRangedAttack(candidate) == needsRanged;

                if (isWantedSpecies == false)
                    continue;

                if (needsPack)
                    SpawnPackInFrontOf(player, candidate);
                else
                    SpawnInFrontOf(player, candidate);

                return;
            }
        }

        private void SpawnFirstDebugOnlyInFrontOf(GameEntity player)
        {
            foreach (MobSpeciesDefinition candidate in _settings.DebugOnlySpecies)
            {
                if (candidate == null)
                    continue;

                SpawnInFrontOf(player, candidate);

                return;
            }
        }

        private static bool HasRangedAttack(MobSpeciesDefinition species)
        {
            if (species.Behaviour == null)
                return false;

            foreach (MobStateData state in species.Behaviour.States)
            {
                if (state.Activity is RangedAttackActivityData)
                    return true;
            }

            return false;
        }

        private void SpawnInFrontOf(GameEntity player, MobSpeciesDefinition species)
        {
            float yaw = player.hasInput ? player.input.Value.Yaw : 0f;
            float3 forward = LookDirection.Of(yaw, LEVEL_PITCH);
            float3 spot = player.position.Value + forward * _settings.DebugSpawnDistance;
            float yawTowardsPlayer = yaw + math.PI;

            TryCreateAt(species, spot, yawTowardsPlayer);
        }

        private void SpawnPackInFrontOf(GameEntity player, MobSpeciesDefinition species)
        {
            float yaw = player.hasInput ? player.input.Value.Yaw : 0f;
            float3 forward = LookDirection.Of(yaw, LEVEL_PITCH);
            float3 right = new float3(forward.z, 0f, -forward.x);
            float halfWidth = (PACK_COLUMNS - 1) * PACK_SPACING * CENTER_SHARE;
            float3 first = player.position.Value + forward * _settings.DebugSpawnDistance - right * halfWidth;
            float yawTowardsPlayer = yaw + math.PI;

            for (int row = 0; row < PACK_ROWS; row++)
            {
                for (int column = 0; column < PACK_COLUMNS; column++)
                {
                    float3 spot = first + forward * (row * PACK_SPACING) + right * (column * PACK_SPACING);
                    TryCreateAt(species, spot, yawTowardsPlayer);
                }
            }
        }

        private bool TryCreateAt(MobSpeciesDefinition species, float3 spot, float yaw)
        {
            float3 feet = _surface.FeetOnSurfaceAt(spot.xz);
            MovementBody body = new() { Radius = species.Radius, Height = species.Height };

            if (GroundSpawnPlacement.TryAt(_world, feet, body, out float3 safeFeet) == false)
                return false;

            MobSpawn spawn = MobSpawn.At(safeFeet, yaw).WithHome();

            _mobs.Create(species, spawn);

            return true;
        }
    }
}
