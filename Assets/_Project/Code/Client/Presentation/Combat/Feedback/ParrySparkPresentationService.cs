using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Net.Messages;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Combat;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    public sealed class ParrySparkPresentationService : IInitializable, IDisposable, ITickable
    {
        internal const string BURSTS_FIELD = nameof(_bursts);
        internal const string MESH_FIELD = nameof(_mesh);
        private const float MIN_DIRECTION_SQR_LENGTH = 0.0001f;
        private const uint PAIR_SEED_MULTIPLIER = 2654435761u;

        private readonly NetworkManager _network;
        private readonly CombatVisualCatalog _catalog;
        private readonly CharacterViewRegistry _characters;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly Material _material;
        private readonly List<SparkBurst> _bursts = new List<SparkBurst>();
        private readonly ParryDeduplicator _deduplicator = new ParryDeduplicator();

        private Mesh _mesh;
        private readonly SeededFraction _seededFraction;
        private readonly SparkMesh _sparkMesh;

        public ParrySparkPresentationService(
            NetworkManager network,
            CombatVisualCatalog catalog,
            CharacterViewRegistry characters,
            ActionPresentationCatalog presentationCatalog,
            Material material,
            SeededFraction seededFractionDependency,
            SparkMesh sparkMeshDependency
        )
        {
            _seededFraction = seededFractionDependency;
            _sparkMesh = sparkMeshDependency;
            _network = network;
            _catalog = catalog;
            _characters = characters;
            _presentationCatalog = presentationCatalog;
            _material = material;
        }

        public void Initialize()
        {
            _network.ClientManager.RegisterBroadcast<CombatParryMessage>(OnParryReceived);
        }

        public void Dispose()
        {
            _network.ClientManager.UnregisterBroadcast<CombatParryMessage>(OnParryReceived);
            DestroyBursts();
            _deduplicator.Clear();

            if (_mesh == null)
                return;

            Object.Destroy(_mesh);
            _mesh = null;
        }

        public void Tick()
        {
            float deltaTime = Time.unscaledDeltaTime;

            if (deltaTime <= 0f)
                return;

            for (int index = _bursts.Count - 1; index >= 0; index--)
            {
                _bursts[index].Advance(deltaTime);
                bool hasBurnedOut = _bursts[index].IsFinished;

                if (hasBurnedOut == false)
                    continue;

                _bursts[index].Destroy();
                _bursts.RemoveAt(index);
            }
        }

        public void PredictParry(CombatParryMessage message)
        {
            Present(message);
        }

        internal void OnParryReceived(CombatParryMessage message, Channel channel)
        {
            Present(message);
        }

        private void Present(CombatParryMessage message)
        {
            if (_deduplicator.IsNew(message) == false)
                return;

            if (message.ReactsOnSource)
                PushAttackerBack(message);

            ShowSparks(message);
        }

        private void PushAttackerBack(CombatParryMessage message)
        {
            if (_characters == null || _presentationCatalog == null)
                return;

            if (_characters.TryGetByNetworkId(message.SourceNetworkId, out CharacterView attacker) == false)
                return;

            Vector3 direction = DirectionAwayFromTarget(attacker, message.ParrierNetworkId);
            float now = Time.unscaledTime;
            CombatFeedbackSettings settings = _presentationCatalog.Feedback;

            attacker.ApplyPushReaction(direction, now, settings);

            if (attacker.IsOwner)
                attacker.ApplyHitStop(now, settings.HitStopSeconds);
        }

        private Vector3 DirectionAwayFromTarget(CharacterView attacker, uint targetNetworkId)
        {
            if (_characters.TryGetByNetworkId(targetNetworkId, out CharacterView target) == false)
                return Vector3.forward;

            Vector3 offset = (Vector3)attacker.FeetPosition - (Vector3)target.FeetPosition;
            offset.y = 0f;

            bool hasDirection = offset.sqrMagnitude > MIN_DIRECTION_SQR_LENGTH;

            return hasDirection ? offset.normalized : Vector3.forward;
        }

        private void ShowSparks(CombatParryMessage message)
        {
            SparkVisual visual = _catalog.ParrySparks;
            bool hasSparks = visual != null && visual.Count > 0;

            if (hasSparks == false)
                return;

            if (_mesh == null)
                _mesh = _sparkMesh.Cube(visual.CubeSize);

            _bursts.Add(new SparkBurst(message.Position, SeedOf(message), visual, visual.Color, _mesh, _material,
                    seededFractionDependency: _seededFraction
                ));
        }

        private uint SeedOf(CombatParryMessage message)
        {
            return message.ParrierNetworkId * PAIR_SEED_MULTIPLIER + message.SourceNetworkId;
        }

        private void DestroyBursts()
        {
            foreach (SparkBurst burst in _bursts)
                burst.Destroy();

            _bursts.Clear();
        }
    }
}
