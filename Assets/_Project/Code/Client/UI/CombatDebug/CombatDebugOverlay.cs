using System;
using _Project.Code.Client.Net;
using _Project.Code.Client.UI.DebugOverlay;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.UI.CombatDebug
{
    /// <summary>
    /// Показывает боевое состояние своего игрока: здоровье, ресурсы, действие, режим,
    /// команду и то, что сервер сделал с последним заявленным тиком. Клавиша F8.
    /// </summary>
    /// <remarks>
    /// Оверлей отвечает на один вопрос — «почему удар не прошёл». Ответ на него не виден
    /// на экране: фаза действия, окно буфера ввода, кадры неуязвимости и причина отказа
    /// лаг-компенсации — это числа, и без них разбор превращается в гадание.
    ///
    /// <b>Числа берутся из того же снимка, что едет в reconcile</b>
    /// (<see cref="PlayerNetworkBridge.TryGetSimulationState"/>), а не собираются заново
    /// по компонентам. Второй сборщик рано или поздно разъедется с первым, и отладка
    /// начнёт врать ровно там, где на неё смотрят. Сам текст считает
    /// <see cref="CombatDebugText"/>, здесь остаётся только поиск своего объекта,
    /// клавиша и обновление.
    ///
    /// <b>Статы читаются с сущности, а не из снимка.</b> В reconcile они не едут, и слать
    /// их ради отладки дороже, чем это стоит, — поэтому строка статов живёт на тех же
    /// правах, что причина отказа ниже: она есть там, где есть сущность с посчитанными
    /// статами, то есть на хосте и в редакторе. Нужна она затем, что клич и метка не
    /// заводят статуса и не трогают здоровье: снаружи у них нет ни одного признака.
    ///
    /// <b>Причина отказа лаг-компенсации видна только там, где в этом же процессе крутится
    /// сервер</b> — то есть на хосте и в редакторе. У чистого клиента история пуста, и там
    /// всегда прочерк: сервер её по сети не рассылает, а лишний пакет ради отладки дороже,
    /// чем это стоит.
    /// </remarks>
    public sealed class CombatDebugOverlay : IInitializable, ITickable, IDisposable
    {
        private const string OBJECT_NAME = "CombatDebugOverlay";
        private const int WIDTH = 700;

        /// <summary>Как часто пересобирается текст: быстрее глазами всё равно не читается.</summary>
        private const float REFRESH_INTERVAL_SECONDS = 0.1f;

        private readonly NetworkManager _network;
        private readonly ICombatHistory _history;
        private readonly GameContext _game;

        private DebugOverlayView _view;
        private PlayerNetworkBridge _bridge;
        private float _refreshCountdown;

        public CombatDebugOverlay(NetworkManager network, ICombatHistory history, Contexts contexts)
        {
            _network = network;
            _history = history;
            _game = contexts.game;
        }

        public void Initialize()
        {
            _view = DebugOverlayView.Create(
                OBJECT_NAME,
                CombatDebugText.LINE_COUNT,
                WIDTH,
                DebugOverlayCorner.TopRight);
        }

        public void Tick()
        {
            ToggleOnKey();

            if (_view.IsVisible == false)
                return;

            _refreshCountdown -= Time.unscaledDeltaTime;

            if (_refreshCountdown > 0f)
                return;

            _refreshCountdown = REFRESH_INTERVAL_SECONDS;
            _view.SetText(BuildText());
        }

        public void Dispose()
        {
            if (_view != null)
                UnityEngine.Object.Destroy(_view.gameObject);
        }

        private void ToggleOnKey()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return;

            if (keyboard.f8Key.wasPressedThisFrame == false)
                return;

            _view.Toggle();
            _refreshCountdown = 0f;
        }

        private string BuildText()
        {
            if (_bridge == null && OwnedNetworkObjects.TryFind(_network, out _bridge) == false)
                return "waiting for the player object";

            if (_bridge.TryGetSimulationState(out PlayerSimulationState state) == false)
                return "player object has no entity yet";

            return CombatDebugText.Build(state, ContextOf());
        }

        private CombatDebugContext ContextOf()
        {
            uint networkId = _bridge.NetworkId;
            bool hasTeam = _bridge.TryGetTeam(out byte teamId, out bool isPvPEnabled);
            GameEntity entity = networkId == 0u ? null : _game.GetEntityWithNetworkId(networkId);
            bool hasStats = entity != null && entity.hasCombatStats;
            CombatStatBuffer stats = hasStats ? entity.combatStats.Value : default(CombatStatBuffer);
            int modifiers = entity != null && entity.hasCombatStatModifiers ? entity.combatStatModifiers.Value.Count : 0;
            // Оба окна берутся с моста, а не с сущности: у чистого клиента сущность есть,
            // но эффекты на ней не живут — их считает сервер. Мост же везёт оба числа
            // всем, и на хосте они те же самые.
            uint untouchableUntilTick = _bridge.InvulnerableUntilTick;
            uint parryUntilTick = _bridge.ParryUntilTick;
            uint invisibleUntilTick = _bridge.InvisibleUntilTick;

            return new CombatDebugContext(
                _network.TimeManager.Tick,
                networkId,
                teamId,
                isPvPEnabled,
                hasTeam,
                (long)_network.TimeManager.RoundTripTime,
                _history.LastRejectReason(networkId),
                _bridge.Abilities,
                hasStats,
                stats.MultiplierOf(CombatStatKind.DamageDealt),
                stats.MultiplierOf(CombatStatKind.DamageTaken),
                modifiers,
                untouchableUntilTick,
                parryUntilTick,
                invisibleUntilTick);
        }
    }
}
