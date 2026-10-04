using System;
using System.Collections.Generic;
using FishNet.Managing;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Держит полоску здоровья над каждым недавно ударенным бойцом — игроком или существом.</summary>
    /// <remarks>
    /// Где боец нарисован, говорит его вью; сколько у него здоровья и когда по нему попали — компоненты
    /// его сущности по номеру. Своего кода под вид нет: новое существо получает полоску, просто будучи
    /// бойцом на экране. Полоска заводится при первом показе и уходит вместе с бойцом.
    /// </remarks>
    public sealed class CombatantHealthBarPresentationService : IInitializable, IDisposable, ILateTickable
    {
        private const int INITIAL_CAPACITY = 16;
        private const float BAR_CUBE_SIZE = 1f;
        private const int BAR_CUBE_COUNT = 1;

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly CombatantViews _views;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly FollowCamera _camera;
        private readonly Material _barMaterial;
        private readonly List<ICombatantView> _visible = new List<ICombatantView>(INITIAL_CAPACITY);
        private readonly HashSet<ICombatantView> _present = new HashSet<ICombatantView>();
        private readonly Dictionary<ICombatantView, CombatantHealthBar> _bars = new Dictionary<ICombatantView, CombatantHealthBar>();
        private readonly List<ICombatantView> _gone = new List<ICombatantView>(INITIAL_CAPACITY);

        private Mesh _barCube;

        public CombatantHealthBarPresentationService(
            NetworkManager network,
            Contexts contexts,
            CombatantViews views,
            ActionPresentationCatalog presentationCatalog,
            FollowCamera camera,
            Material barMaterial
        )
        {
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
        }

        public void Dispose()
        {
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
            _present.Clear();

            foreach (ICombatantView view in _visible)
            {
                _present.Add(view);
                Present(view, tick, settings);
            }

            ForgetGoneViews();
        }

        private void Present(ICombatantView view, uint tick, HealthBarSettings settings)
        {
            GameEntity combatant = view.IsAlive ? _game.GetEntityWithNetworkId(view.NetworkId) : null;

            // Своё здоровье — в HUD экрана, полоска над своей головой его бы повторяла.
            bool isShown = view.IsOwner == false && HealthBarRules.IsShownAt(combatant, tick, settings.ShownTicks);
            bool hasBar = _bars.TryGetValue(view, out CombatantHealthBar bar);

            if (isShown == false)
            {
                if (hasBar)
                    bar.Hide();

                return;
            }

            if (hasBar == false)
            {
                bar = new CombatantHealthBar(_barCube, _barMaterial, settings);
                _bars.Add(view, bar);
            }

            Vector3 topOfBody = (Vector3)view.VisibleFeetPosition + Vector3.up * view.Shape.Height;
            bar.Show(topOfBody, HealthBarRules.ShareOf(combatant), _camera.transform);
        }

        private void ForgetGoneViews()
        {
            _gone.Clear();

            foreach (ICombatantView view in _bars.Keys)
            {
                if (_present.Contains(view) == false)
                    _gone.Add(view);
            }

            foreach (ICombatantView view in _gone)
            {
                _bars[view].Destroy();
                _bars.Remove(view);
            }
        }
    }
}
