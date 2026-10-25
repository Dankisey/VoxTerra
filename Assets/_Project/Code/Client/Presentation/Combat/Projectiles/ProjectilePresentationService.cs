using System;
using System.Collections.Generic;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Object;
using FishNet.Transporting;
using UnityEngine;
using Zenject;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Client.Presentation.Combat.Projectiles
{
    public sealed class ProjectilePresentationService : IInitializable, IDisposable, ITickable, ILateTickable
    {
        internal const string VISUALS_FIELD = nameof(_visuals);
        private const int SOURCE_SHIFT = 32;
        private const uint NO_SURFACE = 0u;

        private readonly GameContext _game;
        private readonly NetworkManager _network;
        private readonly CombatVisualCatalog _catalog;
        private readonly CombatCatalog _combatCatalog;
        private readonly IWorld _world;
        private readonly Material _material;
        private readonly SpawnedObjectTracker<PlayerNetworkBridge> _bridges;
        private readonly CombatantViews _combatants;
        private readonly VisibleBodyFinder _bodies;
        private readonly Dictionary<ulong, ProjectileView> _visuals = new Dictionary<ulong, ProjectileView>();
        private readonly List<ulong> _expiredKeys = new List<ulong>();
        private readonly BodyRestFitter _restFitter = new BodyRestFitter();
        private readonly MissingVisualLog _missingVisuals = new MissingVisualLog("Projectile");
        private readonly List<MeshFilter> _zoneMeshes = new List<MeshFilter>();
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly BodyRestPlacer _bodyRestPlacer;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly ProjectileMotion _projectileMotion;

        public ProjectilePresentationService(
            Contexts contexts,
            NetworkManager network,
            CombatantViews combatants,
            CombatVisualCatalog catalog,
            Material material,
            CombatCatalog combatCatalog,
            IWorld world,
            BodyHitboxFinder bodyHitboxFinderDependency,
            BodyRestPlacer bodyRestPlacerDependency,
            CombatHitQuery combatHitQueryDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            LivingEntityFinder livingEntityFinderDependency,
            ProjectileMotion projectileMotionDependency
        )
        {
            _bodyHitboxFinder = bodyHitboxFinderDependency;
            _bodyRestPlacer = bodyRestPlacerDependency;
            _combatHitQuery = combatHitQueryDependency;
            _combatInvulnerability = combatInvulnerabilityDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _projectileMotion = projectileMotionDependency;
            _game = contexts?.game;
            _network = network;
            _combatCatalog = combatCatalog;
            _world = world != null ? new ProjectileVoxelWorld(world) : null;
            _combatants = combatants;
            _catalog = catalog;
            _material = material;
            _bodies = new VisibleBodyFinder(combatants, _game, combatCatalog != null ? combatCatalog.Definitions : null,
                bodyHitboxFinderDependency: _bodyHitboxFinder,
                combatHitQueryDependency: _combatHitQuery,
                combatInvulnerabilityDependency: _combatInvulnerability,
                livingEntityFinderDependency: _livingEntityFinder
            );
            _bridges = new SpawnedObjectTracker<PlayerNetworkBridge>(network, TrySubscribe, Unsubscribe);
        }

        public void Initialize()
        {
            _network.ClientManager.RegisterBroadcast<ProjectileVisualMessage>(OnProjectileSpawned);
            _network.ClientManager.RegisterBroadcast<ProjectileCancelMessage>(OnProjectileCancelled);
            _network.ClientManager.RegisterBroadcast<ProjectileRestMessage>(OnProjectileRested);
            _bridges.Cleared += DestroyAll;
            _bridges.Start();
        }

        public void Dispose()
        {
            _network.ClientManager.UnregisterBroadcast<ProjectileVisualMessage>(OnProjectileSpawned);
            _network.ClientManager.UnregisterBroadcast<ProjectileCancelMessage>(OnProjectileCancelled);
            _network.ClientManager.UnregisterBroadcast<ProjectileRestMessage>(OnProjectileRested);
            _bridges.Cleared -= DestroyAll;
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

            foreach (KeyValuePair<ulong, ProjectileView> pair in _visuals)
            {
                pair.Value.Advance(deltaTime, _world, tick);
                bool hasExpired = pair.Value.IsFinishedAt(tick);

                if (hasExpired)
                    _expiredKeys.Add(pair.Key);
            }

            foreach (ulong key in _expiredKeys)
                RemoveVisual(key);
        }

        public void LateTick()
        {
            foreach (ProjectileView flying in _visuals.Values)
                flying.FollowRest(SurfaceOf(flying.SurfaceNetworkId));
        }

        internal void OnProjectileSpawned(ProjectileVisualMessage message, Channel channel)
        {
            ulong key = KeyOf(message.SourceNetworkId, message.PredictionKey);

            if (_visuals.TryGetValue(key, out ProjectileView predicted))
            {
                predicted.Apply(message);

                return;
            }

            AddVisual(key, message);
        }

        internal void OnProjectileRested(ProjectileRestMessage message, Channel channel)
        {
            ulong key = KeyOf(message.SourceNetworkId, message.PredictionKey);

            if (_catalog.TryGetProjectile(message.DefinitionId, out ProjectileVisual visual) == false)
            {
                _missingVisuals.Report(message.DefinitionId);

                return;
            }

            if (_visuals.TryGetValue(key, out ProjectileView flying) == false)
            {
                ProjectileVisualMessage spawn = new(
                    message.SourceNetworkId, message.PredictionKey, message.DefinitionId,
                    message.Position, Vector3.zero, 0f, 0f
                );
                ProjectileDefinition definition = _combatCatalog.Definitions.ProjectileById(message.DefinitionId);
                flying = new ProjectileView(spawn, definition, visual.Mesh, _material, projectileMotionDependency: _projectileMotion)
                    .WithRestEmbedDepth(visual.RestEmbedDepth);
                _visuals.Add(key, flying);
            }

            Transform surface = SurfaceOf(message.SurfaceNetworkId);

            if (TryGetBodyZone(message, out BodyBox zone, out byte zoneIndex, out ICombatantView view))
            {
                BodyRestPlacement boxPlacement = _bodyRestPlacer.Place(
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

        private bool TrySubscribe(NetworkObject networkObject, out PlayerNetworkBridge bridge)
        {
            if (networkObject.TryGetComponent(out bridge) == false)
                return false;

            bridge.PredictedProjectileSpawned += OnPredictedProjectileSpawned;

            return true;
        }

        private void Unsubscribe(PlayerNetworkBridge bridge)
        {
            bridge.PredictedProjectileSpawned -= OnPredictedProjectileSpawned;
        }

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
            {
                _missingVisuals.Report(message.DefinitionId);

                return false;
            }

            ProjectileDefinition definition = _combatCatalog.Definitions.ProjectileById(message.DefinitionId);
            ProjectileView flying = new ProjectileView(message, definition, visual.Mesh, _material, projectileMotionDependency: _projectileMotion)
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

            return view.ExistsInScene ? view.VisibleBody : null;
        }

        private void RemoveVisual(ulong key)
        {
            if (_visuals.TryGetValue(key, out ProjectileView flying) == false)
                return;

            flying.Destroy();
            _visuals.Remove(key);
        }

        private void DestroyAll()
        {
            foreach (ProjectileView flying in _visuals.Values)
                flying.Destroy();

            _visuals.Clear();
            _expiredKeys.Clear();
        }

        private ulong KeyOf(uint sourceNetworkId, uint predictionKey)
        {
            return ((ulong)sourceNetworkId << SOURCE_SHIFT) | predictionKey;
        }
    }
}
