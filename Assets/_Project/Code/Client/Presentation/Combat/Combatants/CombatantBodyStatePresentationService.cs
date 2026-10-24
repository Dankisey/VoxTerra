using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Shared.Combat.Content;
using FishNet.Managing;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    public sealed class CombatantBodyStatePresentationService : IInitializable, IDisposable, ILateTickable
    {
        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly CombatantViews _views;
        private readonly CombatCatalog _combatCatalog;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly Material _outlineMaterial;
        private readonly Dictionary<ICombatantView, BodyStatePainter> _painters = new Dictionary<ICombatantView, BodyStatePainter>();
        private readonly List<ICombatantView> _visible = new List<ICombatantView>();
        private readonly CombatantBodyLookReader _combatantBodyLookReader;

        public CombatantBodyStatePresentationService(
            NetworkManager network,
            Contexts contexts,
            CombatantViews views,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            Material outlineMaterial,
            CombatantBodyLookReader combatantBodyLookReaderDependency
        )
        {
            _combatantBodyLookReader = combatantBodyLookReaderDependency;
            _network = network;
            _game = contexts.game;
            _views = views;
            _combatCatalog = combatCatalog;
            _presentationCatalog = presentationCatalog;
            _outlineMaterial = outlineMaterial;
        }

        public void Initialize()
        {
            _views.Removed += OnViewRemoved;
        }

        public void Dispose()
        {
            _views.Removed -= OnViewRemoved;

            foreach (BodyStatePainter painter in _painters.Values)
                painter.Destroy();

            _painters.Clear();
        }

        public void LateTick()
        {
            uint tick = _network.TimeManager.Tick;
            CombatFeedbackSettings feedback = _presentationCatalog.Feedback;
            CombatCatalogData definitions = _combatCatalog.Definitions;
            _views.CollectInto(_visible);

            foreach (ICombatantView view in _visible)
            {
                GameEntity combatant = view.ExistsInScene ? _game.GetEntityWithNetworkId(view.NetworkId) : null;

                if (combatant == null || combatant.isEnabled == false)
                    continue;

                CombatantBodyLook look = _combatantBodyLookReader.Of(combatant, definitions, tick, feedback);
                PainterOf(view).Paint(look);
            }
        }

        private BodyStatePainter PainterOf(ICombatantView view)
        {
            if (_painters.TryGetValue(view, out BodyStatePainter painter))
                return painter;

            painter = new BodyStatePainter(view.RenderParts, _outlineMaterial);
            _painters.Add(view, painter);

            return painter;
        }

        private void OnViewRemoved(ICombatantView view)
        {
            if (_painters.Remove(view, out BodyStatePainter painter))
                painter.Destroy();
        }
    }
}
