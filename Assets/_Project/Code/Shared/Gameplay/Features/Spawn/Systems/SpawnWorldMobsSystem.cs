using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Randomness;
using _Project.Code.Shared.World;
using Entitas;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Spawn.Systems
{
    /// <summary>Создаёт целые недостающие группы после проверки всех мест; лагерь не разбивается бюджетом.</summary>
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
        private readonly MobSettings _settings;
        private readonly WorldSettings _worldSettings;
        private readonly WorldSeed _seed;
        private readonly IWorld _world;
        private readonly CombatAimParams _aim;
        private readonly IGroup<GameEntity> _players;
        private readonly IGroup<GameEntity> _bodies;

        public SpawnWorldMobsSystem(Contexts contexts, IMobSpawnFactory factory, MobSettings settings, WorldSettings worldSettings, WorldSeed seed, IWorld world, CombatCatalog catalog)
        {
            _game = contexts.game;
            _factory = factory;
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
                int2 center = MobSpawnArea.ColumnAt(player.position.Value);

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
                if (MobSpawnLayout.HasCamp(_seed.Value, column, spawning))
                    _candidates.Add(new MobSpawnKey(_seed.Value, column, MobSpawnKind.Camp, FIRST_SLOT));

                if (MobSpawnLayout.HasWanderer(_seed.Value, column, spawning))
                    _candidates.Add(new MobSpawnKey(_seed.Value, column, MobSpawnKind.Wanderer, FIRST_SLOT));
            }
        }

        private bool TrySpawnGroup(MobSpawnKey groupKey, int spawnedSoFar, out int groupSize)
        {
            groupSize = 0;

            if (_game.GetEntityWithMobSpawnGroupKey(groupKey) != null)
                return false;

            if (TryPrepareGroup(groupKey, out MobSpawnBounds bounds) == false || _prepared.Count == 0)
                return false;

            bool exceedsRemainingBudget = spawnedSoFar > 0 && _prepared.Count > _settings.Spawning.MaxSpawnsPerCheck - spawnedSoFar;

            if (exceedsRemainingBudget)
                return false;

            // Первый целый лагерь допускается поверх малого бюджета, иначе он никогда не восстановится одновременно.
            foreach (PreparedSpawn spawn in _prepared)
                CreateMob(spawn, bounds);

            groupSize = _prepared.Count;

            return true;
        }

        private bool TryPrepareGroup(MobSpawnKey groupKey, out MobSpawnBounds bounds)
        {
            _prepared.Clear();
            bounds = default;
            int count = groupKey.Kind == MobSpawnKind.Camp ? MobSpawnLayout.CampSize(groupKey.Seed, groupKey.Column, _settings.Spawning) : 1;
            ushort speciesId = MobSpawnLayout.SpeciesIdOf(groupKey, _settings.Species);
            MobSpeciesDefinition species = _settings.SpeciesById(speciesId);

            if (species == null)
            {
                Debug.LogError($"Вида моба {speciesId} нет в настройках мобов");

                return false;
            }

            if (TryReadExistingBounds(groupKey, count, out bounds, out bool hasFixedBounds) == false)
                return false;

            bool hasBounds = hasFixedBounds;

            for (int slot = FIRST_SLOT; slot < count; slot++)
            {
                MobSpawnKey key = new MobSpawnKey(groupKey.Seed, groupKey.Column, groupKey.Kind, (ushort)slot);

                if (_game.GetEntityWithMobSpawnKey(key) != null)
                    continue;

                if (TryPrepare(key, species, out PreparedSpawn spawn) == false)
                    return false;

                MobSpawnBounds bodyBounds = MobSpawnBounds.OfBody(spawn.ActualFeet, spawn.Body);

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

        /// <remarks>Сначала читаются все живые участники: отсутствующий ранний slot не должен задать новые границы до чтения позднего.</remarks>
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

        private bool TryPrepare(MobSpawnKey key, MobSpeciesDefinition species, out PreparedSpawn spawn)
        {
            spawn = default;

            if (_game.GetEntityWithDefeatedMobSpawnKey(key) != null)
                return false;

            float2 column = MobSpawnLayout.ColumnOf(key, _settings.Spawning);

            if (MobSpawnPlacement.TryAt(_world, _seed, column, species, out float3 groundFeet) == false)
                return false;

            float3 actualFeet = groundFeet + new float3(0f, species.IsFlying ? species.HoverHeight : 0f, 0f);
            MovementBody body = new MovementBody { Radius = species.Radius, Height = species.Height };
            bool isInside = MobSpawnArea.IsWithinRadius(actualFeet, _playerBuffer, _worldSettings.SimulationRadiusChunks);
            bool hasRoom = MobSpawnPlacement.CanFitWithoutOverlap(actualFeet, body, _bodyBuffer) && HasRoomInPreparedGroup(actualFeet, body);

            if (isInside == false || hasRoom == false || CanAppear(key, actualFeet, body) == false)
                return false;

            spawn = new PreparedSpawn(key, species, groundFeet, actualFeet, body);

            return true;
        }

        private bool HasRoomInPreparedGroup(float3 feet, MovementBody body)
        {
            foreach (PreparedSpawn other in _prepared)
            {
                if (MobSpawnPlacement.AreOverlapping(feet, body, other.ActualFeet, other.Body))
                    return false;
            }

            return true;
        }

        private bool CanAppear(MobSpawnKey key, float3 feet, MovementBody body)
        {
            if (key.Kind == MobSpawnKind.Camp)
                return true;

            MobSpawnSettings spawning = _settings.Spawning;

            return MobSpawnVisibility.IsAllowed(feet, body, _playerBuffer, _world, _aim, spawning.MinWandererDistance, spawning.ViewAngleDegrees);
        }

        private void CreateMob(PreparedSpawn prepared, MobSpawnBounds bounds)
        {
            MobSpawnKey key = prepared.Key;
            RandomKey facingKey = RandomKey.Of(RandomStream.Spawn, key.Seed).WithSubject((uint)key.GetHashCode()).WithRoll(FACING_ROLL);
            float yaw = DeterministicRandom.Fraction(facingKey) * math.TAU;
            Mob.MobSpawn spawn = Mob.MobSpawn.At(prepared.GroundFeet, yaw);

            if (key.Kind == MobSpawnKind.Camp)
                spawn = spawn.WithHome();

            GameEntity mob = _factory.Create(prepared.Species, spawn);
            mob.AddMobSpawnKey(key);
            mob.AddMobSpawnBounds(bounds);
            _bodyBuffer.Add(mob);
        }

        private readonly struct PreparedSpawn
        {
            public readonly MobSpawnKey Key;
            public readonly MobSpeciesDefinition Species;
            public readonly float3 GroundFeet;
            public readonly float3 ActualFeet;
            public readonly MovementBody Body;

            public PreparedSpawn(MobSpawnKey key, MobSpeciesDefinition species, float3 groundFeet, float3 actualFeet, MovementBody body)
            {
                Key = key;
                Species = species;
                GroundFeet = groundFeet;
                ActualFeet = actualFeet;
                Body = body;
            }
        }
    }
}
