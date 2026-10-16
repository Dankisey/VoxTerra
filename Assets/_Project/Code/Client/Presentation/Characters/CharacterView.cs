using System.Collections.Generic;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <remarks>
    /// Масштаб, внешность и оружие проверяются каждый кадр: они приезжают полями и в момент спавна могут ещё
    /// не прийти, а сравнение с прошлым значением почти бесплатно.
    /// </remarks>
    public sealed class CharacterView : ICombatantView
    {
        private const float BETWEEN_HANDS = 0.5f;

        private readonly CombatantRenderParts _renderParts = new CombatantRenderParts();
        private readonly Renderer[] _modelRenderers;
        private readonly CreatureRigView _rig;
        private readonly PlayerNetworkBridge _bridge;
        private readonly CharacterAppearanceBinding _appearance;
        private readonly CharacterActionPresentation _actions;

        private bool _isDestroyed;

        public CharacterView(
            CreatureRigView rig,
            PlayerNetworkBridge bridge,
            CharacterAssembler assembler,
            WeaponAssembler weaponAssembler,
            GliderWingAssembler gliderAssembler,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            CharacterAnimationSettings settings
        )
        {
            _rig = rig;
            _bridge = bridge;
            _modelRenderers = rig != null ? rig.GetComponentsInChildren<Renderer>(true) : new Renderer[0];

            foreach (Renderer renderer in _modelRenderers)
                _renderParts.Add(renderer, RenderPartKind.Model);

            _appearance = new CharacterAppearanceBinding(rig, assembler, _renderParts);
            HumanoidPose pose = new HumanoidPose(rig, weaponAssembler, gliderAssembler, combatCatalog, presentationCatalog, settings, _renderParts);
            _actions = new CharacterActionPresentation(bridge, combatCatalog, pose);
        }

        /// <summary>Жив ли ещё объект на сцене.</summary>
        public bool ExistsInScene => _isDestroyed == false && _rig != null && _bridge != null;

        public CreatureRigView Rig => _rig;

        public CombatantRenderParts RenderParts => _renderParts;

        public HumanoidPose Pose => _actions.Pose;

        public ClimbState Climb => ExistsInScene ? _bridge.Climb : default(ClimbState);

        public GlideState Glide => ExistsInScene ? _bridge.Glide : default(GlideState);

        /// <summary>Куда смотрит игрок: курс и наклон в радианах.</summary>
        public float2 Look => ExistsInScene ? _bridge.Look : float2.zero;

        public bool IsOwner => ExistsInScene && _bridge.IsOwner;
        public uint NetworkId => ExistsInScene ? _bridge.NetworkId : 0u;

        /// <summary>Логическая точка ступней из сетевого корня, без смещения арматуры.</summary>
        public float3 FeetPosition => ExistsInScene ? (float3)_bridge.transform.position : float3.zero;

        /// <summary>Ступни там, где персонаж нарисован: арматуру двигает сглаживание FishNet, а не корень.</summary>
        public float3 VisibleFeetPosition => ExistsInScene ? (float3)_rig.transform.position : float3.zero;

        public Transform VisibleBody => ExistsInScene ? _rig.transform : null;

        public Transform HeadBone => ExistsInScene ? _rig.BoneOf(CreatureBone.Head) : null;

        public Transform TorsoBone => ExistsInScene ? CombatantTorsoBone.Of(_rig) : null;

        public Vector3 VisibleHeadTop
        {
            get
            {
                Vector3 fallback = (Vector3)VisibleFeetPosition + Vector3.up * Shape.Height;
                Transform head = ExistsInScene ? _rig.BoneOf(CreatureBone.Head) : null;

                return CombatantHeadTop.Of(head, _renderParts.BodyRenderers, fallback);
            }
        }

        /// <remarks>
        /// Стрела лежит между кистями: тянущая держит хвост, другая — лук. Нож и дротик бросает ведущая
        /// правая кисть телесных поз. Без арматуры остаётся точка груди, из которой снаряд выпускает симуляция.
        /// </remarks>
        public Vector3 VisibleLaunchPoint
        {
            get
            {
                Vector3 chest = ProjectileLaunchPoint.AtChestOf(VisibleFeetPosition, Shape.Height);
                Transform rightHand = ExistsInScene ? _rig.BoneOf(CreatureBone.RightHand) : null;

                if (rightHand == null)
                    return chest;

                Transform leftHand = _rig.BoneOf(CreatureBone.LeftHand);
                bool isNockedArrow = _actions.IsShootingBow() && leftHand != null;

                return isNockedArrow
                    ? Vector3.Lerp(leftHand.position, rightHand.position, BETWEEN_HANDS)
                    : rightHand.position;
            }
        }

        public ushort EquippedWeaponId => ExistsInScene ? _bridge.EquippedWeaponId : (ushort)0;

        /// <summary>Курс, зафиксированный симуляцией на старте текущего рывка.</summary>
        public float DodgeYaw => ExistsInScene ? _bridge.DodgeYaw : 0f;

        /// <summary>Опора по мнению симуляции: щуп объявлял землю задолго до касания.</summary>
        public bool IsGrounded
        {
            get
            {
                if (ExistsInScene == false)
                    return false;

                PlayerSimulationState state = default(PlayerSimulationState);
                bool hasOwnState = IsOwner && TryGetSimulationState(out state);

                return hasOwnState ? state.Movement.IsGrounded : _bridge.IsGrounded;
            }
        }

        public bool IsSwimming
        {
            get
            {
                if (ExistsInScene == false)
                    return false;

                PlayerSimulationState state = default(PlayerSimulationState);
                bool hasOwnState = IsOwner && TryGetSimulationState(out state);

                return hasOwnState ? state.Movement.IsSwimming : _bridge.IsSwimming;
            }
        }

        /// <summary>Ноль — не всходит. Симуляция держит всходящего не на земле, но это не полёт.</summary>
        public float3 StepUpDirection
        {
            get
            {
                if (ExistsInScene == false)
                    return float3.zero;

                PlayerSimulationState state = default(PlayerSimulationState);
                bool hasOwnState = IsOwner && TryGetSimulationState(out state);

                return hasOwnState ? state.Movement.StepUpDirection : _bridge.StepUpDirection;
            }
        }

        /// <summary>Форма столкновений от сервера. С габаритом модели совпадать не обязана — её показывает гизмо.</summary>
        public MovementBody Shape => ExistsInScene ? _bridge.Body : default(MovementBody);

        /// <summary>Боевой режим в этом тике. Ответ целиком у моста: граница режима чужого — в его счётчике тиков.</summary>
        public bool IsCombatMode(uint tick)
        {
            return ExistsInScene && _bridge.IsInCombatMode(tick);
        }

        public bool IsDodging(uint tick)
        {
            return ExistsInScene && _bridge.IsDodging(tick);
        }

        public bool TryGetCombatAction(out ushort actionId, out byte phaseIndex, out byte comboIndex, out float lockedYaw)
        {
            if (ExistsInScene)
                return _bridge.TryGetCombatAction(out actionId, out phaseIndex, out comboIndex, out lockedYaw);

            actionId = 0;
            phaseIndex = 0;
            comboIndex = 0;
            lockedYaw = 0f;

            return false;
        }

        public bool TryGetVisibleActionDefinition(out VisibleCombatAction action, out CombatActionDefinition definition)
        {
            if (ExistsInScene)
                return _actions.TryGetVisibleActionDefinition(out action, out definition);

            action = default(VisibleCombatAction);
            definition = null;

            return false;
        }

        /// <summary>Точка рядом с костью в позе этого кадра: смещение задано в осях персонажа.</summary>
        public bool TryGetPointNearBone(CreatureBone bone, Vector3 offset, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;

            Transform boneTransform = ExistsInScene ? _rig.BoneOf(bone) : null;

            if (boneTransform == null)
                return false;

            rotation = _rig.transform.rotation;
            position = boneTransform.position + rotation * offset;

            return true;
        }

        /// <summary>Предсказываемое состояние — есть только у своего игрока.</summary>
        public bool TryGetSimulationState(out PlayerSimulationState state)
        {
            state = default(PlayerSimulationState);

            return ExistsInScene && _bridge.TryGetSimulationState(out state);
        }

        public void ApplyHitStop(float now, float durationSeconds)
        {
            Pose.HitReaction.ApplyHitStop(now, durationSeconds);
        }

        public bool IsHitStopped(float now)
        {
            return Pose.HitReaction.IsHitStopped(now);
        }

        public void AddZoneMeshesTo(byte zone, List<MeshFilter> meshes)
        {
            if (ExistsInScene)
                BodyZoneMeshes.AddTo(zone, _rig, _renderParts.BodyRenderers, meshes);
        }

        public void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            Pose.HitReaction.StartWithFlash(direction, now, settings);
        }

        /// <summary>Тот же толчок в тело, но без красной вспышки: у отбитого удара урона нет.</summary>
        public void ApplyPushReaction(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            Pose.HitReaction.StartWithoutFlash(direction, now, settings);
        }

        public bool TryGetDamageReaction(float now, out Vector3 direction, out float leanDegrees)
        {
            return Pose.HitReaction.TryGetLean(now, out direction, out leanDegrees);
        }

        /// <summary>Вход кадра позы из сети: у владельца — предсказанное, у зрителя — зеркало сервера.</summary>
        /// <remarks>Прерывание и смерть дописывает тот, кто ведёт кадр: вью их не знает.</remarks>
        /// <param name="combatContent">Числа прицела от сервера: без них лук смотрит по взгляду.</param>
        public HumanoidPoseInput ReadPoseInput(in PoseClock clock, IWorld world, CombatContentState combatContent)
        {
            Transform root = _bridge.transform;

            HumanoidPoseInput input = new HumanoidPoseInput
            {
                Clock = clock,
                Action = _actions.ReadActionInput(clock.Tick),
                RootPosition = root.position,
                RootRotation = root.rotation,
                NeedsOwnSmoothing = _bridge.NeedsOwnSmoothing,
                Look = Look,
                IsGrounded = IsGrounded,
                IsSwimming = IsSwimming,
                StepUpDirection = StepUpDirection,
                Climb = Climb,
                Glide = Glide,
                Shape = Shape
            };

            input.HasBowAim = _actions.TryReadBowAim(world, combatContent, input.Action, out input.BowAimPoint, out input.BowProjectile);

            return input;
        }

        public void Update(uint tick)
        {
            if (ExistsInScene == false)
                return;

            _appearance.Refresh(_bridge.Body, _bridge.Appearance);
            _actions.Refresh(tick, _appearance, Time.unscaledTime);
            _appearance.FitTorso();
        }

        public void Destroy()
        {
            _isDestroyed = true;
            _actions.Destroy();
            _appearance.Destroy();

            foreach (Renderer renderer in _modelRenderers)
                _renderParts.Remove(renderer);
        }
    }
}
