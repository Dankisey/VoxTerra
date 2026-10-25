using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.UI.Screens;
using _Project.Code.Shared.Gameplay.Features.Breath;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.UI.Vitals
{
    public sealed class PlayerVitalsHud : IInitializable, IDisposable, ITickable
    {
        private const string OBJECT_NAME = "PlayerVitals";
        private const float FULL_SHARE = 1f;

        private readonly LocalPlayerEntity _localPlayer;

        private PlayerVitalsView _view;
        private readonly BreathRules _breathRules;
        private readonly PlayerVitalsViewFactory _playerVitalsViewFactory;
        private readonly MenuScreenStack _screens;

        public PlayerVitalsHud(Contexts contexts, BreathRules breathRulesDependency, PlayerVitalsViewFactory playerVitalsViewFactoryDependency, MenuScreenStack screens)
        {
            _screens = screens;
            _breathRules = breathRulesDependency;
            _playerVitalsViewFactory = playerVitalsViewFactoryDependency;
            _localPlayer = new LocalPlayerEntity(contexts.game);
        }

        public void Initialize()
        {
            _view = _playerVitalsViewFactory.Create(OBJECT_NAME);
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

            GameEntity player = _localPlayer.Entity;
            bool hasHealth = player != null && player.isEnabled && player.hasHealth && player.health.Max > 0f && player.isDead == false;

            // IMGUI always draws above UI Toolkit, so the bar hides while a menu is open.
            if (hasHealth == false || _screens.IsEmpty == false)
            {
                _view.Hide();

                return;
            }

            float healthShare = player.health.Current / player.health.Max;
            int maxBreath = player.hasCombatStats ? _breathRules.MaxTicksOf(player.combatStats.Value) : 0;
            bool hasBreath = player.hasBreath && maxBreath > 0;
            float breathShare = hasBreath ? (float)player.breath.TicksLeft / maxBreath : FULL_SHARE;
            bool isBreathShown = hasBreath && breathShare < FULL_SHARE;

            _view.Show(healthShare, breathShare, isBreathShown);
        }
    }
}
