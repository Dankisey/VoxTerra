using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <remarks>
    /// Тело ложится под сетевой корень: его возит <c>NetworkTransform</c>. Вид может прийти не в первый кадр,
    /// поэтому тело собирается в первом кадре, где он известен.
    /// </remarks>
    public sealed class MobView : ICombatantView
    {
        private const float NO_FLASH = 0f;
        private const ushort NO_SPECIES = 0;
        private const uint NO_NETWORK_ID = 0u;

        private readonly CombatantRenderParts _renderParts = new CombatantRenderParts();
        private readonly EntityReplicator _replicator;
        private readonly GameContext _game;
        private readonly MobVisualCatalog _catalog;
        private readonly CreatureAssembler _assembler;
        private readonly MobAttackPoser _attackPoser;
        private readonly CombatCatalog _combat;
        private readonly ActionPresentationCatalog _presentation;
        private readonly IWorld _world;
        private readonly MobNetworkBridge _bridge;
        private readonly RigSmoothing _smoothing = new RigSmoothing();
        private readonly HeldBodyPlacement _heldPlacement = new HeldBodyPlacement();

        /// <summary>Тело, которое рука этого существа хватает или держит в нынешнем кадре.</summary>
        private MobView _bodyInHand;
        private readonly CharacterHitReaction _hitReaction = new CharacterHitReaction();
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly List<string> _errors = new List<string>();

        private CreatureBody _body;
        private MobHumanoidPose _humanoid;
        private MobStatusPresentation _statusPresentation;
        private bool _hasFailedToAssemble;
        private bool _hasAppliedFlash;

        public MobView(
            EntityReplicator replicator,
            GameContext game,
            MobVisualCatalog catalog,
            CreatureAssembler assembler,
            MobAttackPoser attackPoser,
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
            IWorld world
        )
        {
            _replicator = replicator;
            _bridge = replicator.GetComponent<MobNetworkBridge>();
            _game = game;
            _catalog = catalog;
            _assembler = assembler;
            _attackPoser = attackPoser;
            _combat = combat;
            _presentation = presentation;
            _world = world;
        }

        public bool ExistsInScene => _replicator != null;
        public CombatantRenderParts RenderParts => _renderParts;

        public uint NetworkId => ExistsInScene ? _replicator.NetworkId : NO_NETWORK_ID;

        /// <remarks>Существом не владеет никто: им правит сервер.</remarks>
        public bool IsOwner => false;

        public float3 FeetPosition => ExistsInScene ? (float3)_replicator.transform.position : float3.zero;

        /// <remarks>Поза атаки — косметика тела: целится перекрестие в сетевой корень, туда же бьёт сервер.</remarks>
        public float3 VisibleFeetPosition => FeetPosition;

        /// <remarks>Корень собранного тела. <c>null</c>, пока вид не приехал и тело не собрано.</remarks>
        public Transform VisibleBody
        {
            get
            {
                bool hasBody = _body != null && _body.Root != null;

                return hasBody ? _body.Root.transform : null;
            }
        }

        public Transform HeadBone => _body?.Rig.BoneOf(CreatureBone.Head);

        /// <summary>Кисть без оружия, которой существо хватает своих; у не-гуманоида её нет.</summary>
        public Transform FreeHand => _humanoid?.FreeHand;

        public Transform TorsoBone => _body != null ? CombatantTorsoBone.Of(_body.Rig) : null;

        public Vector3 VisibleHeadTop
        {
            get
            {
                Vector3 fallback = (Vector3)VisibleFeetPosition + Vector3.up * Shape.Height;
                Transform head = _body?.Rig.BoneOf(CreatureBone.Head);

                return CombatantHeadTop.Of(head, _renderParts.BodyRenderers, fallback);
            }
        }

        /// <remarks>У стрелка визуал выходит между кистями и затем сходится с серверной дугой от груди.</remarks>
        public Vector3 VisibleLaunchPoint => _humanoid != null
            ? _humanoid.VisibleLaunchPoint
            : (Vector3)ProjectileLaunchPoint.AtChestOf(VisibleFeetPosition, Shape.Height);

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

        /// <summary>Отклик на попадание: у гуманоида он же наклоняет корпус и останавливает кадр, как у игрока.</summary>
        private CharacterHitReaction HitReaction => _humanoid != null ? _humanoid.Pose.HitReaction : _hitReaction;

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

        /// <remarks>У существа действие — его атака: определение по номеру из реплицированного состояния.</remarks>
        public bool TryGetVisibleActionDefinition(out VisibleCombatAction action, out CombatActionDefinition definition)
        {
            action = default(VisibleCombatAction);
            definition = null;
            GameEntity mob = ExistsInScene ? Entity : null;
            bool hasAction = mob != null && mob.hasCombatActionState && mob.combatActionState.Value.ActionId != (ushort)CombatActionId.None;

            if (hasAction == false || _combat == null)
                return false;

            CombatActionState state = mob.combatActionState.Value;
            action = new VisibleCombatAction(
                state.ActionId,
                state.ComboIndex,
                state.ActionInstanceId,
                state.ActionStartedAtTick,
                true,
                state.PhaseIndex,
                state.PhaseStartedAtTick,
                state.PhaseEndsAtTick
            );
            definition = _combat.Definitions.ActionById(state.DefinitionId);

            return definition != null;
        }

        public bool TryGetPointNearBone(CreatureBone bone, Vector3 offset, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            Transform boneTransform = _body?.Rig.BoneOf(bone);

            if (boneTransform == null)
                return false;

            rotation = _body.Rig.transform.rotation;
            position = boneTransform.position + rotation * offset;

            return true;
        }

        public void AddZoneMeshesTo(byte zone, List<MeshFilter> meshes)
        {
            if (_body != null)
                BodyZoneMeshes.AddTo(zone, _body.Rig, _renderParts.BodyRenderers, meshes);
        }

        public void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            HitReaction.StartWithFlash(direction, now, settings);
        }

        /// <param name="tick">Тик сети и доля <paramref name="alpha"/> внутри него — для сглаживания на хосте.</param>
        public void Update(float deltaTime, uint tick, float alpha)
        {
            MobView bodyInHand = _bodyInHand;
            _bodyInHand = null;
            GameEntity mob = ExistsInScene ? Entity : null;

            if (mob == null)
            {
                _statusPresentation?.Hide();

                return;
            }

            AssembleBodyIfMissing(mob);

            if (_body == null)
                return;

            // Мёртвое тело замирает: его прячет и рассыпает на кубики DeathShatterPresentationService.
            if (_humanoid != null)
            {
                AnimateHumanoid(mob, bodyInHand, deltaTime, tick, alpha);
            }
            else if (mob.isDead)
            {
                StopSmoothing();
                _body.ResetStaggerPose();
            }
            else
            {
                Animate(mob, deltaTime, tick, alpha);
            }

            ApplyFlash(Time.unscaledTime);
        }

        /// <summary>Номер того, чья рука выбрала или держит это существо.</summary>
        public bool TryGetHolderNetworkId(out uint holderNetworkId)
        {
            GameEntity mob = ExistsInScene ? Entity : null;
            bool isHeld = mob != null && mob.hasHeldBody;
            holderNetworkId = isHeld ? mob.heldBody.HolderNetworkId : NO_NETWORK_ID;

            return isHeld;
        }

        /// <summary>Рука этого существа хватает или держит <paramref name="body"/> в нынешнем кадре: кисть потянется к нему.</summary>
        /// <remarks>Задаётся до позы кадра и забывается в ней.</remarks>
        public void ReachFor(MobView body)
        {
            _bodyInHand = body;
        }

        /// <summary>Тело в руке показывается на кисти держащего; без держащего возвращается на своё место.</summary>
        /// <remarks>Зовётся после поз всех существ кадра: кисть держащего уже стоит там, где её видно.</remarks>
        public void HangOnHolderHand(MobView holder, uint tick, float deltaTime)
        {
            GameEntity mob = ExistsInScene ? Entity : null;

            if (mob == null || _body == null || _humanoid == null)
                return;

            CharacterCarriedPoseSettings settings = _body.Species.Animation.Body.CarriedPose;
            Transform root = _body.Root.transform;
            Transform hand = holder?.FreeHand;
            bool isOnHand = mob.hasHeldBody && mob.isDead == false && hand != null && IsGrabbedAt(mob.heldBody, tick);

            if (isOnHand == false)
            {
                _heldPlacement.LeaveHand(root, deltaTime, settings);

                return;
            }

            _heldPlacement.HangOnHand(root, hand, holder.VisibleBody.rotation, _body.Rig.ArmatureScale, settings);
        }

        /// <remarks>После переноса тела на видимую кисть: искры следуют окончательному месту тела этого кадра.</remarks>
        public void UpdateStatusPresentation(uint tick, float deltaTime)
        {
            if (_body == null)
                return;

            GameEntity mob = ExistsInScene ? Entity : null;
            Vector3 feet = _body.Root.transform.position;
            _statusPresentation?.Update(mob, tick, deltaTime, feet, Shape.Height, Shape.Radius);
        }

        public void Destroy()
        {
            _statusPresentation?.Destroy();
            _statusPresentation = null;
            _heldPlacement.Reset();
            _humanoid?.Destroy();
            _humanoid = null;
            _body?.Destroy();
            _body = null;
        }

        private void AssembleBodyIfMissing(GameEntity mob)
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
            _body = _assembler.Assemble(species, root.position, root.rotation, _renderParts);
            _body.Root.transform.SetParent(root, false);
            _body.Root.transform.localPosition = Vector3.zero;
            _body.Root.transform.localRotation = Quaternion.identity;
            _statusPresentation = new MobStatusPresentation(_body.Renderers, _catalog, speciesId);

            if (_catalog.TryGetWeapon(speciesId, out MobWeaponVisual weapon))
            {
                if (weapon.IsValid == false)
                    Debug.LogError("Существу вида " + speciesId + " не задано корректное оружие отображения.");
                else
                    _humanoid = new MobHumanoidPose(_body, weapon, _combat, _presentation, _world);
            }
        }

        /// <remarks>
        /// Выпад атаки уже лежит в <c>localPosition</c> корня тела и переносится в сглаженную позу: мировая поза,
        /// записанная до позы атаки, перезаписывалась бы ею, и тело на хосте прыгало раз в тик.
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
        /// Поза атаки ставится до шагателя: её выпад сдвигает тело под корнем, и лапы переставляются по этому
        /// смещению, как при настоящем рывке.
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
            PoseClock clock = new PoseClock(tick, alpha, deltaTime, Time.unscaledTime);
            CreaturePoser.Pose(_body, isGrounded, clock, _world, isStaggered, _body.Species.Animation.Body.HeadStagger, mob.isSwimming);
        }

        /// <remarks>
        /// Гуманоида ведёт общий исполнитель позы, как игрока; мёртвого — тоже, чтобы слои сбросились, а сглаживание
        /// корня тела остаётся общим путём мобов.
        /// </remarks>
        private void AnimateHumanoid(GameEntity mob, MobView bodyInHand, float deltaTime, uint tick, float alpha)
        {
            CombatActionState action = mob.hasCombatActionState
                ? mob.combatActionState.Value
                : CombatActionStateMachine.Idle;

            if (mob.isDead)
            {
                StopSmoothing();
            }
            else
            {
                // Выпад атаки пишется в localPosition корня тела до сглаживания: оно читает его оттуда, а без
                // сброса принимало бы за выпад свой прошлый сдвиг и уводило тело от сетевой позиции.
                CombatActionPhase phase = (CombatActionPhase)action.PhaseIndex;
                _attackPoser.Advance(_body, action.DefinitionId, phase, action.PhaseStartedAtTick, deltaTime);
                SmoothBody(tick, alpha);
            }

            float3 aimPoint = AimPointOf(mob);
            MobPoseFrame frame = new MobPoseFrame
            {
                Action = action,
                AimPoint = aimPoint,
                LookPoint = LookPointOf(mob, aimPoint),
                Shape = Shape,
                IsGrounded = mob.isGrounded,
                IsStaggered = StaggerPresentationRules.IsActiveAt(mob, _replicator.TimeManager.Tick),
                IsDead = mob.isDead,
                StepUpDirection = mob.hasSteppingUp ? mob.steppingUp.Direction : float3.zero,
                IsSwimming = mob.isSwimming,
                IsAlert = mob.isMobAlert,
                Climb = mob.hasClimb ? mob.climb.Value : default(ClimbState),
                IsHeld = mob.hasHeldBody && IsGrabbedAt(mob.heldBody, tick),
                IsThrown = mob.hasThrownBody,
                FreeHandReach = FreeHandReachOf(mob, bodyInHand, action, tick, alpha)
            };
            PoseClock clock = new PoseClock(tick, alpha, deltaTime, Time.unscaledTime);

            _humanoid.Drive(frame, clock);
            _body.FitTorso();
        }

        /// <summary>Кисть тянется к шкирке тела в руке: в тик захвата она на ней, где бы тело ни стояло.</summary>
        /// <remarks>
        /// Шкирка берётся от места, где сервер держит тело до захвата, а не от его показа: место не меняется, и кисть
        /// в тик захвата приходит туда же, откуда тело поднимается.
        /// </remarks>
        private HandReach FreeHandReachOf(GameEntity mob, MobView bodyInHand, in CombatActionState action, uint tick, float alpha)
        {
            GameEntity body = bodyInHand != null && bodyInHand.ExistsInScene ? bodyInHand.Entity : null;
            bool canReach = mob.isDead == false && body != null && body.hasHeldBody && body.isDead == false && bodyInHand._body != null;

            if (canReach == false)
                return HandReach.None;

            HeldBodyComponent held = body.heldBody;
            CharacterCarriedPoseSettings settings = bodyInHand._body.Species.Animation.Body.CarriedPose;
            float bodyScale = bodyInHand._body.Rig.ArmatureScale;
            Vector3 scruff = HeldBodyPlacement.ScruffOf(held.GrabbedFrom, VisibleBody.rotation, bodyScale, settings);
            float share = HeldBodyPlacement.ReachShareOf(held, action.ActionStartedAtTick, tick, alpha);

            return new HandReach(scruff, share);
        }

        /// <remarks>До тика захвата выбранное тело ещё стоит и ждёт руку.</remarks>
        private static bool IsGrabbedAt(HeldBodyComponent held, uint tick)
        {
            int ticksSinceGrab = (int)(tick - held.GrabbedAtTick);

            return ticksSinceGrab >= 0;
        }

        private float3 AimPointOf(GameEntity mob)
        {
            const float FALLBACK_AIM_DISTANCE = 16f;

            if (mob.hasMobAimPoint)
                return mob.mobAimPoint.Value;

            float3 chest = ProjectileLaunchPoint.AtChestOf(FeetPosition, Shape.Height);

            return chest + (float3)_body.Root.transform.forward * FALLBACK_AIM_DISTANCE;
        }

        /// <remarks>Цель берётся по реплицированному номеру; без её формы голова смотрит в точку выстрела.</remarks>
        private float3 LookPointOf(GameEntity mob, float3 aimPoint)
        {
            const float FACE_HEIGHT_SHARE = 0.85f;

            if (mob.hasMobAimPoint == false)
                return aimPoint;

            uint targetNetworkId = mob.mobAimPoint.TargetNetworkId;
            GameEntity target = targetNetworkId == NO_NETWORK_ID ? null : _game.GetEntityWithNetworkId(targetNetworkId);
            bool canSeeTarget = target != null && target.hasPosition && target.hasCapsuleShape;

            if (canSeeTarget == false)
                return aimPoint;

            float faceHeight = target.capsuleShape.Height * FACE_HEIGHT_SHARE;

            return target.position.Value + new float3(0f, faceHeight, 0f);
        }

        private void ApplyFlash(float now)
        {
            CharacterHitReaction hitReaction = HitReaction;

            if (hitReaction.TryGetFlash(now, out float weight))
            {
                DamageFlashPainter.Paint(_body.Renderers, _properties, hitReaction.FlashColor, weight);
                _hasAppliedFlash = weight > NO_FLASH;

                return;
            }

            if (_hasAppliedFlash == false)
                return;

            DamageFlashPainter.Paint(_body.Renderers, _properties, hitReaction.FlashColor, NO_FLASH);
            _hasAppliedFlash = false;
        }
    }
}
