using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    /// <summary>Показывает предсказанные и подтверждённые попадания, не меняя игровое состояние.</summary>
    public sealed class CombatFeedbackPresentationService : IInitializable, IDisposable, ITickable
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const float DAMAGE_NUMBER_HEIGHT_GAP = 0.2f;

        private readonly NetworkManager _network;
        private readonly CharacterViewRegistry _characters;
        private readonly CombatantViews _combatants;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly ParrySparkPresentationService _sparks;
        private readonly FollowCamera _camera;
        private readonly KatanaHitPredictor _katanaHits;
        private readonly CombatFeedbackDeduplicator _deduplicator = new CombatFeedbackDeduplicator();
        private readonly List<CombatFeedbackMessage> _predictedHits = new List<CombatFeedbackMessage>(INITIAL_BUFFER_CAPACITY);
        private readonly List<CombatParryMessage> _predictedParries = new List<CombatParryMessage>(INITIAL_BUFFER_CAPACITY);
        private readonly List<DamageNumber> _numbers = new List<DamageNumber>(INITIAL_BUFFER_CAPACITY);

        public CombatFeedbackPresentationService(
            NetworkManager network,
            Contexts contexts,
            CharacterViewRegistry characters,
            CombatantViews combatants,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            IWorld world,
            FollowCamera camera,
            ParrySparkPresentationService sparks
        )
        {
            _network = network;
            _characters = characters;
            _combatants = combatants;
            _presentationCatalog = presentationCatalog;
            _camera = camera;
            _sparks = sparks;
            _katanaHits = new KatanaHitPredictor(
                network,
                contexts.game,
                characters,
                combatants,
                combatCatalog,
                world,
                CombatTargetingModules.Default
            );
        }

        public void Initialize()
        {
            _network.ClientManager.RegisterBroadcast<CombatFeedbackMessage>(OnCombatFeedbackReceived);
        }

        public void Dispose()
        {
            _network.ClientManager.UnregisterBroadcast<CombatFeedbackMessage>(OnCombatFeedbackReceived);
            _deduplicator.Clear();
            _katanaHits.Clear();
            DestroyNumbers();
        }

        public void Tick()
        {
            PresentPredictedKatanaHits();
            AdvanceNumbers(Time.unscaledDeltaTime);
        }

        private void OnCombatFeedbackReceived(CombatFeedbackMessage message, Channel channel)
        {
            Present(message);
        }

        private void PresentPredictedKatanaHits()
        {
            _predictedHits.Clear();
            _predictedParries.Clear();
            _katanaHits.Predict(_predictedHits, _predictedParries);

            foreach (CombatParryMessage parry in _predictedParries)
                _sparks.PredictParry(parry);

            foreach (CombatFeedbackMessage hit in _predictedHits)
                Present(hit);
        }

        private void Present(CombatFeedbackMessage message)
        {
            CombatFeedbackDecision decision = _deduplicator.Decide(message);

            switch (decision)
            {
                case CombatFeedbackDecision.Present:
                    PresentHit(message);
                    break;

                case CombatFeedbackDecision.CorrectAmount:
                    CorrectShownAmount(message);
                    break;
            }
        }

        /// <remarks>Вспышка, hit-stop и отдача уже показаны: второй раз они читались бы вторым ударом.</remarks>
        private void CorrectShownAmount(CombatFeedbackMessage message)
        {
            CombatFeedbackKey key = new CombatFeedbackKey(message);

            foreach (DamageNumber number in _numbers)
            {
                if (number.Key.Equals(key))
                    number.ShowAmount(message.Amount);
            }
        }

        private void PresentHit(CombatFeedbackMessage message)
        {
            CombatFeedbackSettings settings = _presentationCatalog.Feedback;
            Vector3 numberPosition = message.Position + Vector3.up * DAMAGE_NUMBER_HEIGHT_GAP;
            float now = Time.unscaledTime;

            if (_combatants.TryGetByNetworkId(message.TargetNetworkId, out ICombatantView victim))
            {
                numberPosition = AboveHead(victim);
                ShakeVictim(victim, message.Direction, now, settings);
            }

            _numbers.Add(new DamageNumber(
                new CombatFeedbackKey(message),
                message.Amount,
                numberPosition,
                settings.DamageNumberLifetimeSeconds,
                settings.DamageNumberRise,
                message.IsAtWeakSpot ? settings.WeakSpotNumberColor : settings.DamageNumberColor
            ));

            bool isOwnHit = _characters.TryGetByNetworkId(message.SourceNetworkId, out CharacterView source) && source.IsOwner;

            if (isOwnHit)
                source.ApplyHitStop(now, settings.HitStopSeconds);
        }

        private static Vector3 AboveHead(ICombatantView character)
        {
            return (Vector3)character.FeetPosition + Vector3.up * (character.Shape.Height + DAMAGE_NUMBER_HEIGHT_GAP);
        }

        private void ShakeVictim(ICombatantView victim, Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            victim.ApplyDamageReaction(direction, now, settings);

            if (victim.IsOwner)
                _camera.Kick(direction, settings.CameraKickDegrees, settings.CameraKickSeconds);
        }

        private void AdvanceNumbers(float deltaTime)
        {
            for (int index = _numbers.Count - 1; index >= 0; index--)
            {
                _numbers[index].Advance(deltaTime, _camera.transform);
                bool isStillShown = _numbers[index].IsFinished == false;

                if (isStillShown)
                    continue;

                _numbers[index].Destroy();
                _numbers.RemoveAt(index);
            }
        }

        private void DestroyNumbers()
        {
            foreach (DamageNumber number in _numbers)
                number.Destroy();

            _numbers.Clear();
        }
    }
}
