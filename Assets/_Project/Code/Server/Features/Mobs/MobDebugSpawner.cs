using _Project.Code.Shared.Gameplay.Features.Health;
using System;
using System.Collections.Generic;
using _Project.Code.Server.Features.Players;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using Unity.Mathematics;
using Zenject;

namespace _Project.Code.Server.Features.Mobs
{
    /// <summary>Ставит существо в нескольких метрах перед игроком по его отладочному запросу.</summary>
    /// <remarks>
    /// <b>Временный</b>: существует, чтобы проверить моба до спавна лагерями на шаге 9 вехи M7.
    /// Ставит первый подходящий вид из настроек, на поверхность рельефа, мордой к игроку. Номер стаи — ноль:
    /// стай ещё нет. Существо лагерное — дом в точке появления, — чтобы проверить привязку и возврат домой.
    /// </remarks>
    public sealed class MobDebugSpawner : IInitializable, IDisposable
    {
        private const float LEVEL_PITCH = 0f;

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly MobFactory _mobs;
        private readonly MobSettings _settings;
        private readonly SpawnPointFinder _surface;

        public MobDebugSpawner(
            NetworkManager network,
            Contexts contexts,
            MobFactory mobs,
            MobSettings settings,
            WorldSeed seed,
            SpawnSettings spawn
        )
        {
            _network = network;
            _game = contexts.game;
            _mobs = mobs;
            _settings = settings;
            _surface = new SpawnPointFinder(seed, spawn);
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

            bool isKnownRequest = message.Request == MobDebugRequest.SpawnInFront || message.Request == MobDebugRequest.SpawnFlyingInFront;

            if (isKnownRequest == false)
                return;

            bool needsFlight = message.Request == MobDebugRequest.SpawnFlyingInFront;

            foreach (MobSpeciesDefinition candidate in species)
            {
                bool isWantedSpecies = candidate != null && candidate.IsFlying == needsFlight;

                if (isWantedSpecies == false)
                    continue;

                SpawnInFrontOf(player, candidate);

                return;
            }
        }

        /// <remarks>Перед игроком — по курсу взгляда: туда он смотрит и там ждёт существо.</remarks>
        private void SpawnInFrontOf(GameEntity player, MobSpeciesDefinition species)
        {
            float yaw = player.hasInput ? player.input.Value.Yaw : 0f;
            float3 forward = LookDirection.Of(yaw, LEVEL_PITCH);
            float3 spot = player.position.Value + forward * _settings.DebugSpawnDistance;
            float3 feet = _surface.FeetOnSurfaceAt(spot.xz);
            float yawTowardsPlayer = yaw + math.PI;

            _mobs.Create(species, MobSpawn.At(feet, yawTowardsPlayer).WithHome());
        }
    }
}
