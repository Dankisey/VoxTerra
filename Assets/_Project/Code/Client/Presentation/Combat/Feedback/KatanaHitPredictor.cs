using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.Net.Prediction;
using _Project.Code.Shared.World;
using FishNet.Managing;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    public sealed class KatanaHitPredictor
    {
        private const int INITIAL_TARGET_CAPACITY = 16;
        private const uint NO_NETWORK_ID = 0u;
        private const bool CAN_MATCH_PREDICTION = true;
        private const int INSTRUCTION_KEY_SHIFT = 32;

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly CharacterViewRegistry _characters;
        private readonly CombatantViews _combatants;
        private readonly CombatCatalog _combatCatalog;
        private readonly IWorld _world;
        private readonly CombatTargetingModules _targetingModules;
        private readonly List<ICombatantView> _combatantBuffer;
        private readonly List<ICombatantView> _targets;
        private readonly List<CombatHitShape> _targetBody = new List<CombatHitShape>(1);
        private readonly HashSet<ulong> _alreadyHitTargets = new HashSet<ulong>();

        private readonly Comparison<ICombatantView> _byNetworkId =
            (left, right) => left.NetworkId.CompareTo(right.NetworkId);

        private uint _actionInstanceId;
        private uint _lastJudgedTick;
        private readonly ActionStepTiming _actionStepTiming;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly ParryWindowRules _parryWindowRules;
        private readonly PlayerEntityStateCopier _playerEntityStateCopier;
        private readonly PlayerInteraction _playerInteraction;
        private readonly PredictedHitDamage _predictedHitDamage;

        public KatanaHitPredictor(
            NetworkManager network,
            GameContext game,
            CharacterViewRegistry characters,
            CombatantViews combatants,
            CombatCatalog combatCatalog,
            IWorld world,
            CombatTargetingModules targetingModules,
            ActionStepTiming actionStepTimingDependency,
            ActionTriggerClock actionTriggerClockDependency,
            CombatAimOrigin combatAimOriginDependency,
            CombatHitQuery combatHitQueryDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            CombatPoseGeometry combatPoseGeometryDependency,
            CombatPoseReader combatPoseReaderDependency,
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
            _livingEntityFinder = livingEntityFinderDependency;
            _parryWindowRules = parryWindowRulesDependency;
            _playerEntityStateCopier = playerEntityStateCopierDependency;
            _playerInteraction = playerInteractionDependency;
            _predictedHitDamage = predictedHitDamageDependency;
            _combatantBuffer = new List<ICombatantView>(INITIAL_TARGET_CAPACITY);
            _targets = new List<ICombatantView>(INITIAL_TARGET_CAPACITY);
            _network = network;
            _game = game;
            _characters = characters;
            _combatants = combatants;
            _combatCatalog = combatCatalog;
            _world = world;
            _targetingModules = targetingModules ?? throw new ArgumentNullException(nameof(targetingModules));
        }

        public void Predict(List<CombatFeedbackMessage> hits, List<CombatParryMessage> parries)
        {
            CharacterView owner = OwnerView();
            GameEntity ownerEntity = owner != null ? _game.GetEntityWithNetworkId(owner.NetworkId) : null;
            bool isPredicted = ownerEntity != null && ownerEntity.isEnabled && ownerEntity.isPredictedMovement;

            if (isPredicted == false)
                return;

            PlayerSimulationState state = _playerEntityStateCopier.Read(ownerEntity);

            bool isWeaponStrike = state.Combat.Action.ActionId == (ushort)CombatActionId.Katana;

            if (isWeaponStrike == false)
                return;

            CombatActionDefinition strike = _combatCatalog.Definitions.ActionById(state.Combat.Action.DefinitionId);

            if (strike == null)
                return;

            uint tick = _actionStepTiming.JudgedTickOf(ownerEntity, _network.TimeManager.Tick);

            if (tick == _lastJudgedTick)
                return;

            _lastJudgedTick = tick;
            ForgetTargetsOfPreviousAction(state.Combat.Action.ActionInstanceId);
            CollectTargets(owner.NetworkId);

            for (int index = 0; index < strike.Instructions.Count; index++)
            {
                ActionInstructionData instruction = strike.Instructions[index];

                if (TryGetCutAt(strike, instruction, state.Combat.Action.ActionStartedAtTick, tick, out CombatHitShapeDefinition cutVolume) == false)
                    continue;

                CombatHitShape attack = cutVolume.ToWorld(owner.FeetPosition, state.Combat.Action.LockedYaw);
                StrikeContext context = new StrikeContext(owner, ownerEntity, state, instruction, index, attack, tick);

                foreach (ICombatantView target in _targets)
                    PredictHit(context, target, hits, parries);
            }
        }

        public void Clear()
        {
            _alreadyHitTargets.Clear();
        }

        internal bool TryGetCutAt(
            CombatActionDefinition strike,
            ActionInstructionData instruction,
            uint actionStartedAtTick,
            uint tick,
            out CombatHitShapeDefinition volume
        )
        {
            volume = null;
            CombatTargetingData targeting = instruction?.Targeting;

            if (targeting == null)
                return false;

            if (_targetingModules.TryGet(targeting.GetType(), out CombatTargetingModule module) == false)
                return false;

            bool hasVolume = module.TryGetStrikeVolume(targeting, out volume) && volume != null;

            if (hasVolume == false)
                return false;

            bool firesNow = _actionTriggerClock.FiresAt(instruction.Trigger, strike, actionStartedAtTick, tick);

            return firesNow;
        }

        internal bool TryHit(in StrikeContext strike, ICombatantView target, out CombatHitResult hit)
        {
            hit = default;
            GameEntity targetEntity = _game.GetEntityWithNetworkId(target.NetworkId);

            if (targetEntity == null)
                return false;

            CombatHistoryPose body = _combatPoseReader.ReadBodyAt(targetEntity, target.FeetPosition);
            HitboxPose pose = _combatPoseGeometry.ToHitboxPose(target.NetworkId, body, _targetBody);

            if (_combatHitQuery.TryHit(strike.Attack, pose, out hit) == false)
                return false;

            float3 eye = _combatAimOrigin.EyeOf(strike.Owner.FeetPosition, strike.State.Combat.Action.LockedYaw, _combatCatalog.Aim);

            return _combatHitQuery.HasVoxelVisibility(_world, eye, hit.TargetPoint);
        }

        private void ForgetTargetsOfPreviousAction(uint actionInstanceId)
        {
            if (actionInstanceId == _actionInstanceId)
                return;

            _actionInstanceId = actionInstanceId;
            _alreadyHitTargets.Clear();
        }

        private void PredictHit(
            StrikeContext strike,
            ICombatantView target,
            List<CombatFeedbackMessage> hits,
            List<CombatParryMessage> parries
        )
        {
            ulong hitKey = HitKeyOf(strike.InstructionIndex, target.NetworkId);

            if (_alreadyHitTargets.Contains(hitKey))
                return;

            GameEntity targetEntity = _game.GetEntityWithNetworkId(target.NetworkId);

            if (CanDamage(strike.OwnerEntity, targetEntity, strike.Tick) == false)
                return;

            if (TryHit(strike, target, out CombatHitResult hit) == false)
                return;

            _alreadyHitTargets.Add(hitKey);

            if (_parryWindowRules.IsStrikeParried(targetEntity, _combatCatalog.Definitions, strike.Tick))
            {
                parries.Add(new CombatParryMessage(
                    target.NetworkId,
                    strike.Owner.NetworkId,
                    hit.TargetPoint,
                    strike.Tick
                ));

                return;
            }

            AddDamageHits(strike, target, targetEntity, hit, hits);
        }

        // Parry produces feedback instead of rejecting the hit.
        private bool CanDamage(GameEntity source, GameEntity target, uint tick)
        {
            bool areBothStanding = _livingEntityFinder.IsLiving(source) && _livingEntityFinder.IsLiving(target);

            if (areBothStanding == false || _combatInvulnerability.IsInvulnerable(target, _combatCatalog.Definitions, tick))
                return false;

            return _playerInteraction.CanDamage(source, target);
        }

        private void AddDamageHits(
            StrikeContext strike,
            ICombatantView target,
            GameEntity targetEntity,
            CombatHitResult hit,
            List<CombatFeedbackMessage> hits
        )
        {
            Vector3 direction = HorizontalDirection(strike.Owner.FeetPosition, target.FeetPosition);

            IReadOnlyList<CombatEffectData> effects = strike.Instruction.Effects;

            for (int effectIndex = 0; effectIndex < effects.Count; effectIndex++)
            {
                DamageCombatEffectData damage = effects[effectIndex] as DamageCombatEffectData;

                if (damage == null)
                    continue;

                float amount = _predictedHitDamage.Of(damage.Amount, hit.DamageMultiplier, strike.OwnerEntity, targetEntity);

                hits.Add(new CombatFeedbackMessage(
                    strike.Owner.NetworkId,
                    target.NetworkId,
                    CombatSourceKind.Action,
                    strike.State.Combat.Action.ActionId,
                    (ushort)effectIndex,
                    strike.Tick,
                    amount,
                    hit.TargetPoint,
                    direction,
                    CAN_MATCH_PREDICTION
                )
                    .WithWeakSpot(default(WeakSpotJudge).IsWeakSpot(hit.DamageMultiplier)));
            }
        }

        private ulong HitKeyOf(int instructionIndex, uint targetNetworkId)
        {
            return ((ulong)instructionIndex << INSTRUCTION_KEY_SHIFT) | targetNetworkId;
        }

        private CharacterView OwnerView()
        {
            foreach (CharacterView view in _characters.Views)
            {
                if (view.IsOwner)
                    return view;
            }

            return null;
        }

        private void CollectTargets(uint ownerNetworkId)
        {
            _targets.Clear();
            _combatants.CollectInto(_combatantBuffer);

            foreach (ICombatantView view in _combatantBuffer)
            {
                bool isOther = view.ExistsInScene && view.NetworkId != NO_NETWORK_ID && view.NetworkId != ownerNetworkId;
                bool hasBody = view.Shape.Radius > 0f && view.Shape.Height > 0f;

                if (isOther && hasBody)
                    _targets.Add(view);
            }

            _targets.Sort(_byNetworkId);
        }

        private Vector3 HorizontalDirection(float3 source, float3 target)
        {
            float3 direction = target - source;
            direction.y = 0f;

            bool hasDirection = math.lengthsq(direction) > math.EPSILON;

            return hasDirection ? (Vector3)math.normalize(direction) : Vector3.forward;
        }

        internal readonly struct StrikeContext
        {
            public readonly CharacterView Owner;
            public readonly GameEntity OwnerEntity;
            public readonly PlayerSimulationState State;
            public readonly ActionInstructionData Instruction;
            public readonly int InstructionIndex;
            public readonly CombatHitShape Attack;
            public readonly uint Tick;

            public StrikeContext(
                CharacterView owner,
                GameEntity ownerEntity,
                PlayerSimulationState state,
                ActionInstructionData instruction,
                int instructionIndex,
                CombatHitShape attack,
                uint tick
            )
            {
                Owner = owner;
                OwnerEntity = ownerEntity;
                State = state;
                Instruction = instruction;
                InstructionIndex = instructionIndex;
                Attack = attack;
                Tick = tick;
            }
        }
    }
}
