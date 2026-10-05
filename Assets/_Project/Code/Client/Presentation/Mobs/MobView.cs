using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Одно существо на экране: тело на арматуре M6, поза атаки, вспышка и падение.</summary>
    /// <remarks>
    /// Тело собирается тем же <see cref="CreatureAssembler"/>, что у отладочного водителя, и ложится
    /// под сетевой корень: его возит <c>NetworkTransform</c>, а ноги ставит тот же шагатель.
    /// Вид, форма, смерть и действие — компоненты сущности по номеру: у клиента их кладёт в зеркало
    /// репликатор, у хоста это серверная сущность. Вид может прийти не в первый кадр, поэтому тело
    /// собирается в первом кадре, где он известен. Обводку, призрак и полоску здоровья рисует общий
    /// для всех бойцов код, а не вью существа.
    /// </remarks>
    public sealed class MobView : ICombatantView
    {
        private const float NO_FLASH = 0f;
        private const float NOT_ROLLED = 0f;
        private const ushort NO_SPECIES = 0;
        private const uint NO_NETWORK_ID = 0u;

        private readonly EntityReplicator _replicator;
        private readonly GameContext _game;
        private readonly MobVisualCatalog _catalog;
        private readonly CreatureAssembler _assembler;
        private readonly MobAttackPoser _attackPoser;
        private readonly IWorld _world;
        private readonly MobNetworkBridge _bridge;
        private readonly RigSmoothing _smoothing = new RigSmoothing();
        private readonly CharacterHitReaction _hitReaction = new CharacterHitReaction();
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly List<string> _errors = new List<string>();

        private CreatureBody _body;
        private bool _hasFailedToAssemble;
        private bool _hasAppliedFlash;
        private float _deathRoll;

        public MobView(
            EntityReplicator replicator,
            GameContext game,
            MobVisualCatalog catalog,
            CreatureAssembler assembler,
            MobAttackPoser attackPoser,
            IWorld world
        )
        {
            _replicator = replicator;
            _bridge = replicator.GetComponent<MobNetworkBridge>();
            _game = game;
            _catalog = catalog;
            _assembler = assembler;
            _attackPoser = attackPoser;
            _world = world;
        }

        public bool IsAlive => _replicator != null;
        public uint NetworkId => IsAlive ? _replicator.NetworkId : NO_NETWORK_ID;

        /// <remarks>Существом не владеет никто: им правит сервер.</remarks>
        public bool IsOwner => false;

        public float3 FeetPosition => IsAlive ? (float3)_replicator.transform.position : float3.zero;

        /// <remarks>Поза атаки — косметика тела: целится перекрестие в сетевой корень, туда же бьёт сервер.</remarks>
        public float3 VisibleFeetPosition => FeetPosition;

        public Vector3 VisibleHeadTop
        {
            get
            {
                Vector3 fallback = (Vector3)VisibleFeetPosition + Vector3.up * Shape.Height;
                Transform head = _body?.Rig.BoneOf(CreatureBone.Head);

                return CombatantHeadTop.Of(head, _body?.Renderers, fallback);
            }
        }

        /// <remarks>Стреляющих существ ещё нет: снаряд выходит из той же точки груди, что у симуляции.</remarks>
        public Vector3 VisibleLaunchPoint => ProjectileLaunchPoint.AtChestOf(VisibleFeetPosition, Shape.Height);

        public MovementBody Shape
        {
            get
            {
                GameEntity mob = Entity;
                bool hasShape = mob != null && mob.hasCapsuleShape;

                if (hasShape == false)
                    return default(MovementBody);

                return new MovementBody
                {
                    Radius = mob.capsuleShape.Radius,
                    Height = mob.capsuleShape.Height
                };
            }
        }

        /// <summary>Сущность существа: серверная у хоста, зеркало у клиента. <c>null</c>, пока номер не приехал.</summary>
        private GameEntity Entity
        {
            get
            {
                uint networkId = NetworkId;
                GameEntity entity = networkId == NO_NETWORK_ID ? null : _game.GetEntityWithNetworkId(networkId);
                bool isLive = entity != null && entity.isEnabled;

                return isLive ? entity : null;
            }
        }

        public void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            _hitReaction.StartWithFlash(direction, now, settings);
        }

        /// <param name="tick">Тик сети и доля <paramref name="alpha"/> внутри него — для сглаживания на хосте.</param>
        public void Update(float deltaTime, uint tick, float alpha)
        {
            GameEntity mob = IsAlive ? Entity : null;

            if (mob == null)
                return;

            TryAssemble(mob);

            if (_body == null)
                return;

            if (mob.isDead)
            {
                StopSmoothing();
                _body.ResetStaggerPose();
                FallOnSide(deltaTime);
            }
            else
            {
                Animate(mob, deltaTime, tick, alpha);
            }

            ApplyFlash(Time.unscaledTime);
        }

        public void Destroy()
        {
            _body?.Destroy();
            _body = null;
        }

        private void TryAssemble(GameEntity mob)
        {
            ushort speciesId = mob.hasMobSpeciesId ? mob.mobSpeciesId.Value : NO_SPECIES;
            bool canAssemble = _body == null && _hasFailedToAssemble == false && speciesId != NO_SPECIES;

            if (canAssemble == false)
                return;

            if (_catalog.TryGetBody(speciesId, out CreatureSpecies species) == false || IsAssemblable(species) == false)
            {
                _hasFailedToAssemble = true;
                Debug.LogError("Существу вида " + speciesId + " нечего надеть: нет тела в каталоге отображения мобов или оно не собирается.");

                return;
            }

            Transform root = _replicator.transform;
            _body = _assembler.Assemble(species, root.position, root.rotation);
            _body.Root.transform.SetParent(root, false);
            _body.Root.transform.localPosition = Vector3.zero;
            _body.Root.transform.localRotation = Quaternion.identity;
        }

        /// <summary>На хосте рисует тело между тиками: сетевой корень там прыгает раз в тик.</summary>
        /// <remarks>
        /// Двигается корень тела, а не сетевой корень: его читает <c>NetworkTransform</c> и разослал бы сдвиг всем.
        /// Выпад атаки поза уже положила в <c>localPosition</c> корня тела — он переносится в сглаженную позу.
        /// Писать мировую позу до позы атаки нельзя: та перезаписывала её, тело на хосте снова прыгало раз в тик,
        /// и шагатель, берущий скорость по сдвигу корня тела, дёргал лапы.
        /// </remarks>
        private void SmoothBody(uint tick, float alpha)
        {
            if (_bridge == null || _bridge.NeedsOwnSmoothing == false)
            {
                _smoothing.Reset();

                return;
            }

            Transform root = _replicator.transform;
            Vector3 lunge = _body.Root.transform.localPosition;
            _smoothing.Sample(tick, root.position, root.rotation);

            quaternion rotation = _smoothing.RotationAt(alpha);
            float3 position = _smoothing.PositionAt(alpha) + math.mul(rotation, (float3)lunge);
            _body.Root.transform.SetPositionAndRotation(position, rotation);
        }

        private void StopSmoothing()
        {
            _smoothing.Reset();
            _body.Root.transform.localPosition = Vector3.zero;
        }

        private bool IsAssemblable(CreatureSpecies species)
        {
            _errors.Clear();

            return CreatureSpeciesValidator.TryValidate(species, _errors);
        }

        /// <remarks>
        /// Поза атаки ставится до шагателя: её выпад сдвигает тело под корнем, и лапы переставляются
        /// по этому смещению, как при настоящем рывке. Опору даёт реплицированный <c>Grounded</c>: волколак
        /// прыгает через разрывы по пути, и в прыжке шагатель держит лапы в воздухе.
        /// </remarks>
        private void Animate(GameEntity mob, float deltaTime, uint tick, float alpha)
        {
            CombatActionState action = mob.hasCombatActionState
                ? mob.combatActionState.Value
                : CombatActionStateMachine.Idle;
            CombatActionPhase phase = (CombatActionPhase)action.PhaseIndex;
            _body.IsPerformingAction = action.ActionId != (ushort)CombatActionId.None && phase != CombatActionPhase.Neutral;

            _attackPoser.Advance(_body, action.DefinitionId, phase, action.PhaseStartedAtTick, deltaTime);

            // После позы атаки и до шагателя: он берёт скорость тела по сдвигу корня тела за кадр.
            SmoothBody(tick, alpha);

            // Подъём на ступень — не полёт: лапы всходят своими шагами, а не поджимаются в воздухе.
            bool isGrounded = mob.isGrounded || mob.hasSteppingUp;
            bool isStaggered = StaggerPresentationRules.IsActiveAt(mob, _replicator.TimeManager.Tick);
            _body.IsFlightRequested = _body.HasWings && isStaggered == false;
            CreaturePoser.Pose(_body, isGrounded, deltaTime, _world, isStaggered, _body.Species.Animation.Body.HeadStagger, mob.isSwimming);
        }

        /// <remarks>Поза на смерти застывает, а тело валится на бок: так смерть видна, пока оно не исчезло.</remarks>
        private void FallOnSide(float deltaTime)
        {
            MobDeathSettings death = _catalog.Death;
            float rollPerSecond = death.RollDegrees / death.RollSeconds;
            _deathRoll = Mathf.Min(death.RollDegrees, _deathRoll + rollPerSecond * deltaTime);

            bool isRolling = _deathRoll > NOT_ROLLED;

            if (isRolling)
                _body.Root.transform.localRotation = Quaternion.AngleAxis(_deathRoll, Vector3.forward);
        }

        private void ApplyFlash(float now)
        {
            if (_hitReaction.TryGetFlash(now, out float weight))
            {
                DamageFlashPainter.Paint(_body.Renderers, _properties, _hitReaction.FlashColor, weight);
                _hasAppliedFlash = weight > NO_FLASH;

                return;
            }

            if (_hasAppliedFlash == false)
                return;

            DamageFlashPainter.Paint(_body.Renderers, _properties, _hitReaction.FlashColor, NO_FLASH);
            _hasAppliedFlash = false;
        }
    }
}
