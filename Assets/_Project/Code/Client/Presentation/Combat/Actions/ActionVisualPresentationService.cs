using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World;
using _Project.Code.Shared.Net.Bridges;
using FishNet.Managing;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Исполняет визуальные инструкции боевых действий у всех видимых бойцов: игроков и существ.</summary>
    /// <remarks>Идёт после того, как кости встали в позу кадра, иначе визуал вставал бы в позу прошлого кадра.</remarks>
    public sealed class ActionVisualPresentationService : IInitializable, ILateTickable, IDisposable
    {
        private const uint CHARACTER_SEED_MULTIPLIER = 2654435761u;

        private readonly NetworkManager _network;
        private readonly CombatantViews _combatants;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly ActionVisualPlayer _player;
        private readonly Dictionary<ICombatantView, ActionVisualTrack> _tracks = new Dictionary<ICombatantView, ActionVisualTrack>();
        private readonly List<ActionVisualData> _due = new List<ActionVisualData>();
        private readonly List<ICombatantView> _views = new List<ICombatantView>();

        public ActionVisualPresentationService(
            NetworkManager network,
            CombatantViews combatants,
            ActionPresentationCatalog presentationCatalog,
            Material burstMaterial,
            Material scatterMaterial,
            GameObjectPool prefabPool,
            IWorld world
        )
        {
            _network = network;
            _combatants = combatants;
            _presentationCatalog = presentationCatalog;
            _player = new ActionVisualPlayer(burstMaterial, scatterMaterial, prefabPool, world);
        }

        public void Initialize()
        {
            _combatants.Removed += OnCombatantRemoved;
        }

        public void LateTick()
        {
            if (_presentationCatalog != null)
                ShowDueVisuals(_network.TimeManager.Tick);

            _player.Advance(Time.unscaledDeltaTime);
        }

        public void Dispose()
        {
            _combatants.Removed -= OnCombatantRemoved;
            _player.Clear();
            _tracks.Clear();
        }

        private void ShowDueVisuals(uint tick)
        {
            _combatants.CollectInto(_views);

            foreach (ICombatantView combatant in _views)
            {
                if (combatant.ExistsInScene)
                    ShowDueVisualsOf(combatant, TrackOf(combatant), tick);
            }
        }

        private void ShowDueVisualsOf(ICombatantView character, ActionVisualTrack track, uint tick)
        {
            bool hasAction = character.TryGetVisibleActionDefinition(out VisibleCombatAction action, out CombatActionDefinition definition);
            ActionPresentation presentation = null;
            bool hasPresentation = hasAction && _presentationCatalog.TryGetPresentation(definition, out presentation);

            if (hasPresentation == false)
            {
                track.Rest(tick);

                return;
            }

            track.CollectDue(presentation, definition, action, tick, _due);

            foreach (ActionVisualData visual in _due)
                _player.Show(visual, character, SeedOf(character, action));
        }

        private ActionVisualTrack TrackOf(ICombatantView character)
        {
            if (_tracks.TryGetValue(character, out ActionVisualTrack track))
                return track;

            track = new ActionVisualTrack();
            _tracks.Add(character, track);

            return track;
        }

        private void OnCombatantRemoved(ICombatantView combatant)
        {
            _tracks.Remove(combatant);
        }

        /// <remarks>Из персонажа и номера запуска: у всех зрителей одинаково, у разных запусков по-разному.</remarks>
        private static uint SeedOf(ICombatantView character, in VisibleCombatAction action)
        {
            return character.NetworkId * CHARACTER_SEED_MULTIPLIER + action.InstanceId;
        }
    }
}
