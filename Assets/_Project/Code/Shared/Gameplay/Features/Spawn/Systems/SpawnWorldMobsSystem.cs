using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Randomness;
using _Project.Code.Shared.World;
using Entitas;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Shared.Gameplay.Features.Spawn;

namespace _Project.Code.Shared.Gameplay.Features.Spawn.Systems
{
    public sealed class SpawnWorldMobsSystem : IExecuteSystem
    {
        private const ushort FIRST_SLOT = 0;
        private const int FACING_ROLL = 5;
        private readonly List<GameEntity> _playerBuffer = new List<GameEntity>();
        private readonly List<GameEntity> _bodyBuffer = new List<GameEntity>();
        private readonly HashSet<int2> _columnSet = new HashSet<int2>();
        private readonly List<int2> _columns = new List<int2>();
        private readonly List<MobSpawnKey> _candidates = new List<MobSpawnKey>();
        private readonly List<PreparedSpawn> _prepared = new List<PreparedSpawn>();
        private readonly Comparison<GameEntity> _byNetworkId = (first, second) => first.networkId.Value.CompareTo(second.networkId.Value);
        private readonly Comparison<int2> _byColumn = (first, second) => first.x == second.x ? first.y.CompareTo(second.y) : first.x.CompareTo(second.x);
        private readonly GameContext _game;
        private readonly IMobSpawnFactory _factory;
        private readonly PackEntityFactory _packs;
        private readonly MobSettings _settings;
        private readonly WorldSettings _worldSettings;
        private readonly WorldSeed _seed;
        private readonly IWorld _world;
        private readonly CombatAimParams _aim;
        private readonly IGroup<GameEntity> _players;
        private readonly IGroup<GameEntity> _bodies;
        private readonly MobSpawnArea _mobSpawnArea;
        private readonly MobSpawnLayout _mobSpawnLayout;
        private readonly MobSpawnPlacement _mobSpawnPlacement;
        private readonly MobSpawnVisibility _mobSpawnVisibility;

        public SpawnWorldMobsSystem(
            Contexts contexts,
            IMobSpawnFactory factory,
            PackEntityFactory packs,
            MobSettings settings,
            WorldSettings worldSettings,
            WorldSeed seed,
            IWorld world,
            CombatCatalog catalog,
            MobSpawnArea mobSpawnAreaDependency,
            MobSpawnLayout mobSpawnLayoutDependency,
            MobSpawnPlacement mobSpawnPlacementDependency,
            MobSpawnVisibility mobSpawnVisibilityDependency
        )
        {
            _mobSpawnArea = mobSpawnAreaDependency;
            _mobSpawnLayout = mobSpawnLayoutDependency;
            _mobSpawnPlacement = mobSpawnPlacementDependency;
            _mobSpawnVisibility = mobSpawnVisibilityDependency;
            _game = contexts.game;
            _factory = factory;
            _packs = packs;
            _settings = settings;
            _worldSettings = worldSettings;
            _seed = seed;
            _world = world;
            _aim = catalog.Aim;
            _players = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Player, GameMatcher.Position, GameMatcher.NetworkId));
            _bodies = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.NetworkId));
        }

        public void Execute()
        {
            MobSpawnSettings spawning = _settings.Spawning;
            uint tick = (uint)_game.simulationTick.Value;
            bool isDue = spawning.IsEnabled && _seed.IsAssigned && tick % (uint)spawning.CheckIntervalTicks == 0u;

            if (isDue == false)
                return;

            _players.GetEntities(_playerBuffer).Sort(_byNetworkId);

            if (_playerBuffer.Count == 0)
                return;

            _bodies.GetEntities(_bodyBuffer).Sort(_byNetworkId);
            CollectCandidates();
            int spawned = 0;

            foreach (MobSpawnKey key in _candidates)
            {
                bool isGroupSpawned = TrySpawnGroup(key, spawned, out int groupSize);

                if (isGroupSpawned)
                    spawned += groupSize;

                if (spawned >= spawning.MaxSpawnsPerCheck)
                    break;
            }
        }

        private void CollectCandidates()
        {
            _columnSet.Clear();
            _columns.Clear();
            _candidates.Clear();
            int radius = _worldSettings.SimulationRadiusChunks;

            foreach (GameEntity player in _playerBuffer)
            {
                int2 center = _mobSpawnArea.ColumnAt(player.position.Value);

                for (int x = center.x - radius; x <= center.x + radius; x++)
                {
                    for (int z = center.y - radius; z <= center.y + radius; z++)
                        _columnSet.Add(new int2(x, z));
                }
            }

            _columns.AddRange(_columnSet);
            _columns.Sort(_byColumn);
            MobSpawnSettings spawning = _settings.Spawning;

            foreach (int2 column in _columns)
            {
                if (_mobSpawnLayout.HasCamp(_seed.Value, column, spawning))
                    _candidates.Add(new MobSpawnKey(_seed.Value, column, MobSpawnKind.Camp, FIRST_SLOT));

                if (_mobSpawnLayout.HasWanderer(_seed.Value, column, spawning))
                    _candidates.Add(new MobSpawnKey(_seed.Value, column, MobSpawnKind.Wanderer, FIRST_SLOT));
            }
        }

        private bool TrySpawnGroup(MobSpawnKey groupKey, int spawnedSoFar, out int groupSize)
        {
            groupSize = 0;

            if (_game.GetEntityWithMobSpawnGroupKey(groupKey) != null)
                return false;

            if (TryPrepareGroup(groupKey, out MobSpawnBounds bounds, out MobCampDefinition camp, out int count) == false || _prepared.Count == 0)
                return false;

            bool exceedsRemainingBudget = spawnedSoFar > 0 && _prepared.Count > _settings.Spawning.MaxSpawnsPerCheck - spawnedSoFar;

            if (exceedsRemainingBudget)
                return false;

            uint packId = camp == null ? Mob.MobSpawn.NO_PACK : CampPackIdOf(groupKey, count, camp);

            foreach (PreparedSpawn spawn in _prepared)
                CreateMob(spawn, bounds, packId);

            groupSize = _prepared.Count;

            return true;
        }

        private uint CampPackIdOf(MobSpawnKey groupKey, int count, MobCampDefinition camp)
        {
            for (int slot = FIRST_SLOT; slot < count; slot++)
            {
                MobSpawnKey key = new MobSpawnKey(groupKey.Seed, groupKey.Column, groupKey.Kind, (ushort)slot);
                GameEntity occupant = _game.GetEntityWithMobSpawnKey(key);
                GameEntity pack = occupant == null ? null : _game.GetEntityWithPackId(occupant.mobPackId.Value);
                bool isLivingCampMember = occupant != null && occupant.isDead == false && pack != null && pack.hasFixedPack;

                if (isLivingCampMember)
                    return pack.packId.Value;
            }

            return _packs.CreateFixed(camp.AttackBudget).packId.Value;
        }

        private bool TryPrepareGroup(MobSpawnKey groupKey, out MobSpawnBounds bounds, out MobCampDefinition camp, out int count)
        {
            _prepared.Clear();
            bounds = default;
            camp = null;
            count = 1;

            if (groupKey.Kind == MobSpawnKind.Camp)
            {
                camp = _mobSpawnLayout.CampOf(groupKey.Seed, groupKey.Column, _settings.Spawning);

                if (camp == null)
                    return false;

                count = _mobSpawnLayout.CampSize(groupKey.Seed, groupKey.Column, camp);
            }

            if (TryReadExistingBounds(groupKey, count, out bounds, out bool hasFixedBounds) == false)
                return false;

            bool hasBounds = hasFixedBounds;

            for (int slot = FIRST_SLOT; slot < count; slot++)
            {
                MobSpawnKey key = new MobSpawnKey(groupKey.Seed, groupKey.Column, groupKey.Kind, (ushort)slot);

                if (_game.GetEntityWithMobSpawnKey(key) != null)
                    continue;

                MobCampSlot place = camp == null
                    ? new MobCampSlot(_mobSpawnLayout.WandererOf(key, _settings.Spawning), false)
                    : _mobSpawnLayout.SlotOf(key, camp);

                if (place.Species == null)
                {
                    Debug.LogError($"Slot {key.Slot} of group {key.Kind} in column {key.Column} has no selected species: check rosters and wanderers in mob settings");

                    return false;
                }

                if (TryPrepare(key, place, out PreparedSpawn spawn) == false)
                    return false;

                MobSpawnBounds bodyBounds = new MobSpawnBounds(spawn.ActualFeet, spawn.Body);

                if (hasFixedBounds)
                {
                    bool fitsExistingBounds = math.all(bodyBounds.MinChunk >= bounds.MinChunk) && math.all(bodyBounds.MaxChunk <= bounds.MaxChunk);

                    if (fitsExistingBounds == false)
                        return false;
                }
                else
                {
                    bounds = hasBounds ? bounds.Encapsulate(bodyBounds) : bodyBounds;
                    hasBounds = true;
                }

                _prepared.Add(spawn);
            }

            return true;
        }

        // Read surviving slots first so a missing earlier slot cannot replace the camp bounds.
        private bool TryReadExistingBounds(MobSpawnKey groupKey, int count, out MobSpawnBounds bounds, out bool hasBounds)
        {
            bounds = default;
            hasBounds = false;

            for (int slot = FIRST_SLOT; slot < count; slot++)
            {
                MobSpawnKey key = new MobSpawnKey(groupKey.Seed, groupKey.Column, groupKey.Kind, (ushort)slot);
                GameEntity occupant = _game.GetEntityWithMobSpawnKey(key);

                if (occupant == null)
                    continue;

                bool hasLiveBounds = occupant.isDead == false && occupant.hasMobSpawnBounds;

                if (hasLiveBounds == false)
                    return false;

                MobSpawnBounds existing = occupant.mobSpawnBounds.Value;
                bool sharesBounds = hasBounds == false
                    || (math.all(existing.MinChunk == bounds.MinChunk) && math.all(existing.MaxChunk == bounds.MaxChunk));

                if (sharesBounds == false)
                    return false;

                bounds = existing;
                hasBounds = true;
            }

            return true;
        }

        private bool TryPrepare(MobSpawnKey key, MobCampSlot place, out PreparedSpawn spawn)
        {
            spawn = default;
            MobSpeciesDefinition species = place.Species;

            if (_game.GetEntityWithDefeatedMobSpawnKey(key) != null)
                return false;

            float2 column = _mobSpawnLayout.ColumnOf(key, _settings.Spawning);

            if (_mobSpawnPlacement.TryAt(_world, _seed, column, species, out float3 groundFeet) == false)
                return false;

            float3 actualFeet = groundFeet + new float3(0f, species.IsFlying ? species.HoverHeight : 0f, 0f);
            MovementBody body = new MovementBody { Radius = species.Radius, Height = species.Height };
            bool isInside = _mobSpawnArea.IsWithinRadius(actualFeet, _playerBuffer, _worldSettings.SimulationRadiusChunks);
            bool hasRoom = _mobSpawnPlacement.CanFitWithoutOverlap(actualFeet, body, _bodyBuffer) && HasRoomInPreparedGroup(actualFeet, body);

            if (isInside == false || hasRoom == false || CanAppear(key, actualFeet, body) == false)
                return false;

            spawn = new PreparedSpawn(key, place, groundFeet, actualFeet, body);

            return true;
        }

        private bool HasRoomInPreparedGroup(float3 feet, MovementBody body)
        {
            foreach (PreparedSpawn other in _prepared)
            {
                if (_mobSpawnPlacement.AreOverlapping(feet, body, other.ActualFeet, other.Body))
                    return false;
            }

            return true;
        }

        private bool CanAppear(MobSpawnKey key, float3 feet, MovementBody body)
        {
            if (key.Kind == MobSpawnKind.Camp)
                return true;

            MobSpawnSettings spawning = _settings.Spawning;

            return _mobSpawnVisibility.IsAllowed(feet, body, _playerBuffer, _world, _aim, spawning.MinWandererDistance, spawning.ViewAngleDegrees);
        }

        private void CreateMob(PreparedSpawn prepared, MobSpawnBounds bounds, uint packId)
        {
            MobSpawnKey key = prepared.Key;
            RandomKey facingKey = new RandomKey(RandomStream.Spawn, key.Seed).WithSubject((uint)key.GetHashCode()).WithRoll(FACING_ROLL);
            float yaw = default(DeterministicRandom).Fraction(facingKey) * math.TAU;
            Mob.MobSpawn spawn = new Mob.MobSpawn(prepared.GroundFeet, yaw);

            if (key.Kind == MobSpawnKind.Camp)
                spawn = spawn.WithHome().WithPack(packId);

            if (prepared.Place.IsLeader)
                spawn = spawn.WithLeader();

            GameEntity mob = _factory.Create(prepared.Place.Species, spawn);
            mob.AddMobSpawnKey(key);
            mob.AddMobSpawnBounds(bounds);
            _bodyBuffer.Add(mob);
        }

        private readonly struct PreparedSpawn
        {
            public readonly MobSpawnKey Key;
            public readonly MobCampSlot Place;
            public readonly float3 GroundFeet;
            public readonly float3 ActualFeet;
            public readonly MovementBody Body;

            public PreparedSpawn(MobSpawnKey key, MobCampSlot place, float3 groundFeet, float3 actualFeet, MovementBody body)
            {
                Key = key;
                Place = place;
                GroundFeet = groundFeet;
                ActualFeet = actualFeet;
                Body = body;
            }
        }
    }
}
