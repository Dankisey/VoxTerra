using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Показывает летящие снаряды, не вмешиваясь в авторитетную симуляцию.</summary>
    /// <remarks>
    /// Владелец получает снаряд сразу от своего предсказанного моста, серверное сообщение с тем же
    /// ключом только выравнивает его. Зрители видят лишь серверное, то есть никогда — непринятую стрелу.
    /// Обычный снаряд вылетает из видимой руки стрелка и сходится с дугой: серверная уже догнана на пинг
    /// стрелка и лежит в метрах впереди лука, а предсказанная начинается у груди, не у рук.
    /// Отражённый снаряд начинает дугу прямо в серверной точке контакта.
    /// Полёт идёт в <c>Tick</c>, а застрявшие стрелы следуют телам в <c>LateTick</c> после того, как тела встали
    /// в позу кадра (порядок задаёт инсталлер): иначе стрела всякий кадр стояла по позе прошлого и дрожала.
    /// В теле стрела садится по <see cref="BodyRestPlacer"/>, наконечником в меш зоны по <see cref="BodyRestFitter"/>,
    /// и следует части, в которую вошла; без меша — кости своей зоны: голове или груди.
    /// </remarks>
    public sealed class ProjectilePresentationService : IInitializable, IDisposable, ITickable, ILateTickable
    {
        private const int SOURCE_SHIFT = 32;
        private const uint NO_SURFACE = 0u;

        private readonly GameContext _game;
        private readonly NetworkManager _network;
        private readonly CombatVisualCatalog _catalog;
        private readonly CombatCatalog _combatCatalog;
        private readonly IWorld _world;
        private readonly Material _material;
        private readonly SpawnedBridgeTracker _bridges;
        private readonly CombatantViews _combatants;
        private readonly VisibleBodyFinder _bodies;
        private readonly Dictionary<ulong, FlyingProjectile> _visuals = new Dictionary<ulong, FlyingProjectile>();
        private readonly List<ulong> _expiredKeys = new List<ulong>();
        private readonly BodyRestFitter _restFitter = new BodyRestFitter();
        private readonly List<MeshFilter> _zoneMeshes = new List<MeshFilter>();

        public ProjectilePresentationService(
            Contexts contexts,
            NetworkManager network,
            CombatantViews combatants,
            CombatVisualCatalog catalog,
            Material material,
            CombatCatalog combatCatalog,
            IWorld world
        )
        {
            _game = contexts?.game;
            _network = network;
            _combatCatalog = combatCatalog;
            _world = world;
            _combatants = combatants;
            _catalog = catalog;
            _material = material;
            _bodies = new VisibleBodyFinder(combatants, _game, combatCatalog?.Definitions);
            _bridges = new SpawnedBridgeTracker(network, Subscribe, Unsubscribe, DestroyAll);
        }

        public void Initialize()
        {
            _network.ClientManager.RegisterBroadcast<ProjectileVisualMessage>(OnProjectileSpawned);
            _network.ClientManager.RegisterBroadcast<ProjectileCancelMessage>(OnProjectileCancelled);
            _network.ClientManager.RegisterBroadcast<ProjectileRestMessage>(OnProjectileRested);
            _bridges.Start();
        }

        public void Dispose()
        {
            _network.ClientManager.UnregisterBroadcast<ProjectileVisualMessage>(OnProjectileSpawned);
            _network.ClientManager.UnregisterBroadcast<ProjectileCancelMessage>(OnProjectileCancelled);
            _network.ClientManager.UnregisterBroadcast<ProjectileRestMessage>(OnProjectileRested);
            _bridges.Stop();
            DestroyAll();
        }

        public void Tick()
        {
            float deltaTime = Time.deltaTime;

            if (deltaTime <= 0f)
                return;

            _expiredKeys.Clear();
            uint tick = _network.TimeManager.Tick;

            foreach (KeyValuePair<ulong, FlyingProjectile> pair in _visuals)
            {
                bool hasExpired = pair.Value.Advance(deltaTime, _world, tick);

                if (hasExpired)
                    _expiredKeys.Add(pair.Key);
            }

            foreach (ulong key in _expiredKeys)
                RemoveVisual(key);
        }

        public void LateTick()
        {
            foreach (FlyingProjectile flying in _visuals.Values)
                flying.FollowRest(SurfaceOf(flying.SurfaceNetworkId));
        }

        private void Subscribe(PlayerNetworkBridge bridge)
        {
            bridge.PredictedProjectileSpawned += OnPredictedProjectileSpawned;
        }

        private void Unsubscribe(PlayerNetworkBridge bridge)
        {
            bridge.PredictedProjectileSpawned -= OnPredictedProjectileSpawned;
        }

        private void OnProjectileSpawned(ProjectileVisualMessage message, Channel channel)
        {
            ulong key = KeyOf(message.SourceNetworkId, message.PredictionKey);

            if (_visuals.TryGetValue(key, out FlyingProjectile predicted))
            {
                predicted.Apply(message);

                return;
            }

            AddVisual(key, message);
        }

        /// <remarks>Своя стрела упирается в видимое тело и ждёт там серверного решения, а не пролетает его насквозь.</remarks>
        private void OnPredictedProjectileSpawned(ProjectileVisualMessage message)
        {
            ulong key = KeyOf(message.SourceNetworkId, message.PredictionKey);

            if (_visuals.ContainsKey(key))
                return;

            if (AddVisual(key, message) == false)
                return;

            _visuals[key].WithBodyStop(_bodies, _catalog.PredictedHitWaitSeconds);
        }

        private bool AddVisual(ulong key, ProjectileVisualMessage message)
        {
            if (_catalog.TryGetProjectile(message.DefinitionId, out ProjectileVisual visual) == false)
                return false;

            ProjectileDefinition definition = _combatCatalog.Definitions.ProjectileById(message.DefinitionId);
            FlyingProjectile flying = new FlyingProjectile(message, definition, visual.Mesh, _material)
                .WithRestEmbedDepth(visual.RestEmbedDepth);
            _visuals.Add(key, flying);

            if (message.StartsAtContact)
                return true;

            if (_combatants != null && _combatants.TryGetByNetworkId(message.SourceNetworkId, out ICombatantView shooter))
                flying.StartFrom(shooter.VisibleLaunchPoint, _catalog.LaunchCatchUpSeconds);

            return true;
        }

        private void OnProjectileCancelled(ProjectileCancelMessage message, Channel channel)
        {
            RemoveVisual(KeyOf(message.SourceNetworkId, message.PredictionKey));
        }

        private void OnProjectileRested(ProjectileRestMessage message, Channel channel)
        {
            ulong key = KeyOf(message.SourceNetworkId, message.PredictionKey);

            if (_catalog.TryGetProjectile(message.DefinitionId, out ProjectileVisual visual) == false)
                return;

            if (_visuals.TryGetValue(key, out FlyingProjectile flying) == false)
            {
                ProjectileVisualMessage spawn = new(
                    message.SourceNetworkId, message.PredictionKey, message.DefinitionId,
                    message.Position, Vector3.zero, 0f, 0f
                );
                ProjectileDefinition definition = _combatCatalog.Definitions.ProjectileById(message.DefinitionId);
                flying = new FlyingProjectile(spawn, definition, visual.Mesh, _material)
                    .WithRestEmbedDepth(visual.RestEmbedDepth);
                _visuals.Add(key, flying);
            }

            Transform surface = SurfaceOf(message.SurfaceNetworkId);

            if (TryGetBodyZone(message, out BodyBox zone, out byte zoneIndex, out ICombatantView view))
            {
                BodyRestPlacement boxPlacement = BodyRestPlacer.Place(
                    zone,
                    message.LocalDirection,
                    message.SourceNetworkId,
                    message.PredictionKey,
                    visual.BodyRest
                );
                _zoneMeshes.Clear();
                view.AddZoneMeshesTo(zoneIndex, _zoneMeshes);
                BodyRestPlacement placement = _restFitter.Fit(
                    boxPlacement,
                    zone,
                    surface,
                    _zoneMeshes,
                    visual.BodyRest,
                    out Transform part
                );
                Transform zoneBone = zoneIndex == BodyHitbox.HEAD_ZONE ? view.HeadBone : view.TorsoBone;
                Transform holder = part != null ? part : zoneBone;
                flying.ApplyBodyRest(message, surface, holder, placement);
                _zoneMeshes.Clear();

                return;
            }

            flying.ApplyRest(message, surface, null);
        }

        /// <remarks>
        /// Зона берётся по реплицированным коробкам тела и локальной точке контакта, уже пришедшей в осях тела:
        /// сетевых полей сверх сообщения не нужно. Голова и торс поворачиваются сами, и стрела едет с их частью или костью.
        /// </remarks>
        private bool TryGetBodyZone(ProjectileRestMessage message, out BodyBox zone, out byte zoneIndex, out ICombatantView view)
        {
            zone = default;
            zoneIndex = BodyHitbox.TORSO_ZONE;
            view = null;

            bool isOnBody = message.SurfaceNetworkId != NO_SURFACE && _game != null && _combatants != null;
            GameEntity body = isOnBody ? _game.GetEntityWithNetworkId(message.SurfaceNetworkId) : null;
            bool hasView = body != null && _combatants.TryGetByNetworkId(message.SurfaceNetworkId, out view);
            bool canTellZone = hasView && body.hasBodyHitbox;

            if (canTellZone == false)
                return false;

            BodyHitbox hitbox = body.bodyHitbox.Value;
            zoneIndex = hitbox.ZoneAt(message.LocalPosition);
            zone = zoneIndex == BodyHitbox.HEAD_ZONE ? hitbox.Head : hitbox.Torso;

            return zone.IsEmpty == false;
        }

        private Transform SurfaceOf(uint networkId)
        {
            if (networkId == NO_SURFACE || _combatants == null)
                return null;

            if (_combatants.TryGetByNetworkId(networkId, out ICombatantView view) == false)
                return null;

            return view.IsAlive ? view.VisibleBody : null;
        }

        private void RemoveVisual(ulong key)
        {
            if (_visuals.TryGetValue(key, out FlyingProjectile flying) == false)
                return;

            flying.Destroy();
            _visuals.Remove(key);
        }

        private void DestroyAll()
        {
            foreach (FlyingProjectile flying in _visuals.Values)
                flying.Destroy();

            _visuals.Clear();
            _expiredKeys.Clear();
        }

        private static ulong KeyOf(uint sourceNetworkId, uint predictionKey)
        {
            return ((ulong)sourceNetworkId << SOURCE_SHIFT) | predictionKey;
        }
    }
}
