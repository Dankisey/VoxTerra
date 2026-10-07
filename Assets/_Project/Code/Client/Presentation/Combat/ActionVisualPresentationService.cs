using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Исполняет визуальные инструкции боевых действий у всех видимых персонажей.</summary>
    /// <remarks>
    /// Боевая дорожка про визуал не знает: сервер не грузит ни одного визуального ассета, а здесь
    /// действие находится тем же путём, что и поза, — по виду действия, связке, слоту и оружию.
    /// Идёт после того, как кости встали в позу кадра, иначе визуал вставал бы в позу прошлого кадра.
    /// </remarks>
    public sealed class ActionVisualPresentationService : ILateTickable, IDisposable
    {
        private const uint CHARACTER_SEED_MULTIPLIER = 2654435761u;

        private readonly NetworkManager _network;
        private readonly CharacterViewRegistry _characters;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly ActionVisualPlayer _player;
        private readonly Dictionary<CharacterView, ActionVisualTrack> _tracks = new Dictionary<CharacterView, ActionVisualTrack>();
        private readonly HashSet<CharacterView> _seen = new HashSet<CharacterView>();
        private readonly List<CharacterView> _gone = new List<CharacterView>();
        private readonly List<ActionVisualData> _due = new List<ActionVisualData>();

        public ActionVisualPresentationService(
            NetworkManager network,
            CharacterViewRegistry characters,
            ActionPresentationCatalog presentationCatalog,
            Material burstMaterial,
            GameObjectPool prefabPool
        )
        {
            _network = network;
            _characters = characters;
            _presentationCatalog = presentationCatalog;
            _player = new ActionVisualPlayer(burstMaterial, prefabPool);
        }

        public void LateTick()
        {
            if (_presentationCatalog != null)
                ShowDueVisuals(_network.TimeManager.Tick);

            _player.Advance(Time.unscaledDeltaTime);
        }

        public void Dispose()
        {
            _player.Clear();
            _tracks.Clear();
        }

        private void ShowDueVisuals(uint tick)
        {
            _seen.Clear();

            foreach (CharacterView character in _characters.Views)
            {
                if (character.IsAlive == false)
                    continue;

                _seen.Add(character);
                ShowDueVisualsOf(character, TrackOf(character), tick);
            }

            ForgetGoneCharacters();
        }

        private void ShowDueVisualsOf(CharacterView character, ActionVisualTrack track, uint tick)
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

        private ActionVisualTrack TrackOf(CharacterView character)
        {
            if (_tracks.TryGetValue(character, out ActionVisualTrack track))
                return track;

            track = new ActionVisualTrack();
            _tracks.Add(character, track);

            return track;
        }

        private void ForgetGoneCharacters()
        {
            _gone.Clear();

            foreach (CharacterView character in _tracks.Keys)
            {
                if (_seen.Contains(character) == false)
                    _gone.Add(character);
            }

            foreach (CharacterView character in _gone)
                _tracks.Remove(character);
        }

        /// <remarks>Из персонажа и номера запуска: у всех зрителей одинаково, у разных запусков по-разному.</remarks>
        private static uint SeedOf(CharacterView character, in VisibleCombatAction action)
        {
            return character.NetworkId * CHARACTER_SEED_MULTIPLIER + action.InstanceId;
        }
    }
}
