using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Melee;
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
    /// сервис попаданий. Одна цель задевается одним запуском действия один раз.
    /// </remarks>
    public sealed class KatanaHitPredictor
    {
        private const int INITIAL_TARGET_CAPACITY = 16;
        private const byte WHOLE_BODY_ZONE = 0;
        private const float WHOLE_BODY_MULTIPLIER = 1f;
        private const uint NO_NETWORK_ID = 0u;
        private const bool CAN_MATCH_PREDICTION = true;

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly CharacterViewRegistry _characters;
        private readonly CombatCatalog _combatCatalog;
        private readonly IWorld _world;
        private readonly List<CharacterView> _targets = new List<CharacterView>(INITIAL_TARGET_CAPACITY);
        private readonly List<CombatHitShape> _targetBody = new List<CombatHitShape>(1);
        private readonly HashSet<uint> _alreadyHitTargets = new HashSet<uint>();

        private readonly Comparison<CharacterView> _byNetworkId =
            (left, right) => left.NetworkId.CompareTo(right.NetworkId);

        private uint _actionInstanceId;
        private uint _lastJudgedTick;

        public KatanaHitPredictor(
            NetworkManager network,
            GameContext game,
            CharacterViewRegistry characters,
            CombatCatalog combatCatalog,
            IWorld world
        )
        {
            _network = network;
            _game = game;
            _characters = characters;
            _combatCatalog = combatCatalog;
            _world = world;
        }

        public void Predict(List<CombatFeedbackMessage> hits, List<CombatParryMessage> parries)
        {
            CharacterView owner = OwnerView();

            if (owner == null || owner.TryGetSimulationState(out PlayerSimulationState state) == false)
                return;

            bool isCutting = state.Action.ActionId == (ushort)CombatActionId.Katana
                && state.Action.PhaseIndex == (byte)CombatActionPhase.Active;

            if (isCutting == false)
                return;

            GameEntity ownerEntity = _game.GetEntityWithNetworkId(owner.NetworkId);

            if (ownerEntity == null)
                return;

            // Тик тот же, в котором этот шаг судит сервер, иначе у неуязвимости цели другой ответ.
            uint tick = KatanaStrikeTiming.JudgedTickOf(ownerEntity, _network.TimeManager.Tick);

            // В кадрах одного тика геометрия не меняется: пересчёт дал бы тот же ответ.
            if (tick == _lastJudgedTick)
                return;

            _lastJudgedTick = tick;
            ForgetTargetsOfPreviousAction(state.Action.ActionInstanceId);

            if (TryFindStrike(owner, state, out CombatActionTiming strike) == false)
                return;

            CombatHitShape attack = strike.HitShape.ToWorld(owner.FeetPosition, state.Action.LockedYaw);
            StrikeContext context = new StrikeContext(owner, ownerEntity, state, strike, attack, tick);
            CollectTargets(owner.NetworkId);

            foreach (CharacterView target in _targets)
                PredictHit(context, target, hits, parries);
        }

        public void Clear()
        {
            _alreadyHitTargets.Clear();
        }

        private void ForgetTargetsOfPreviousAction(uint actionInstanceId)
        {
            if (actionInstanceId == _actionInstanceId)
                return;

            _actionInstanceId = actionInstanceId;
            _alreadyHitTargets.Clear();
        }

        private bool TryFindStrike(CharacterView owner, PlayerSimulationState state, out CombatActionTiming strike)
        {
            strike = null;
            MeleeWeaponDefinition weapon = _combatCatalog.Definitions.MeleeWeaponById(owner.EquippedWeaponId);

            if (weapon == null || state.Action.ComboIndex >= weapon.Actions.Count)
                return false;

            strike = weapon.Actions[state.Action.ComboIndex];

            return strike.HitShape != null;
        }

        private void PredictHit(
            StrikeContext strike,
            CharacterView target,
            List<CombatFeedbackMessage> hits,
            List<CombatParryMessage> parries
        )
        {
            if (_alreadyHitTargets.Contains(target.NetworkId))
                return;

            if (CanDamage(strike.Owner, target, strike.Tick) == false)
                return;

            if (TryHit(strike, target, out CombatHitResult hit) == false)
                return;

            _alreadyHitTargets.Add(target.NetworkId);

            // Окно парирования едет полем моста: отбитый удар владелец показывает сам, без цифры.
            if (target.IsStrikeParriedAt(strike.Tick))
            {
                parries.Add(new CombatParryMessage(
                    target.NetworkId,
                    strike.Owner.NetworkId,
                    hit.TargetPoint,
                    strike.State.Action.ClaimedTick
                ));

                return;
            }

            AddDamageHits(strike, target, hit, hits);
        }

        /// <remarks>
        /// Проверки обязаны совпадать с серверными, иначе цифра рисуется там, где урона не было.
        /// Неуязвимость едет от сервера номером тика: у зрителя нет ни защиты появления, ни кадров
        /// рывка чужой сущности. Парирование не отказ, а другое событие, поэтому оно ниже.
        /// </remarks>
        private static bool CanDamage(CharacterView source, CharacterView target, uint tick)
        {
            bool areBothStanding = source.IsDead == false && target.IsDead == false;

            if (areBothStanding == false || target.IsInvulnerable(tick))
                return false;

            bool hasSourceTeam = source.TryGetTeam(out byte sourceTeam, out bool isSourcePvPEnabled);
            bool hasTargetTeam = target.TryGetTeam(out byte targetTeam, out bool isTargetPvPEnabled);

            return hasSourceTeam
                && hasTargetTeam
                && PlayerInteraction.CanPlayerDamagePlayer(sourceTeam, isSourcePvPEnabled, targetTeam, isTargetPvPEnabled);
        }

        /// <remarks>Видимость — от глаз, той же функцией, что у сервера: иначе косметика разойдётся с уроном у уступа.</remarks>
        private bool TryHit(in StrikeContext strike, CharacterView target, out CombatHitResult hit)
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
        private void AddDamageHits(StrikeContext strike, CharacterView target, CombatHitResult hit, List<CombatFeedbackMessage> hits)
        {
            Vector3 direction = HorizontalDirection(strike.Owner.FeetPosition, target.FeetPosition);
            GameEntity targetEntity = _game.GetEntityWithNetworkId(target.NetworkId);

            for (int effectIndex = 0; effectIndex < strike.Timing.Effects.Count; effectIndex++)
            {
                DamageCombatEffectData damage = strike.Timing.Effects[effectIndex] as DamageCombatEffectData;

                if (damage == null)
                    continue;

                float amount = PredictedHitDamage.Of(damage.Amount, hit.DamageMultiplier, strike.OwnerEntity, targetEntity);

                hits.Add(new CombatFeedbackMessage(
                    strike.Owner.NetworkId,
                    target.NetworkId,
                    CombatSourceKind.Action,
                    strike.State.Action.ActionId,
                    (ushort)effectIndex,
                    strike.State.Action.ClaimedTick,
                    amount,
                    hit.TargetPoint,
                    direction,
                    CAN_MATCH_PREDICTION
                ));
            }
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

            foreach (CharacterView view in _characters.Views)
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
            public readonly CombatActionTiming Timing;
            public readonly CombatHitShape Attack;
            public readonly uint Tick;

            public StrikeContext(
                CharacterView owner,
                GameEntity ownerEntity,
                PlayerSimulationState state,
                CombatActionTiming timing,
                CombatHitShape attack,
                uint tick
            )
            {
                Owner = owner;
                OwnerEntity = ownerEntity;
                State = state;
                Timing = timing;
                Attack = attack;
                Tick = tick;
            }
        }
    }
}
