using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Показывает удавшееся парирование вспышкой жёлтых искр.</summary>
    /// <remarks>
    /// <b>Зачем это нужно.</b> Погашенный удар на экране неотличим от промаха атакующего:
    /// урона нет, цифры нет, обводка окна к этому моменту уже погасла — окно израсходовано
    /// тем же ударом. Без вспышки выучить механику нечем.
    ///
    /// Решает здесь только сервер: сообщение приезжает разовым broadcast'ом, как подтверждение
    /// урона. Предсказывать парирование клиенту нечем — он не знает ни чужого удара, ни того,
    /// попал ли тот в окно.
    ///
    /// Своей симуляции у вспышки нет: она живёт заданный срок и убирается сама.
    ///
    /// <b>Сервис отвечает не только за искры, но и за отдачу атакующему.</b> Прерывание гасит
    /// его удар в тот же тик, в который тот попал в окно: поза пропадает с экрана на середине
    /// замаха, и снаружи это читается как «ничего не произошло, но что-то сверкнуло». Тело
    /// атакующего поэтому дёргается назад тем же движением, каким дёргается от урона, и он
    /// получает тот же hit-stop — это единственное, что говорит ему, что удар отбили.
    /// </remarks>
    public sealed class ParrySparkPresentationService : IInitializable, IDisposable, ITickable
    {
        private readonly NetworkManager _network;
        private readonly CombatVisualCatalog _catalog;
        private readonly CharacterViewRegistry _characters;
        private readonly CombatAnimationCatalog _presentationCatalog;
        private readonly Material _material;
        private readonly List<SparkBurst> _bursts = new List<SparkBurst>();
        private readonly HashSet<long> _shown = new HashSet<long>();
        private readonly Queue<long> _order = new Queue<long>();

        /// <summary>Ниже этого расстояния направление отдачи считать не из чего.</summary>
        private const float MIN_DIRECTION = 0.0001f;

        /// <summary>Сколько показанных вспышек помним, чтобы узнать их подтверждение.</summary>
        private const int MEMORY_CAPACITY = 64;

        private Mesh _mesh;

        public ParrySparkPresentationService(
            NetworkManager network,
            CombatVisualCatalog catalog,
            CharacterViewRegistry characters,
            CombatAnimationCatalog presentationCatalog,
            Material material)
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
            _shown.Clear();
            _order.Clear();

            if (_mesh == null)
                return;

            UnityEngine.Object.Destroy(_mesh);
            _mesh = null;
        }

        public void Tick()
        {
            float deltaTime = Time.unscaledDeltaTime;

            if (deltaTime <= 0f)
                return;

            for (int index = _bursts.Count - 1; index >= 0; index--)
            {
                if (_bursts[index].Advance(deltaTime) == false)
                    continue;

                _bursts[index].Destroy();
                _bursts.RemoveAt(index);
            }
        }

        private void OnParryReceived(CombatParryMessage message, Channel channel)
        {
            Present(message);
        }

        /// <summary>
        /// Показывает отбитый удар владельцу немедленно, не дожидаясь ответа сервера.
        /// </summary>
        /// <remarks>
        /// Окно парирования цели едет зрителям полем моста, поэтому атакующий знает про него
        /// ровно то же, что сервер, и решает косметику сам — как он уже делает с попаданием
        /// катаны. Без этого весь отбитый удар (искры, отдача, hit-stop) приезжал к клиенту
        /// спустя круг сети, и удар по защите ощущался как удар в пустоту.
        ///
        /// Исход при этом не решается: сервер всё равно пришлёт своё сообщение, и если
        /// предсказание ошиблось, вспышка будет лишней — ровно та же цена, что у предсказанного
        /// попадания катаны.
        /// </remarks>
        public void PredictParry(CombatParryMessage message)
        {
            Present(message);
        }

        private void Present(CombatParryMessage message)
        {
            if (ShouldPresent(message) == false)
                return;

            Recoil(message);

            SparkVisual visual = _catalog.ParrySparks;

            if (visual == null || visual.Count <= 0)
                return;

            if (_mesh == null)
                _mesh = SparkMesh.Cube(visual.CubeSize);

            // Зерно берётся из обоих участников: две встречи разных пар выглядят по-разному,
            // а одна и та же — одинаково у всех, кто её видит.
            uint seed = message.TargetNetworkId * 2654435761u + message.SourceNetworkId;

            _bursts.Add(new SparkBurst(message.Position, seed, visual, _mesh, _material));
        }

        /// <summary>Отбрасывает атакующего назад и глушит ему кадр: его удар только что погасили.</summary>
        /// <remarks>
        /// Движение берётся то же, что у реакции на урон, и это не экономия: отбитый удар —
        /// такой же толчок в тело, и второе движение под него означало бы два разных языка
        /// для одного события. <b>Красной вспышки при этом нет:</b> красный означает «мне прошёл
        /// урон», а урон здесь погашен. Направление — от парировавшего к атакующему, то есть наружу
        /// от места встречи клинков.
        /// </remarks>
        private void Recoil(CombatParryMessage message)
        {
            if (_characters == null || _presentationCatalog == null)
                return;

            if (_characters.TryGetByNetworkId(message.SourceNetworkId, out CharacterView attacker) == false)
                return;

            Vector3 direction = Vector3.forward;

            if (_characters.TryGetByNetworkId(message.TargetNetworkId, out CharacterView target))
            {
                Vector3 offset = (Vector3)attacker.FeetPosition - (Vector3)target.FeetPosition;
                offset.y = 0f;

                if (offset.sqrMagnitude > MIN_DIRECTION)
                    direction = offset.normalized;
            }

            float now = Time.unscaledTime;
            CombatFeedbackSettings settings = _presentationCatalog.Feedback;

            attacker.ApplyPushReaction(direction, now, settings);

            if (attacker.IsOwner)
                attacker.ApplyHitStop(now, settings.HitStopSeconds);
        }

        /// <summary>Не даёт подтверждению повторить уже показанную вспышку.</summary>
        /// <remarks>
        /// Ключ — те же три числа, которыми событие описано целиком: кто парировал, кто бил
        /// и в каком тике. Тик берётся из удара, а не из момента доставки, поэтому предсказание
        /// владельца и подтверждение сервера сходятся.
        /// </remarks>
        private bool ShouldPresent(CombatParryMessage message)
        {
            long key = ((long)message.TargetNetworkId << 40)
                ^ ((long)message.SourceNetworkId << 20)
                ^ message.OriginalTick;

            if (_shown.Add(key) == false)
                return false;

            _order.Enqueue(key);

            while (_order.Count > MEMORY_CAPACITY)
                _shown.Remove(_order.Dequeue());

            return true;
        }

        private void DestroyBursts()
        {
            for (int index = 0; index < _bursts.Count; index++)
                _bursts[index].Destroy();

            _bursts.Clear();
        }
    }
}
