using _Project.Code.Server.Features.Players;
using _Project.Code.Shared.AI;
using System;
using System.Collections.Generic;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using Unity.Mathematics;
using Zenject;

namespace _Project.Code.Server.Features.Mobs
{
    public sealed class MobDebugSpawner : IInitializable, IDisposable
    {
        private const float LEVEL_PITCH = 0f;
        private const int PACK_COLUMNS = 4;
        private const int PACK_ROWS = 3;
        private const float PACK_SPACING = 2f;
        private const float CENTER_SHARE = 0.5f;
        private const ushort FIRST_SLOT = 0;

        private const float CAMP_EXTRA_DISTANCE = 4f;

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly MobFactory _mobs;
        private readonly PackEntityFactory _packs;
        private readonly MobSettings _settings;
        private readonly SpawnPointFinder _surface;
        private readonly IWorld _world;
        private readonly WorldSeed _seed;
        private readonly GroundSpawnPlacement _groundSpawnPlacement;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly LookDirection _lookDirection;
        private readonly MobSpawnArea _mobSpawnArea;
        private readonly MobSpawnLayout _mobSpawnLayout;

        public MobDebugSpawner(
            NetworkManager network,
            Contexts contexts,
            MobFactory mobs,
            PackEntityFactory packs,
            MobSettings settings,
            WorldSeed seed,
            SpawnSettings spawn,
            BlockProperties blocks,
            IWorld world,
            GroundSpawnPlacement groundSpawnPlacementDependency,
            LivingEntityFinder livingEntityFinderDependency,
            LookDirection lookDirectionDependency,
            MobSpawnArea mobSpawnAreaDependency,
            MobSpawnLayout mobSpawnLayoutDependency
        )
        {
            _groundSpawnPlacement = groundSpawnPlacementDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _lookDirection = lookDirectionDependency;
            _mobSpawnArea = mobSpawnAreaDependency;
            _mobSpawnLayout = mobSpawnLayoutDependency;
            _network = network;
            _game = contexts.game;
            _mobs = mobs;
            _packs = packs;
            _seed = seed;
            _settings = settings;
            _surface = new SpawnPointFinder(seed, spawn, blocks);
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
            bool canSpawn = _livingEntityFinder.IsLiving(player) && player.hasPosition && species.Count > 0;

            if (canSpawn == false)
                return;

            if (message.Request == MobDebugRequest.SpawnLargeInFront)
            {
                SpawnLargeInFrontOf(player);

                return;
            }

            if (message.Request == MobDebugRequest.SpawnCampInFront)
            {
                SpawnCampInFrontOf(player);

                return;
            }

            bool isGoblinRequest = message.Request == MobDebugRequest.SpawnGoblinInFront || message.Request == MobDebugRequest.SpawnGoblinPackInFront;

            if (isGoblinRequest)
            {
                SpawnGoblinsInFrontOf(player, message.Request == MobDebugRequest.SpawnGoblinPackInFront);

                return;
            }

            bool needsPack = message.Request == MobDebugRequest.SpawnPackInFront || message.Request == MobDebugRequest.SpawnFlyingPackInFront;
            bool isKnownRequest = needsPack || message.Request == MobDebugRequest.SpawnInFront || message.Request == MobDebugRequest.SpawnFlyingInFront;

            if (isKnownRequest == false)
                return;

            bool needsFlight = message.Request == MobDebugRequest.SpawnFlyingInFront || message.Request == MobDebugRequest.SpawnFlyingPackInFront;

            foreach (MobSpeciesDefinition candidate in species)
            {
                bool isWantedSpecies = candidate != null && candidate.IsFlying == needsFlight && HasRangedAttack(candidate) == false;

                if (isWantedSpecies == false)
                    continue;

                if (needsPack)
                    SpawnPackInFrontOf(player, candidate);
                else
                    SpawnInFrontOf(player, candidate);

                return;
            }
        }

        private void SpawnGoblinsInFrontOf(GameEntity player, bool needsPack)
        {
            MobSpeciesDefinition goblin = _settings.DebugGoblinSpecies;

            if (goblin == null)
                return;

            if (needsPack)
                SpawnPackInFrontOf(player, goblin);
            else
                SpawnInFrontOf(player, goblin);
        }

        private void SpawnLargeInFrontOf(GameEntity player)
        {
            if (_settings.DebugLargeSpecies != null)
                SpawnInFrontOf(player, _settings.DebugLargeSpecies);
        }

        private void SpawnCampInFrontOf(GameEntity player)
        {
            MobCampDefinition camp = _settings.DebugCamp;

            if (camp == null)
                return;

            float yaw = player.hasInput ? player.input.Value.Yaw : 0f;
            float3 forward = _lookDirection.Of(yaw, LEVEL_PITCH);
            float3 center = player.position.Value + forward * (_settings.DebugSpawnDistance + CAMP_EXTRA_DISTANCE);
            int2 column = _mobSpawnArea.ColumnAt(player.position.Value);
            MobSpawnKey groupKey = new MobSpawnKey(_seed.Value, column, MobSpawnKind.Camp, FIRST_SLOT);
            int count = _mobSpawnLayout.CampSize(groupKey.Seed, groupKey.Column, camp);
            uint packId = _packs.CreateFixed(camp.AttackBudget).packId.Value;
            float yawTowardsPlayer = yaw + math.PI;

            for (int slot = FIRST_SLOT; slot < count; slot++)
            {
                MobSpawnKey key = new MobSpawnKey(groupKey.Seed, groupKey.Column, groupKey.Kind, (ushort)slot);
                MobCampSlot place = _mobSpawnLayout.SlotOf(key, camp);
                float2 offset = _mobSpawnLayout.GridOffsetOf(slot, count, _settings.Spawning.MobSpacing);
                float3 spot = center + new float3(offset.x, 0f, offset.y);

                if (place.Species != null)
                    TryCreateAt(place.Species, spot, yawTowardsPlayer, packId, place.IsLeader);
            }
        }

        private bool HasRangedAttack(MobSpeciesDefinition species)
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
            float3 forward = _lookDirection.Of(yaw, LEVEL_PITCH);
            float3 spot = player.position.Value + forward * _settings.DebugSpawnDistance;
            float yawTowardsPlayer = yaw + math.PI;

            TryCreateAt(species, spot, yawTowardsPlayer, MobSpawn.NO_PACK, false);
        }

        private void SpawnPackInFrontOf(GameEntity player, MobSpeciesDefinition species)
        {
            float yaw = player.hasInput ? player.input.Value.Yaw : 0f;
            float3 forward = _lookDirection.Of(yaw, LEVEL_PITCH);
            float3 right = new float3(forward.z, 0f, -forward.x);
            float halfWidth = (PACK_COLUMNS - 1) * PACK_SPACING * CENTER_SHARE;
            float3 first = player.position.Value + forward * _settings.DebugSpawnDistance - right * halfWidth;
            float yawTowardsPlayer = yaw + math.PI;

            for (int row = 0; row < PACK_ROWS; row++)
            {
                for (int column = 0; column < PACK_COLUMNS; column++)
                {
                    float3 spot = first + forward * (row * PACK_SPACING) + right * (column * PACK_SPACING);
                    TryCreateAt(species, spot, yawTowardsPlayer, MobSpawn.NO_PACK, false);
                }
            }
        }

        private bool TryCreateAt(MobSpeciesDefinition species, float3 spot, float yaw, uint packId, bool isLeader)
        {
            float3 feet = _surface.FeetOnSurfaceAt(spot.xz, species.Radius);
            MovementBody body = new() { Radius = species.Radius, Height = species.Height };

            if (_groundSpawnPlacement.TryAt(_world, feet, body, out float3 safeFeet) == false)
                return false;

            MobSpawn spawn = new MobSpawn(safeFeet, yaw).WithHome().WithPack(packId);

            if (isLeader)
                spawn = spawn.WithLeader();

            _mobs.Create(species, spawn);

            return true;
        }
    }
}
