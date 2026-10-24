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
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Net.Prediction;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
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
        private readonly List<CombatFeedbackMessage> _predictedHits;
        private readonly List<CombatParryMessage> _predictedParries;
        private readonly List<DamageNumber> _numbers;
        private readonly ActionStepTiming _actionStepTiming;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly CombatTargetingModules _combatTargetingModules;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly ParryWindowRules _parryWindowRules;
        private readonly PlayerEntityStateCopier _playerEntityStateCopier;
        private readonly PlayerInteraction _playerInteraction;
        private readonly PredictedHitDamage _predictedHitDamage;

        public CombatFeedbackPresentationService(
            NetworkManager network,
            Contexts contexts,
            CharacterViewRegistry characters,
            CombatantViews combatants,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            IWorld world,
            FollowCamera camera,
            ParrySparkPresentationService sparks,
            ActionStepTiming actionStepTimingDependency,
            ActionTriggerClock actionTriggerClockDependency,
            CombatAimOrigin combatAimOriginDependency,
            CombatHitQuery combatHitQueryDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            CombatPoseGeometry combatPoseGeometryDependency,
            CombatPoseReader combatPoseReaderDependency,
            CombatTargetingModules combatTargetingModulesDependency,
            LivingEntityFinder livingEntityFinderDependency,
            ParryWindowRules parryWindowRulesDependency,
            PlayerEntityStateCopier playerEntityStateCopierDependency,
            PlayerInteraction playerInteractionDependency,
            PredictedHitDamage predictedHitDamageDependency
        )
        {
            _actionStepTiming = actionStepTimingDependency;
            _actionTriggerClock = actionTriggerClockDependency;
            _combatAimOrigin = combatAimOriginDependency;
            _combatHitQuery = combatHitQueryDependency;
            _combatInvulnerability = combatInvulnerabilityDependency;
            _combatPoseGeometry = combatPoseGeometryDependency;
            _combatPoseReader = combatPoseReaderDependency;
            _combatTargetingModules = combatTargetingModulesDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _parryWindowRules = parryWindowRulesDependency;
            _playerEntityStateCopier = playerEntityStateCopierDependency;
            _playerInteraction = playerInteractionDependency;
            _predictedHitDamage = predictedHitDamageDependency;
            _predictedHits = new List<CombatFeedbackMessage>(INITIAL_BUFFER_CAPACITY);
            _predictedParries = new List<CombatParryMessage>(INITIAL_BUFFER_CAPACITY);
            _numbers = new List<DamageNumber>(INITIAL_BUFFER_CAPACITY);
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
                _combatTargetingModules,
                actionStepTimingDependency: _actionStepTiming,
                actionTriggerClockDependency: _actionTriggerClock,
                combatAimOriginDependency: _combatAimOrigin,
                combatHitQueryDependency: _combatHitQuery,
                combatInvulnerabilityDependency: _combatInvulnerability,
                combatPoseGeometryDependency: _combatPoseGeometry,
                combatPoseReaderDependency: _combatPoseReader,
                livingEntityFinderDependency: _livingEntityFinder,
                parryWindowRulesDependency: _parryWindowRules,
                playerEntityStateCopierDependency: _playerEntityStateCopier,
                playerInteractionDependency: _playerInteraction,
                predictedHitDamageDependency: _predictedHitDamage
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

        private Vector3 AboveHead(ICombatantView character)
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
