using System;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Actions;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World;
using _Project.Code.Shared.Net.Bridges;
using FishNet.Managing;
using UnityEngine;
using Zenject;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Scatter;
using _Project.Code.Client.Presentation.Combat.Zones;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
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
        private readonly AreaMesh _areaMesh;
        private readonly BlockProperties _blockProperties;
        private readonly SeededFraction _seededFraction;
        private readonly SparkMesh _sparkMesh;
        private readonly ScatterLaunch _scatterLaunch;
        private readonly ActionInputRules _actionInputRules;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly ActionVisualPhaseReader _actionVisualPhaseReader;
        private readonly CombatActionTimeline _combatActionTimeline;

        public ActionVisualPresentationService(
            NetworkManager network,
            CombatantViews combatants,
            ActionPresentationCatalog presentationCatalog,
            Material burstMaterial,
            Material scatterMaterial,
            GameObjectPool prefabPool,
            IWorld world,
            AreaMesh areaMeshDependency,
            BlockProperties blockPropertiesDependency,
            SeededFraction seededFractionDependency,
            SparkMesh sparkMeshDependency,
            ScatterLaunch scatterLaunchDependency,
            ActionInputRules actionInputRulesDependency,
            ActionTriggerClock actionTriggerClockDependency,
            ActionVisualPhaseReader actionVisualPhaseReaderDependency,
            CombatActionTimeline combatActionTimelineDependency
        )
        {
            _actionInputRules = actionInputRulesDependency;
            _actionTriggerClock = actionTriggerClockDependency;
            _actionVisualPhaseReader = actionVisualPhaseReaderDependency;
            _combatActionTimeline = combatActionTimelineDependency;
            _scatterLaunch = scatterLaunchDependency;
            _areaMesh = areaMeshDependency;
            _blockProperties = blockPropertiesDependency;
            _seededFraction = seededFractionDependency;
            _sparkMesh = sparkMeshDependency;
            _network = network;
            _combatants = combatants;
            _presentationCatalog = presentationCatalog;
            _player = new ActionVisualPlayer(burstMaterial, scatterMaterial, prefabPool, world,
                areaMeshDependency: _areaMesh,
                blockPropertiesDependency: _blockProperties,
                scatterLaunchDependency: _scatterLaunch,
                seededFractionDependency: _seededFraction,
                sparkMeshDependency: _sparkMesh
            );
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

            track = new ActionVisualTrack(
                _actionInputRules,
                _actionTriggerClock,
                _actionVisualPhaseReader,
                _combatActionTimeline
            );
            _tracks.Add(character, track);

            return track;
        }

        private void OnCombatantRemoved(ICombatantView combatant)
        {
            _tracks.Remove(combatant);
        }

        private uint SeedOf(ICombatantView character, in VisibleCombatAction action)
        {
            return character.NetworkId * CHARACTER_SEED_MULTIPLIER + action.InstanceId;
        }
    }
}
