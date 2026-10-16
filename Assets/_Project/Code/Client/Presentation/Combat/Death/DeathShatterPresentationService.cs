using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.World;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat.Death
{
    /// <summary>Рассыпает умершего бойца на кубики цвета его тела и прячет тело, пока он мёртв.</summary>
    public sealed class DeathShatterPresentationService : IInitializable, IDisposable, ILateTickable
    {
        private const int INITIAL_CAPACITY = 16;
        private const uint NO_NETWORK_ID = 0u;
        private const uint SEED_MULTIPLIER = 2654435761u;

        private readonly GameContext _game;
        private readonly CombatantViews _views;
        private readonly CombatVisualCatalog _visuals;
        private readonly Material _bodyMaterial;
        private readonly ShatterCubeMover _mover;
        private readonly BodyShatterer _shatterer = new BodyShatterer();
        private readonly Dictionary<ICombatantView, CombatantBodyHider> _hiders = new Dictionary<ICombatantView, CombatantBodyHider>();
        private readonly List<ICombatantView> _visible = new List<ICombatantView>(INITIAL_CAPACITY);
        private readonly Dictionary<ICombatantView, bool> _deadByView = new Dictionary<ICombatantView, bool>();
        private readonly List<MeshRenderer> _parts = new List<MeshRenderer>();
        private readonly List<ShatterCube> _cubes = new List<ShatterCube>();
        private readonly List<DeathShatter> _shatters = new List<DeathShatter>();

        private uint _shatterCount;

        public DeathShatterPresentationService(
            Contexts contexts,
            CombatantViews views,
            CombatVisualCatalog visuals,
            IWorld world,
            Material bodyMaterial
        )
        {
            _game = contexts.game;
            _views = views;
            _visuals = visuals;
            _bodyMaterial = bodyMaterial;
            _mover = new ShatterCubeMover(world, visuals.DeathShatter);
        }

        public void Initialize()
        {
            _views.Removed += OnViewRemoved;
        }

        public void Dispose()
        {
            _views.Removed -= OnViewRemoved;

            foreach (DeathShatter shatter in _shatters)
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

            // Пока сущность не приехала, жив боец или мёртв — неизвестно: запоминать нечего.
            if (isStateKnown == false)
                return;

            bool isDead = CombatantDeathRules.IsDead(view, combatant);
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
            _shatterer.Shatter(_parts, _bodyMaterial, _visuals.DeathShatter, seed, _cubes);

            if (_cubes.Count == 0)
                return;

            _shatters.Add(new DeathShatter(_cubes, _mover, _visuals.DeathShatter, _bodyMaterial));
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

        /// <remarks>Ушедший со сцены боец уносит тело с собой; его кубики догорают сами.</remarks>
        private void OnViewRemoved(ICombatantView view)
        {
            _deadByView.Remove(view);

            if (_hiders.Remove(view, out CombatantBodyHider hider))
                hider.Destroy();
        }
    }
}
