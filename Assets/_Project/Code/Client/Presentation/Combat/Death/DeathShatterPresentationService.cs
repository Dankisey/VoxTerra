using _Project.Code.Client.Presentation.Characters.Rig;
using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Scatter;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World;
using UnityEngine;
using Zenject;
using _Project.Code.Client.Presentation.Combat;

namespace _Project.Code.Client.Presentation.Combat.Death
{
    public sealed class DeathShatterPresentationService : IInitializable, IDisposable, ILateTickable
    {
        private const int INITIAL_CAPACITY = 16;
        private const uint NO_NETWORK_ID = 0u;
        private const uint SEED_MULTIPLIER = 2654435761u;
        private const float STANDARD_BODY_SCALE = 1f;

        private readonly GameContext _game;
        private readonly CombatantViews _views;
        private readonly CombatVisualCatalog _visuals;
        private readonly Material _bodyMaterial;
        private readonly ScatterCubeMover _mover;
        private readonly BodyShatterer _shatterer;
        private readonly Dictionary<ICombatantView, CombatantBodyHider> _hiders = new Dictionary<ICombatantView, CombatantBodyHider>();
        private readonly List<ICombatantView> _visible;
        private readonly Dictionary<ICombatantView, bool> _deadByView = new Dictionary<ICombatantView, bool>();
        private readonly List<MeshRenderer> _parts = new List<MeshRenderer>();
        private readonly List<ScatterCube> _cubes = new List<ScatterCube>();
        private readonly List<VoxelScatter> _shatters = new List<VoxelScatter>();

        private uint _shatterCount;
        private readonly CharacterRigConstants _characterRigConstants;
        private readonly CombatantDeathRules _combatantDeathRules;
        private readonly ScatterLaunch _scatterLaunch;
        private readonly SeededFraction _seededFraction;

        public DeathShatterPresentationService(
            Contexts contexts,
            CombatantViews views,
            CombatVisualCatalog visuals,
            IWorld world,
            Material bodyMaterial,
            CharacterRigConstants characterRigConstantsDependency,
            CombatantDeathRules combatantDeathRulesDependency,
            ScatterLaunch scatterLaunchDependency,
            SeededFraction seededFractionDependency,
            ColorGroupPainter colorGroupPainter
        )
        {
            _characterRigConstants = characterRigConstantsDependency;
            _combatantDeathRules = combatantDeathRulesDependency;
            _scatterLaunch = scatterLaunchDependency;
            _seededFraction = seededFractionDependency;
            _visible = new List<ICombatantView>(INITIAL_CAPACITY);
            _shatterer = new BodyShatterer(scatterLaunchDependency: _scatterLaunch, seededFractionDependency: _seededFraction, colorGroupPainter: colorGroupPainter);
            _game = contexts.game;
            _views = views;
            _visuals = visuals;
            _bodyMaterial = bodyMaterial;
            _mover = new ScatterCubeMover(world, visuals.DeathShatter.Motion);
        }

        public void Initialize()
        {
            _views.Removed += OnViewRemoved;
        }

        public void Dispose()
        {
            _views.Removed -= OnViewRemoved;

            foreach (VoxelScatter shatter in _shatters)
                shatter.Destroy();

            _shatters.Clear();
            _deadByView.Clear();

            foreach (CombatantBodyHider hider in _hiders.Values)
                hider.Destroy();

            _hiders.Clear();
        }

        public void LateTick()
        {
            _views.CollectInto(_visible);

            foreach (ICombatantView view in _visible)
                Present(view);

            AdvanceShatters(Time.deltaTime);
        }

        private void Present(ICombatantView view)
        {
            if (view.ExistsInScene == false)
                return;

            uint networkId = view.NetworkId;
            GameEntity combatant = networkId == NO_NETWORK_ID ? null : _game.GetEntityWithNetworkId(networkId);
            bool isStateKnown = combatant != null || view.IsOwner;

            if (isStateKnown == false)
                return;

            bool isDead = _combatantDeathRules.IsDead(combatant);
            bool wasSeen = _deadByView.TryGetValue(view, out bool wasDead);
            _deadByView[view] = isDead;

            if (isDead == false)
            {
                if (wasDead && _hiders.TryGetValue(view, out CombatantBodyHider hider))
                    hider.Show();

                return;
            }

            bool hasJustDied = wasSeen && wasDead == false;

            if (hasJustDied)
                Shatter(view);

            HiderOf(view).Hide();
        }

        private void Shatter(ICombatantView view)
        {
            view.RenderParts.CollectMeshesInto(_parts);
            uint seed = view.NetworkId * SEED_MULTIPLIER + _shatterCount;
            _shatterCount++;
            _shatterer.Shatter(_parts, _bodyMaterial, _visuals.DeathShatter, BodyScaleOf(view), seed, _cubes);

            if (_cubes.Count == 0)
                return;

            _shatters.Add(new VoxelScatter(_cubes, _mover, _visuals.DeathShatter.Motion, _bodyMaterial));
        }

        private float BodyScaleOf(ICombatantView view)
        {
            float scale = _characterRigConstants.ScaleFor(view.Shape.Height);

            return Mathf.Clamp(scale, STANDARD_BODY_SCALE, _visuals.DeathShatter.MaxBodyScale);
        }

        private CombatantBodyHider HiderOf(ICombatantView view)
        {
            if (_hiders.TryGetValue(view, out CombatantBodyHider hider))
                return hider;

            hider = new CombatantBodyHider(view.RenderParts);
            _hiders.Add(view, hider);

            return hider;
        }

        private void AdvanceShatters(float deltaTime)
        {
            for (int index = _shatters.Count - 1; index >= 0; index--)
            {
                _shatters[index].Advance(deltaTime);
                bool isGone = _shatters[index].IsFinished;

                if (isGone == false)
                    continue;

                _shatters[index].Destroy();
                _shatters.RemoveAt(index);
            }
        }

        private void OnViewRemoved(ICombatantView view)
        {
            _deadByView.Remove(view);

            if (_hiders.Remove(view, out CombatantBodyHider hider))
                hider.Destroy();
        }
    }
}
