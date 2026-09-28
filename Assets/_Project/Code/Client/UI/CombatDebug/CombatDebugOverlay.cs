using System;
using _Project.Code.Client.Net;
using _Project.Code.Client.UI.DebugOverlay;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.UI.CombatDebug
{
    /// <summary>F8: боевое состояние своего игрока — ответ на вопрос «почему удар не прошёл».</summary>
    /// <remarks>
    /// Числа берутся из того же снимка, что едет в reconcile: второй сборщик разъехался бы с первым.
    /// Множители урона видны везде — клиенту они приезжают полями моста. Модификаторы статов и причина
    /// отказа лаг-компенсации есть только там, где в процессе крутится сервер; у чистого клиента там прочерк.
    /// </remarks>
    public sealed class CombatDebugOverlay : IInitializable, ITickable, IDisposable
    {
        private const string OBJECT_NAME = "CombatDebugOverlay";
        private const int WIDTH = 700;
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
            _view = DebugOverlayView.Create(OBJECT_NAME, CombatDebugText.LINE_COUNT, WIDTH, DebugOverlayCorner.TopRight);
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
                Object.Destroy(_view.gameObject);
        }

        private void ToggleOnKey()
        {
            Keyboard keyboard = Keyboard.current;
            bool isTogglePressed = keyboard != null && keyboard.f8Key.wasPressedThisFrame;

            if (isTogglePressed == false)
                return;

            _view.Toggle();
            _refreshCountdown = 0f;
        }

        private string BuildText()
        {
            bool hasBridge = _bridge != null || OwnedNetworkObjects.TryFind(_network, out _bridge);

            if (hasBridge == false)
                return "waiting for the player object";

            if (_bridge.TryGetSimulationState(out PlayerSimulationState state) == false)
                return "player object has no entity yet";

            return CombatDebugText.Build(state, CollectContext());
        }

        /// <remarks>
        /// Окна неуязвимости, парирования и невидимости берутся с моста, а не с сущности:
        /// у чистого клиента эффекты на сущности не живут, а мост везёт их всем.
        /// </remarks>
        private CombatDebugContext CollectContext()
        {
            uint networkId = _bridge.NetworkId;
            bool hasTeam = _bridge.TryGetTeam(out byte teamId, out bool isPvPEnabled);
            GameEntity entity = networkId == 0u ? null : _game.GetEntityWithNetworkId(networkId);

            // У хоста статы лежат в сущности, у чистого клиента множители приезжают полями моста в зеркало.
            bool hasStats = entity != null && (entity.hasCombatStats || entity.hasSyncedDamageMultipliers);
            bool hasModifiers = entity != null && entity.hasCombatStatModifiers;
            int? modifierCount = hasModifiers ? entity.combatStatModifiers.Value.Count : (int?)null;
            long pingMilliseconds = (long)_network.TimeManager.RoundTripTime;
            CombatLagCompensationRejectReason rejectReason = _history.LastRejectReason(networkId);

            return new CombatDebugContext(
                _network.TimeManager.Tick,
                networkId,
                teamId,
                isPvPEnabled,
                hasTeam,
                pingMilliseconds,
                rejectReason,
                _bridge.Abilities,
                hasStats,
                CombatDamage.DealtMultiplierOf(entity),
                CombatDamage.TakenMultiplierOf(entity),
                modifierCount,
                _bridge.InvulnerableUntilTick,
                _bridge.ParryUntilTick,
                _bridge.InvisibleUntilTick
            );
        }
    }
}
