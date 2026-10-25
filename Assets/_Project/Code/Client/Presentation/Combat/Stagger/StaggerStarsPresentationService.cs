using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Health;
using FishNet.Managing;
using UnityEngine;
using UnityEngine.Rendering;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Combat.Stagger
{
    public sealed class StaggerStarsPresentationService : IInitializable, IDisposable, ILateTickable
    {
        private const int INITIAL_CAPACITY = 16;
        private const float MIN_BODY_SCALE = 0.65f;
        private const float MAX_BODY_SCALE = 1.75f;

        private readonly int _cullId = Shader.PropertyToID(ShaderPropertyNames.CULL);

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly CombatantViews _views;
        private readonly CombatCatalog _combat;
        private readonly CombatVisualCatalog _visuals;
        private readonly Material _material;
        private readonly List<ICombatantView> _visible;
        private readonly Dictionary<ICombatantView, StaggerStars> _stars = new Dictionary<ICombatantView, StaggerStars>();

        private Mesh _mesh;
        private Material _cubeMaterial;
        private readonly CombatInvisibility _combatInvisibility;
        private readonly StaggerPresentationRules _staggerPresentationRules;
        private readonly StaggerStarMesh _staggerStarMesh;

        public StaggerStarsPresentationService(
            NetworkManager network,
            Contexts contexts,
            CombatantViews views,
            CombatCatalog combat,
            CombatVisualCatalog visuals,
            Material material,
            CombatInvisibility combatInvisibilityDependency,
            StaggerPresentationRules staggerPresentationRulesDependency,
            StaggerStarMesh staggerStarMeshDependency
        )
        {
            _combatInvisibility = combatInvisibilityDependency;
            _staggerPresentationRules = staggerPresentationRulesDependency;
            _staggerStarMesh = staggerStarMeshDependency;
            _visible = new List<ICombatantView>(INITIAL_CAPACITY);
            _network = network;
            _game = contexts.game;
            _views = views;
            _combat = combat;
            _visuals = visuals;
            _material = material;
        }

        public void Initialize()
        {
            _mesh = _staggerStarMesh.Build(_visuals.StaggerStars);
            _cubeMaterial = new Material(_material) { name = "StaggerGoldCube" };
            _cubeMaterial.SetInt(_cullId, (int)CullMode.Back);
            _views.Removed += OnViewRemoved;
        }

        public void Dispose()
        {
            _views.Removed -= OnViewRemoved;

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

            foreach (ICombatantView view in _visible)
                Present(view, tick);
        }

        private void Present(ICombatantView view, uint tick)
        {
            GameEntity combatant = view.ExistsInScene ? _game.GetEntityWithNetworkId(view.NetworkId) : null;
            bool isStaggered = _staggerPresentationRules.IsActiveAt(combatant, tick);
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
            bool isInvisible = _combatInvisibility.IsHidden(combatant, _combat.Definitions, tick);
            float opacity = isInvisible ? visual.InvisibleAlpha : 1f;
            stars.Show(view.VisibleHeadTop, bodyScale, Time.unscaledDeltaTime, opacity);
        }

        private void OnViewRemoved(ICombatantView view)
        {
            if (_stars.Remove(view, out StaggerStars stars))
                stars.Destroy();
        }
    }
}
