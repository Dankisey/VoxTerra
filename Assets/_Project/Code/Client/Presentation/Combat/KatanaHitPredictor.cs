using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using FishNet.Managing;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Находит, по кому сейчас попадает катана владельца, той же геометрией, что и сервер.</summary>
    /// <remarks>
    /// Сам ничего не показывает: попадания и отбитые удары складывает в списки, а рисует их
    /// сервис попаданий. Одна цель задевается одной инструкцией одного запуска действия один раз.
    /// Когда бьёт удар и какой фигурой, говорят инструкции его боевого действия — те же, по которым
    /// эффекты выпускает сервер (<see cref="ActionTriggerClock"/>). Предсказываются только удары оружия:
    /// сервер помечает предсказанными только их (<c>CombatActionSource</c>).
    /// </remarks>
    public sealed class KatanaHitPredictor
    {
        private const int INITIAL_TARGET_CAPACITY = 16;
        private const byte WHOLE_BODY_ZONE = 0;
        private const float WHOLE_BODY_MULTIPLIER = 1f;
        private const uint NO_NETWORK_ID = 0u;
        private const bool CAN_MATCH_PREDICTION = true;
        private const int INSTRUCTION_KEY_SHIFT = 32;

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly CharacterViewRegistry _characters;
        private readonly CombatantViews _combatants;
        private readonly CombatCatalog _combatCatalog;
        private readonly IWorld _world;
        private readonly List<ICombatantView> _combatantBuffer = new List<ICombatantView>(INITIAL_TARGET_CAPACITY);
        private readonly List<ICombatantView> _targets = new List<ICombatantView>(INITIAL_TARGET_CAPACITY);
        private readonly List<CombatHitShape> _targetBody = new List<CombatHitShape>(1);
        private readonly HashSet<ulong> _alreadyHitTargets = new HashSet<ulong>();

        private readonly Comparison<ICombatantView> _byNetworkId =
            (left, right) => left.NetworkId.CompareTo(right.NetworkId);

        private uint _actionInstanceId;
        private uint _lastJudgedTick;

        public KatanaHitPredictor(
            NetworkManager network,
            GameContext game,
            CharacterViewRegistry characters,
            CombatantViews combatants,
            CombatCatalog combatCatalog,
            IWorld world
        )
        {
            _network = network;
            _game = game;
            _characters = characters;
            _combatants = combatants;
            _combatCatalog = combatCatalog;
            _world = world;
        }

        public void Predict(List<CombatFeedbackMessage> hits, List<CombatParryMessage> parries)
        {
            CharacterView owner = OwnerView();

            if (owner == null || owner.TryGetSimulationState(out PlayerSimulationState state) == false)
                return;

            bool isWeaponStrike = state.Action.ActionId == (ushort)CombatActionId.Katana;

            if (isWeaponStrike == false)
                return;

            CombatActionDefinition strike = _combatCatalog.Definitions.ActionById(state.Action.DefinitionId);
            GameEntity ownerEntity = _game.GetEntityWithNetworkId(owner.NetworkId);

            if (strike == null || ownerEntity == null)
                return;

            // Тик тот же, в котором этот шаг судит сервер, иначе у неуязвимости цели другой ответ.
            uint tick = ActionStepTiming.JudgedTickOf(ownerEntity, _network.TimeManager.Tick);

            // В кадрах одного тика геометрия не меняется: пересчёт дал бы тот же ответ.
            if (tick == _lastJudgedTick)
                return;

            _lastJudgedTick = tick;
            ForgetTargetsOfPreviousAction(state.Action.ActionInstanceId);
            CollectTargets(owner.NetworkId);

            for (int index = 0; index < strike.Instructions.Count; index++)
            {
                ActionInstructionData instruction = strike.Instructions[index];

                if (TryGetCutAt(strike, instruction, state.Action.ActionStartedAtTick, tick, out CombatHitShapeDefinition cutVolume) == false)
                    continue;

                CombatHitShape attack = cutVolume.ToWorld(owner.FeetPosition, state.Action.LockedYaw);
                StrikeContext context = new StrikeContext(owner, ownerEntity, state, instruction, index, attack, tick);

                foreach (ICombatantView target in _targets)
                    PredictHit(context, target, hits, parries);
            }
        }

        public void Clear()
        {
            _alreadyHitTargets.Clear();
        }

        /// <summary>Режет ли инструкция объёмом удара в этот тик, и каким объёмом.</summary>
        private static bool TryGetCutAt(
            CombatActionDefinition strike,
            ActionInstructionData instruction,
            uint actionStartedAtTick,
            uint tick,
            out CombatHitShapeDefinition volume
        )
        {
            StrikeVolumeCombatTargetingData cut = instruction == null ? null : instruction.Targeting as StrikeVolumeCombatTargetingData;
            volume = cut == null ? null : cut.Volume;

            if (volume == null)
                return false;

            bool firesNow = ActionTriggerClock.FiresAt(instruction.Trigger, strike, actionStartedAtTick, tick);

            return firesNow;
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

            if (CanDamage(strike.Owner, target, strike.Tick) == false)
                return;

            if (TryHit(strike, target, out CombatHitResult hit) == false)
                return;

            _alreadyHitTargets.Add(hitKey);

            // Окно парирования едет полем моста: отбитый удар владелец показывает сам, без цифры.
            if (target.IsStrikeParriedAt(strike.Tick))
            {
                parries.Add(new CombatParryMessage(
                    target.NetworkId,
                    strike.Owner.NetworkId,
                    hit.TargetPoint,
                    strike.Tick
                ));

                return;
            }

            AddDamageHits(strike, target, hit, hits);
        }

        /// <remarks>
        /// Проверки обязаны совпадать с серверными, иначе цифра рисуется там, где урона не было.
        /// Неуязвимость едет от сервера номером тика: у зрителя нет ни защиты появления, ни кадров
        /// рывка чужой сущности. Стороны — из полей мостов, и правило то же, что у фильтра урона:
        /// существо PvP не касается. Парирование не отказ, а другое событие, поэтому оно ниже.
        /// </remarks>
        private static bool CanDamage(ICombatantView source, ICombatantView target, uint tick)
        {
            bool areBothStanding = source.IsDead == false && target.IsDead == false;

            if (areBothStanding == false || target.IsInvulnerable(tick))
                return false;

            bool hasSourceParty = source.TryGetParty(out CombatParty sourceParty);
            bool hasTargetParty = target.TryGetParty(out CombatParty targetParty);

            return hasSourceParty
                && hasTargetParty
                && PlayerInteraction.CanDamage(sourceParty, targetParty);
        }

        /// <remarks>Видимость — от глаз, той же функцией, что у сервера: иначе косметика разойдётся с уроном у уступа.</remarks>
        private bool TryHit(in StrikeContext strike, ICombatantView target, out CombatHitResult hit)
        {
            _targetBody.Clear();
            _targetBody.Add(CombatHitShape.Capsule(
                target.FeetPosition,
                target.Shape.Radius,
                target.Shape.Height,
                WHOLE_BODY_ZONE,
                WHOLE_BODY_MULTIPLIER
            ));

            HitboxPose pose = new HitboxPose(target.NetworkId, _targetBody);

            if (CombatHitQuery.TryHit(strike.Attack, pose, out hit) == false)
                return false;

            float3 eye = CombatAimOrigin.EyeOf(strike.Owner.FeetPosition, strike.State.Action.LockedYaw, _combatCatalog.Aim);

            return CombatHitQuery.HasVoxelVisibility(_world, eye, hit.TargetPoint);
        }

        /// <remarks>
        /// Множители урона — статы обеих сторон. На хосте они в сущностях, у клиента приезжают
        /// полями моста в зеркала; спрашивает их одна функция.
        /// </remarks>
        private void AddDamageHits(StrikeContext strike, ICombatantView target, CombatHitResult hit, List<CombatFeedbackMessage> hits)
        {
            Vector3 direction = HorizontalDirection(strike.Owner.FeetPosition, target.FeetPosition);
            GameEntity targetEntity = _game.GetEntityWithNetworkId(target.NetworkId);

            IReadOnlyList<CombatEffectData> effects = strike.Instruction.Effects;

            for (int effectIndex = 0; effectIndex < effects.Count; effectIndex++)
            {
                DamageCombatEffectData damage = effects[effectIndex] as DamageCombatEffectData;

                if (damage == null)
                    continue;

                float amount = PredictedHitDamage.Of(damage.Amount, hit.DamageMultiplier, strike.OwnerEntity, targetEntity);

                hits.Add(new CombatFeedbackMessage(
                    strike.Owner.NetworkId,
                    target.NetworkId,
                    CombatSourceKind.Action,
                    strike.State.Action.ActionId,
                    (ushort)effectIndex,
                    strike.Tick,
                    amount,
                    hit.TargetPoint,
                    direction,
                    CAN_MATCH_PREDICTION
                ));
            }
        }

        private static ulong HitKeyOf(int instructionIndex, uint targetNetworkId)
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
                bool isOther = view.IsAlive && view.NetworkId != NO_NETWORK_ID && view.NetworkId != ownerNetworkId;
                bool hasBody = view.Shape.Radius > 0f && view.Shape.Height > 0f;

                if (isOther && hasBody)
                    _targets.Add(view);
            }

            _targets.Sort(_byNetworkId);
        }

        private static Vector3 HorizontalDirection(float3 source, float3 target)
        {
            float3 direction = target - source;
            direction.y = 0f;

            bool hasDirection = math.lengthsq(direction) > math.EPSILON;

            return hasDirection ? (Vector3)math.normalize(direction) : Vector3.forward;
        }

        /// <summary>Всё, что нужно знать о текущем шаге удара, чтобы судить одну цель.</summary>
        private readonly struct StrikeContext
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
