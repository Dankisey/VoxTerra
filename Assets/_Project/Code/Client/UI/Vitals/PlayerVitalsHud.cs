using System;
using _Project.Code.Client.Net;
using _Project.Code.Shared.Gameplay.Features.Breath;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.UI.Vitals
{
    /// <summary>Отдаёт экрану здоровье и дыхание своего персонажа — из компонентов его сущности.</summary>
    /// <remarks>
    /// Здоровье у владельца предсказанное, дыхание приезжает репликатором: его ведёт сервер. Чужое дыхание
    /// не показывается нигде, свою полоску над головой заменяет этот экран.
    /// </remarks>
    public sealed class PlayerVitalsHud : IInitializable, IDisposable, ITickable
    {
        private const string OBJECT_NAME = "PlayerVitals";
        private const float FULL_SHARE = 1f;

        private readonly NetworkManager _network;
        private readonly GameContext _game;

        private PlayerVitalsView _view;
        private PlayerNetworkBridge _bridge;

        public PlayerVitalsHud(NetworkManager network, Contexts contexts)
        {
            _network = network;
            _game = contexts.game;
        }

        public void Initialize()
        {
            _view = PlayerVitalsView.Create(OBJECT_NAME);
        }

        public void Dispose()
        {
            if (_view == null)
                return;

            Object.Destroy(_view.gameObject);
            _view = null;
        }

        public void Tick()
        {
            if (_view == null)
                return;

            GameEntity player = FindOwnPlayer();
            bool hasHealth = player != null && player.hasHealth && player.health.Max > 0f && player.isDead == false;

            if (hasHealth == false)
            {
                _view.Hide();

                return;
            }

            float healthShare = player.health.Current / player.health.Max;
            int maxBreath = player.hasCombatStats ? BreathRules.MaxTicksOf(player.combatStats.Value) : 0;
            bool hasBreath = player.hasBreath && maxBreath > 0;
            float breathShare = hasBreath ? (float)player.breath.TicksLeft / maxBreath : FULL_SHARE;
            bool isBreathShown = hasBreath && breathShare < FULL_SHARE;

            _view.Show(healthShare, breathShare, isBreathShown);
        }

        private GameEntity FindOwnPlayer()
        {
            bool hasBridge = _network != null && (_bridge != null || OwnedNetworkObjects.TryFind(_network, out _bridge));

            if (hasBridge == false || _bridge == null)
                return null;

            uint networkId = _bridge.NetworkId;

            return networkId == 0u ? null : _game.GetEntityWithNetworkId(networkId);
        }
    }
}
