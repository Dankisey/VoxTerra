using System;
using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using FishNet.Managing;
using UnityEngine;
using UnityEngine.Rendering;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Показывает звёзды ошеломления над игроками и мобами по их компонентам.</summary>
    public sealed class StaggerStarsPresentationService : IInitializable, IDisposable, ILateTickable
    {
        private const int INITIAL_CAPACITY = 16;
        private const float MIN_BODY_SCALE = 0.65f;
        private const float MAX_BODY_SCALE = 1.75f;

        private static readonly int _cullId = Shader.PropertyToID("_Cull");

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly CombatantViews _views;
        private readonly CombatCatalog _combat;
        private readonly CombatVisualCatalog _visuals;
        private readonly Material _material;
        private readonly List<ICombatantView> _visible = new List<ICombatantView>(INITIAL_CAPACITY);
        private readonly HashSet<ICombatantView> _present = new HashSet<ICombatantView>();
        private readonly Dictionary<ICombatantView, StaggerStars> _stars = new Dictionary<ICombatantView, StaggerStars>();
        private readonly List<ICombatantView> _gone = new List<ICombatantView>(INITIAL_CAPACITY);

        private Mesh _mesh;
        private Material _cubeMaterial;

        public StaggerStarsPresentationService(
            NetworkManager network,
            Contexts contexts,
            CombatantViews views,
            CombatCatalog combat,
            CombatVisualCatalog visuals,
            Material material
        )
        {
            _network = network;
            _game = contexts.game;
            _views = views;
            _combat = combat;
            _visuals = visuals;
            _material = material;
        }

        public void Initialize()
        {
            _mesh = StaggerStarMesh.Build(_visuals.StaggerStars);
            // Замкнутый куб рисует только лицевые грани; лента следа остаётся двусторонней.
            _cubeMaterial = new Material(_material) { name = "StaggerGoldCube" };
            _cubeMaterial.SetInt(_cullId, (int)CullMode.Back);
        }

        public void Dispose()
        {
            foreach (StaggerStars stars in _stars.Values)
                stars.Destroy();

            _stars.Clear();

            if (_mesh != null)
                Object.Destroy(_mesh);

            if (_cubeMaterial != null)
                Object.Destroy(_cubeMaterial);
        }

        public void LateTick()
        {
            uint tick = _network.TimeManager.Tick;
            _views.CollectInto(_visible);
            _present.Clear();

            foreach (ICombatantView view in _visible)
            {
                _present.Add(view);
                Present(view, tick);
            }

            ForgetGoneViews();
        }

        private void Present(ICombatantView view, uint tick)
        {
            GameEntity combatant = view.ExistsInScene ? _game.GetEntityWithNetworkId(view.NetworkId) : null;
            bool isStaggered = StaggerPresentationRules.IsActiveAt(view, combatant, tick);
            bool hasStars = _stars.TryGetValue(view, out StaggerStars stars);

            if (isStaggered == false)
            {
                if (hasStars)
                    stars.Hide();

                return;
            }

            StaggerStarsVisual visual = _visuals.StaggerStars;

            if (hasStars == false)
            {
                stars = new StaggerStars(_mesh, _cubeMaterial, _material, visual);
                _stars.Add(view, stars);
            }

            float bodyScale = Mathf.Clamp(view.Shape.Height / CharacterRigConstants.SHAPE_HEIGHT, MIN_BODY_SCALE, MAX_BODY_SCALE);
            bool isInvisible = CombatInvisibility.IsHidden(combatant, _combat.Definitions, tick);
            float opacity = isInvisible ? visual.InvisibleAlpha : 1f;
            stars.Show(view.VisibleHeadTop, bodyScale, Time.unscaledDeltaTime, opacity);
        }

        private void ForgetGoneViews()
        {
            _gone.Clear();

            foreach (ICombatantView view in _stars.Keys)
            {
                if (_present.Contains(view) == false)
                    _gone.Add(view);
            }

            foreach (ICombatantView view in _gone)
            {
                _stars[view].Destroy();
                _stars.Remove(view);
            }
        }
    }
}
