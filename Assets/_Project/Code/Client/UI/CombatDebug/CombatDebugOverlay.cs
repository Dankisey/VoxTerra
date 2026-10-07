using System;
using _Project.Code.Client.Net;
using _Project.Code.Client.UI.DebugOverlay;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Breath;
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
    /// Сторона, статусы и статы — компоненты сущности: у чистого клиента их привозит репликатор.
    /// Модификаторы статов и причина отказа лаг-компенсации есть только там, где в процессе крутится
    /// сервер; у чистого клиента там прочерк.
    /// </remarks>
    public sealed class CombatDebugOverlay : IInitializable, ITickable, IDisposable
    {
        private const string OBJECT_NAME = "CombatDebugOverlay";
        private const string MOVEMENT_OBJECT_NAME = "MovementDebugOverlay";
        private const int WIDTH = 400;
        private const float REFRESH_INTERVAL_SECONDS = 0.1f;
        private const uint NO_TICK = 0u;
        private const byte NO_TEAM = 0;
        private const int NO_BREATH = -1;

        private readonly NetworkManager _network;
        private readonly ICombatHistory _history;
        private readonly GameContext _game;
        private readonly CombatCatalogData _definitions;

        private DebugOverlayView _view;
        private DebugOverlayView _movementView;
        private PlayerNetworkBridge _bridge;
        private float _refreshCountdown;

        public CombatDebugOverlay(NetworkManager network, ICombatHistory history, Contexts contexts, CombatCatalog catalog)
        {
            _network = network;
            _history = history;
            _game = contexts.game;
            _definitions = catalog.Definitions;
        }

        public void Initialize()
        {
            _view = DebugOverlayView.Create(OBJECT_NAME, CombatDebugText.COMBAT_LINE_COUNT, WIDTH, DebugOverlayCorner.TopRight);
            _movementView = DebugOverlayView.Create(MOVEMENT_OBJECT_NAME, CombatDebugText.MOVEMENT_LINE_COUNT, WIDTH, DebugOverlayCorner.BottomRight);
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
            RefreshText();
        }

        public void Dispose()
        {
            if (_view != null)
                Object.Destroy(_view.gameObject);

            if (_movementView != null)
                Object.Destroy(_movementView.gameObject);
        }

        private void ToggleOnKey()
        {
            Keyboard keyboard = Keyboard.current;
            bool isTogglePressed = keyboard != null && keyboard.f8Key.wasPressedThisFrame;

            if (isTogglePressed == false)
                return;

            _view.Toggle();
            _movementView.Toggle();
            _refreshCountdown = 0f;
        }

        private void RefreshText()
        {
            bool hasBridge = _bridge != null || OwnedNetworkObjects.TryFind(_network, out _bridge);

            if (hasBridge == false)
            {
                SetWaitingText("waiting for the player object");

                return;
            }

            if (_bridge.TryGetSimulationState(out PlayerSimulationState state) == false)
            {
                SetWaitingText("player object has no entity yet");

                return;
            }

            CombatDebugContext context = CollectContext();
            _view.SetText(CombatDebugText.BuildCombat(state, context));
            _movementView.SetText(CombatDebugText.BuildMovement(state, context));
        }

        private void SetWaitingText(string text)
        {
            _view.SetText(text);
            _movementView.SetText(text);
        }

        /// <remarks>
        /// Окна неуязвимости, парирования и невидимости выводятся из статусов сущности теми же
        /// функциями, что у сервера: у хоста это серверная сущность, у клиента — зеркало.
        /// </remarks>
        private CombatDebugContext CollectContext()
        {
            uint networkId = _bridge.NetworkId;
            GameEntity entity = networkId == 0u ? null : _game.GetEntityWithNetworkId(networkId);
            bool hasEntity = entity != null && entity.isEnabled;
            bool hasTeam = hasEntity && entity.hasTeamId;
            byte teamId = hasTeam ? entity.teamId.Value : NO_TEAM;
            bool isPvPEnabled = hasEntity && entity.hasPvPEnabled && entity.pvPEnabled.Value;
            bool hasStats = hasEntity && entity.hasCombatStats;
            bool hasModifiers = entity != null && entity.hasCombatStatModifiers;
            int? modifierCount = hasModifiers ? entity.combatStatModifiers.Value.Count : (int?)null;
            uint invulnerableUntilTick = hasEntity ? CombatInvulnerability.UntilTick(entity, _definitions) : NO_TICK;
            uint parryUntilTick = hasEntity ? ParryWindowRules.UntilTick(entity, _definitions) : NO_TICK;
            uint invisibleUntilTick = hasEntity ? CombatInvisibility.UntilTick(entity, _definitions) : NO_TICK;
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
                invulnerableUntilTick,
                parryUntilTick,
                invisibleUntilTick,
                hasEntity && entity.hasBreath ? entity.breath.TicksLeft : NO_BREATH,
                hasEntity && entity.hasCombatStats ? BreathRules.MaxTicksOf(entity.combatStats.Value) : 0
            );
        }
    }
}
