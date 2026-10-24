using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.UI.DebugOverlay;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Breath;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using FishNet.Managing;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.UI.CombatDebug
{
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
        private readonly PlayerPresentationReader _localPlayer;

        private DebugOverlayView _view;
        private DebugOverlayView _movementView;
        private float _refreshCountdown;

        public CombatDebugOverlay(NetworkManager network, ICombatHistory history, Contexts contexts, CombatCatalog catalog)
        {
            _network = network;
            _history = history;
            _game = contexts.game;
            _definitions = catalog.Definitions;
            _localPlayer = new PlayerPresentationReader(new LocalPlayerEntity(_game), catalog);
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
            if (_localPlayer.HasEntity == false)
            {
                SetWaitingText("waiting for the player object");

                return;
            }

            if (_localPlayer.TryGetSimulationState(out PlayerSimulationState state) == false)
            {
                SetWaitingText("player entity is not predicted yet");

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

        private CombatDebugContext CollectContext()
        {
            uint networkId = _localPlayer.NetworkId;
            uint tick = _network.TimeManager.Tick;
            long pingMilliseconds = (long)_network.TimeManager.RoundTripTime;

            return ReadEntityDiagnostics(networkId, tick, pingMilliseconds, _localPlayer.Abilities);
        }

        private CombatDebugContext ReadEntityDiagnostics(uint networkId, uint tick, long pingMilliseconds, AbilitySlots abilities)
        {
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
            CombatLagCompensationRejectReason rejectReason = _history.LastRejectReason(networkId);

            return new CombatDebugContext(
                tick,
                networkId,
                teamId,
                isPvPEnabled,
                hasTeam,
                pingMilliseconds,
                rejectReason,
                abilities,
                hasStats,
                CombatDamage.DealtMultiplierOf(entity),
                CombatDamage.TakenMultiplierOf(entity),
                modifierCount,
                invulnerableUntilTick,
                parryUntilTick,
                invisibleUntilTick,
                hasEntity && entity.hasBreath ? entity.breath.TicksLeft : NO_BREATH,
                hasEntity && entity.hasCombatStats ? BreathRules.MaxTicksOf(entity.combatStats.Value) : 0,
                hasEntity && entity.hasCombatStatuses ? entity.combatStatuses.Value.Count : 0
            );
        }
    }
}
