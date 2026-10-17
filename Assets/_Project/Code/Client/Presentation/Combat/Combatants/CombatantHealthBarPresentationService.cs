using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Mobs;
using FishNet.Managing;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    /// <summary>Держит полоску здоровья над каждым недавно ударенным бойцом — игроком или существом.</summary>
    public sealed class CombatantHealthBarPresentationService : IInitializable, IDisposable, ILateTickable
    {
        private const int INITIAL_CAPACITY = 16;
        private const float BAR_CUBE_SIZE = 1f;
        private const int BAR_CUBE_COUNT = 1;

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly CombatantViews _views;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly MobVisualCatalog _mobVisuals;
        private readonly FollowCamera _camera;
        private readonly Material _barMaterial;
        private readonly List<ICombatantView> _visible = new List<ICombatantView>(INITIAL_CAPACITY);
        private readonly Dictionary<ICombatantView, CombatantHealthBar> _bars = new Dictionary<ICombatantView, CombatantHealthBar>();

        private Mesh _barCube;

        public CombatantHealthBarPresentationService(
            NetworkManager network,
            Contexts contexts,
            CombatantViews views,
            ActionPresentationCatalog presentationCatalog,
            MobVisualCatalog mobVisuals,
            FollowCamera camera,
            Material barMaterial
        )
        {
            _mobVisuals = mobVisuals;
            _network = network;
            _game = contexts.game;
            _views = views;
            _presentationCatalog = presentationCatalog;
            _camera = camera;
            _barMaterial = barMaterial;
        }

        public void Initialize()
        {
            CubeMeshBuilder cube = new CubeMeshBuilder(BAR_CUBE_COUNT);
            cube.AddCube(Vector3.zero, BAR_CUBE_SIZE, Color.white);
            _barCube = cube.Build("CombatantHealthBarCube");
            _views.Removed += OnViewRemoved;
        }

        public void Dispose()
        {
            _views.Removed -= OnViewRemoved;

            foreach (CombatantHealthBar bar in _bars.Values)
                bar.Destroy();

            _bars.Clear();

            if (_barCube != null)
                Object.Destroy(_barCube);
        }

        public void LateTick()
        {
            uint tick = _network.TimeManager.Tick;
            HealthBarSettings settings = _presentationCatalog.Feedback.HealthBar;

            _views.CollectInto(_visible);

            foreach (ICombatantView view in _visible)
                Present(view, tick, settings);
        }

        private void Present(ICombatantView view, uint tick, HealthBarSettings settings)
        {
            GameEntity combatant = view.ExistsInScene ? _game.GetEntityWithNetworkId(view.NetworkId) : null;

            MobHealthBarLook look = LookOf(combatant);
            bool isRecentlyHit = HealthBarRules.IsShownAt(combatant, tick, settings.ShownTicks);
            bool staysWounded = look.StaysWhileWounded && HealthBarRules.IsWounded(combatant);

            // Своё здоровье — в HUD экрана, полоска над своей головой его бы повторяла.
            bool isShown = view.IsOwner == false && (isRecentlyHit || staysWounded);
            bool hasBar = _bars.TryGetValue(view, out CombatantHealthBar bar);

            if (isShown == false)
            {
                if (hasBar)
                    bar.Hide();

                return;
            }

            if (hasBar == false)
            {
                bar = new CombatantHealthBar(_barCube, _barMaterial, settings, look.Scale);
                _bars.Add(view, bar);
            }

            Vector3 topOfBody = (Vector3)view.VisibleFeetPosition + Vector3.up * view.Shape.Height;
            bar.Show(topOfBody, HealthBarRules.ShareOf(combatant), _camera.transform);
        }

        private MobHealthBarLook LookOf(GameEntity combatant)
        {
            bool isMob = combatant != null && combatant.hasMobSpeciesId;

            return isMob ? _mobVisuals.HealthBarOf(combatant.mobSpeciesId.Value) : MobHealthBarLook.Ordinary;
        }

        private void OnViewRemoved(ICombatantView view)
        {
            if (_bars.Remove(view, out CombatantHealthBar bar))
                bar.Destroy();
        }
    }
}
