using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Melee;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Transporting;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Показывает predicted и authoritative попадания, не меняя игровое состояние.</summary>
    /// <remarks>
    /// Владелец катаны проверяет текущие клиентские позы той же чистой геометрией, что и
    /// сервер, и сразу видит косметику. Серверный broadcast с тем же ключом подавляется, а если
    /// число в нём другое — поправляет только цифру. Цифра всюду — полная сила удара с множителями
    /// урона обеих сторон, без обрезки по здоровью цели.
    /// У зрителей предсказания нет, поэтому они показывают только подтверждённое событие.
    /// </remarks>
    public sealed class CombatFeedbackPresentationService : IInitializable, IDisposable, ITickable
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const float DAMAGE_NUMBER_SCALE = 0.22f;
        private const float DAMAGE_NUMBER_FONT_SIZE = 5f;
        private const float DAMAGE_NUMBER_HEIGHT_GAP = 0.2f;
        private const int DAMAGE_NUMBER_SORTING_ORDER = 50;

        private static readonly Color DamageNumberColor = new Color(1f, 0.72f, 0.08f, 1f);

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly CharacterViewRegistry _characters;
        private readonly CombatCatalog _combatCatalog;
        private readonly CombatAnimationCatalog _presentationCatalog;
        private readonly IWorld _world;
        private readonly ParrySparkPresentationService _sparks;
        private readonly FollowCamera _camera;
        private readonly CombatFeedbackDeduplicator _deduplicator = new CombatFeedbackDeduplicator();
        private readonly List<CharacterView> _targetBuffer = new List<CharacterView>(INITIAL_BUFFER_CAPACITY);
        private readonly List<CombatHitShape> _targetZones = new List<CombatHitShape>(1);
        private readonly List<DamageNumberVisual> _numbers = new List<DamageNumberVisual>(INITIAL_BUFFER_CAPACITY);

        /// <summary>Кого этот запуск действия уже задел: попадание считается один раз на цель.</summary>
        private readonly HashSet<uint> _predictedTargets = new HashSet<uint>();

        private uint _predictedActionInstanceId;
        private uint _lastPredictedTick;
        private readonly Comparison<CharacterView> _byNetworkId =
            (left, right) => left.NetworkId.CompareTo(right.NetworkId);

        public CombatFeedbackPresentationService(
            NetworkManager network,
            Contexts contexts,
            CharacterViewRegistry characters,
            CombatCatalog combatCatalog,
            CombatAnimationCatalog presentationCatalog,
            IWorld world,
            FollowCamera camera,
            ParrySparkPresentationService sparks)
        {
            _network = network;
            _game = contexts.game;
            _characters = characters;
            _combatCatalog = combatCatalog;
            _presentationCatalog = presentationCatalog;
            _world = world;
            _camera = camera;
            _sparks = sparks;
        }

        public void Initialize()
        {
            _network.ClientManager.RegisterBroadcast<CombatFeedbackMessage>(OnCombatFeedbackReceived);
        }

        public void Dispose()
        {
            _network.ClientManager.UnregisterBroadcast<CombatFeedbackMessage>(OnCombatFeedbackReceived);
            _deduplicator.Clear();
            _predictedTargets.Clear();
            DestroyVisuals();
        }

        public void Tick()
        {
            PredictKatanaHits();
            AdvanceVisuals(Time.unscaledDeltaTime);
        }

        private void OnCombatFeedbackReceived(CombatFeedbackMessage message, Channel channel)
        {
            Present(message);
        }

        private void PredictKatanaHits()
        {
            CharacterView owner = OwnerView();

            if (owner == null || owner.TryGetSimulationState(out PlayerSimulationState state) == false)
                return;

            if (state.ActionId != (ushort)CombatActionId.Katana
                || state.ActionPhaseIndex != (byte)CombatActionPhase.Active)
            {
                return;
            }

            // Тик тот же, в котором этот шаг удара судит сервер: иначе у неуязвимости цели
            // разные ответы, и цифра рисуется там, где урона не было.
            GameEntity ownerEntity = _game.GetEntityWithNetworkId(owner.NetworkId);

            if (ownerEntity == null)
                return;

            uint tick = KatanaStrikeTiming.JudgedTickOf(ownerEntity, _network.TimeManager.Tick);

            // Попадание — событие симуляции, а не кадра: в кадрах одного тика геометрия не
            // меняется, и пересчёт дал бы тот же ответ, только чтобы его отбросил дедупликатор.
            if (tick == _lastPredictedTick)
                return;

            _lastPredictedTick = tick;

            if (state.ActionInstanceId != _predictedActionInstanceId)
            {
                _predictedActionInstanceId = state.ActionInstanceId;
                _predictedTargets.Clear();
            }

            MeleeWeaponDefinition weapon = _combatCatalog.Definitions.MeleeWeaponById(owner.EquippedWeaponId);

            if (weapon == null || state.ComboIndex >= weapon.Actions.Count)
                return;

            CombatActionTiming action = weapon.Actions[state.ComboIndex];

            if (action.HitShape == null)
                return;

            CombatHitShape attack = action.HitShape.ToWorld(owner.FeetPosition, state.LockedYaw);
            CollectTargets(owner.NetworkId);

            for (int targetIndex = 0; targetIndex < _targetBuffer.Count; targetIndex++)
                PredictKatanaHit(owner, state, action, attack, _targetBuffer[targetIndex], tick);
        }

        private void PredictKatanaHit(
            CharacterView owner,
            PlayerSimulationState state,
            CombatActionTiming action,
            CombatHitShape attack,
            CharacterView target,
            uint tick)
        {
            if (_predictedTargets.Contains(target.NetworkId))
                return;

            if (CanPredictPlayerDamage(owner, target, tick) == false)
                return;

            _targetZones.Clear();
            _targetZones.Add(CombatHitShape.Capsule(
                target.FeetPosition,
                target.Shape.Radius,
                target.Shape.Height,
                0,
                1f));

            HitboxPose pose = new HitboxPose(target.NetworkId, _targetZones);

            if (CombatHitQuery.TryHit(attack, pose, out CombatHitResult hit) == false
                || CombatHitQuery.HasVoxelVisibility(_world, attack, hit) == false)
            {
                return;
            }

            Vector3 direction = DirectionFrom(owner.FeetPosition, target.FeetPosition);
            _predictedTargets.Add(target.NetworkId);

            // Удар, попавший в чужое окно, урона не наносит — но и в пустоту не уходит.
            // Владелец знает про окно столько же, сколько сервер (срок едет полем моста),
            // поэтому показывает отбитый удар сам, а не ждёт подтверждения круг сети.
            if (target.IsParrying(tick))
            {
                _sparks.PredictParry(new CombatParryMessage(
                    target.NetworkId,
                    owner.NetworkId,
                    hit.TargetPoint,
                    state.ActionClaimedTick));

                return;
            }

            // Множители урона — статы обеих сторон. На хосте они лежат в самих сущностях,
            // у чистого клиента приезжают полями моста в зеркала; спрашивает их одна функция.
            GameEntity ownerEntity = _game.GetEntityWithNetworkId(owner.NetworkId);
            GameEntity targetEntity = _game.GetEntityWithNetworkId(target.NetworkId);

            for (int effectIndex = 0; effectIndex < action.Effects.Count; effectIndex++)
            {
                DamageCombatEffectData damage = action.Effects[effectIndex] as DamageCombatEffectData;

                if (damage == null)
                    continue;

                float amount = PredictedHitDamage.Of(damage.Amount, hit.DamageMultiplier, ownerEntity, targetEntity);

                CombatFeedbackMessage message = new CombatFeedbackMessage(
                    owner.NetworkId,
                    target.NetworkId,
                    CombatSourceKind.Action,
                    state.ActionId,
                    (ushort)effectIndex,
                    state.ActionClaimedTick,
                    amount,
                    hit.TargetPoint,
                    direction,
                    true
                );

                Present(message);
            }
        }

        /// <remarks>
        /// Набор проверок обязан совпадать с серверным, иначе предсказание рисует цифры там,
        /// где урона не было. Неуязвимость приезжает от сервера номером тика: вывести её
        /// на клиенте неоткуда — ни защиты появления, ни кадров рывка чужой сущности
        /// у зрителя нет.
        ///
        /// Парирования здесь нет намеренно: попавший в окно удар — это не отказ, а другое
        /// событие. Геометрию ему считают ту же самую, а вместо цифры урона показывают
        /// искры и отдачу, поэтому ветка стоит ниже, уже после проверки попадания.
        /// </remarks>
        private static bool CanPredictPlayerDamage(CharacterView source, CharacterView target, uint tick)
        {
            return source.IsDead == false
                && target.IsDead == false
                && target.IsInvulnerable(tick) == false
                && source.TryGetTeam(out byte sourceTeam, out bool sourcePvP)
                && target.TryGetTeam(out byte targetTeam, out bool targetPvP)
                && sourcePvP
                && targetPvP
                && sourceTeam != targetTeam;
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

        /// <remarks>
        /// Правится только текст: вспышка, hit-stop и отдача уже показаны предсказанием, и второй
        /// раз они читались бы вторым ударом.
        /// </remarks>
        private void CorrectShownAmount(CombatFeedbackMessage message)
        {
            CombatFeedbackKey key = new CombatFeedbackKey(message);

            foreach (DamageNumberVisual number in _numbers)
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

            if (_characters.TryGetByNetworkId(message.TargetNetworkId, out CharacterView victim))
            {
                numberPosition = (Vector3)victim.FeetPosition
                    + Vector3.up * (victim.Shape.Height + DAMAGE_NUMBER_HEIGHT_GAP);
                victim.ApplyDamageReaction(message.Direction, now, settings);

                if (victim.IsOwner)
                    _camera.Kick(message.Direction, settings.CameraKickDegrees, settings.CameraKickSeconds);
            }

            _numbers.Add(new DamageNumberVisual(
                new CombatFeedbackKey(message),
                message.Amount,
                numberPosition,
                settings.DamageNumberLifetimeSeconds,
                settings.DamageNumberRise
            ));

            if (_characters.TryGetByNetworkId(message.SourceNetworkId, out CharacterView source) && source.IsOwner)
                source.ApplyHitStop(now, settings.HitStopSeconds);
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
            _targetBuffer.Clear();

            foreach (CharacterView view in _characters.Views)
            {
                if (view.IsAlive == false || view.NetworkId == 0u || view.NetworkId == ownerNetworkId)
                    continue;

                if (view.Shape.Radius <= 0f || view.Shape.Height <= 0f)
                    continue;

                _targetBuffer.Add(view);
            }

            _targetBuffer.Sort(_byNetworkId);
        }

        private void AdvanceVisuals(float deltaTime)
        {
            for (int index = _numbers.Count - 1; index >= 0; index--)
            {
                if (_numbers[index].Advance(deltaTime, _camera.transform))
                    continue;

                _numbers[index].Destroy();
                _numbers.RemoveAt(index);
            }
        }

        private void DestroyVisuals()
        {
            for (int index = 0; index < _numbers.Count; index++)
                _numbers[index].Destroy();

            _numbers.Clear();
        }

        private static Vector3 DirectionFrom(float3 source, float3 target)
        {
            float3 direction = target - source;
            direction.y = 0f;

            return math.lengthsq(direction) > math.EPSILON
                ? (Vector3)math.normalize(direction)
                : Vector3.forward;
        }

        private sealed class DamageNumberVisual
        {
            private readonly GameObject _object;
            private readonly TextMeshPro _text;
            private readonly float _lifetime;
            private readonly float _rise;
            private readonly Vector3 _startPosition;
            private float _age;

            public DamageNumberVisual(CombatFeedbackKey key, float amount, Vector3 position, float lifetime, float rise)
            {
                Key = key;
                _lifetime = Mathf.Max(Mathf.Epsilon, lifetime);
                _rise = Mathf.Max(0f, rise);
                _startPosition = position;
                _object = new GameObject("CombatDamageNumber");
                _object.transform.position = position;
                _object.transform.localScale = Vector3.one * DAMAGE_NUMBER_SCALE;
                _text = _object.AddComponent<TextMeshPro>();
                _text.fontSize = DAMAGE_NUMBER_FONT_SIZE;
                _text.alignment = TextAlignmentOptions.Center;
                _text.fontStyle = FontStyles.Bold;
                _text.color = DamageNumberColor;
                _text.sortingOrder = DAMAGE_NUMBER_SORTING_ORDER;
                ShowAmount(amount);
            }

            /// <summary>Какое попадание показывает цифра: по нему её находит поправка от сервера.</summary>
            public CombatFeedbackKey Key { get; }

            public void ShowAmount(float amount)
            {
                int shownAmount = Mathf.RoundToInt(amount);
                _text.text = shownAmount.ToString();
            }

            public bool Advance(float deltaTime, Transform cameraTransform)
            {
                _age += Mathf.Max(0f, deltaTime);
                float progress = Mathf.Clamp01(_age / _lifetime);
                Color color = _text.color;

                color.a = 1f - progress;
                _text.color = color;
                _object.transform.position = _startPosition + Vector3.up * (_rise * progress);

                if (cameraTransform != null)
                    _object.transform.rotation = cameraTransform.rotation;

                return _age < _lifetime;
            }

            public void Destroy()
            {
                UnityEngine.Object.Destroy(_object);
            }
        }
    }
}
