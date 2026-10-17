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

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    /// <summary>Показывает удавшееся парирование: искры в точке встречи и отдачу атакующему.</summary>
    /// <remarks>
    /// Без вспышки погашенный удар неотличим от промаха. Отдача нужна атакующему: прерывание
    /// гасит его позу посреди замаха, и только толчок с hit-stop говорят, что удар отбили.
    /// </remarks>
    public sealed class ParrySparkPresentationService : IInitializable, IDisposable, ITickable
    {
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

        public ParrySparkPresentationService(
            NetworkManager network,
            CombatVisualCatalog catalog,
            CharacterViewRegistry characters,
            ActionPresentationCatalog presentationCatalog,
            Material material
        )
        {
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

        /// <remarks>
        /// Окно парирования цели реплицируется, поэтому атакующий показывает отбитый удар сразу;
        /// ошибка даёт лишнюю вспышку, как у предсказанного попадания катаны.
        /// </remarks>
        public void PredictParry(CombatParryMessage message)
        {
            Present(message);
        }

        private void OnParryReceived(CombatParryMessage message, Channel channel)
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

        /// <remarks>
        /// То же движение, что у реакции на урон, но без красной вспышки: красный значит
        /// «мне прошёл урон», а урон погашен.
        /// </remarks>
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
                _mesh = SparkMesh.Cube(visual.CubeSize);

            _bursts.Add(new SparkBurst(message.Position, SeedOf(message), visual, visual.Color, _mesh, _material));
        }

        /// <remarks>Из обоих участников: разные пары выглядят по-разному, одна пара — одинаково у всех.</remarks>
        private static uint SeedOf(CombatParryMessage message)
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
