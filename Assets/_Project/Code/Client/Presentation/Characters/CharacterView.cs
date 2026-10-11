using System.Collections.Generic;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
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

        private readonly CreatureRigView _rig;
        private readonly PlayerNetworkBridge _bridge;
        private readonly CharacterAssembler _assembler;
        private readonly CombatCatalog _combatCatalog;
        private readonly HumanoidPose _pose;

        private CharacterAssembly _assembly;
        private AppearanceSet _appliedAppearance;
        private float _appliedHeight;
        private bool _hasAppliedDamageFlash;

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
            _assembler = assembler;
            _combatCatalog = combatCatalog;
            _pose = new HumanoidPose(rig, weaponAssembler, gliderAssembler, combatCatalog, presentationCatalog, settings);
        }

        /// <summary>Жив ли ещё объект на сцене.</summary>
        public bool ExistsInScene => _rig != null && _bridge != null;

        public CreatureRigView Rig => _rig;

        public HumanoidPose Pose => _pose;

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

                return CombatantHeadTop.Of(head, _assembly?.Renderers, fallback);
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
                bool isNockedArrow = IsShootingBow() && leftHand != null;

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
            action = default(VisibleCombatAction);
            definition = null;

            bool hasAction = ExistsInScene && _bridge.TryGetVisibleAction(out action);

            return hasAction && VisibleActionDefinitionFinder.TryFind(
                _combatCatalog,
                _bridge.EquippedWeaponId,
                _bridge.Abilities,
                action,
                out definition
            );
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
            _pose.HitReaction.ApplyHitStop(now, durationSeconds);
        }

        public bool IsHitStopped(float now)
        {
            return _pose.HitReaction.IsHitStopped(now);
        }

        public void AddZoneMeshesTo(byte zone, List<MeshFilter> meshes)
        {
            if (ExistsInScene)
                BodyZoneMeshes.AddTo(zone, _rig, _assembly?.Renderers, meshes);
        }

        public void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            _pose.HitReaction.StartWithFlash(direction, now, settings);
        }

        /// <summary>Тот же толчок в тело, но без красной вспышки: у отбитого удара урона нет.</summary>
        public void ApplyPushReaction(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            _pose.HitReaction.StartWithoutFlash(direction, now, settings);
        }

        public bool TryGetDamageReaction(float now, out Vector3 direction, out float leanDegrees)
        {
            return _pose.HitReaction.TryGetLean(now, out direction, out leanDegrees);
        }

        /// <summary>Вход кадра позы из сети: у владельца — предсказанное, у зрителя — зеркало сервера.</summary>
        /// <remarks>Прерывание и смерть дописывает тот, кто ведёт кадр: вью их не знает.</remarks>
        /// <param name="combatContent">Числа прицела от сервера: без них лук смотрит по взгляду.</param>
        public HumanoidPoseInput ReadPoseInput(in HumanoidPoseClock clock, IWorld world, CombatContentState combatContent)
        {
            Transform root = _bridge.transform;

            HumanoidPoseInput input = new HumanoidPoseInput
            {
                Clock = clock,
                Action = ReadActionInput(clock.Tick),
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

            input.HasBowAim = TryReadBowAim(world, combatContent, input.Action, out input.BowAimPoint, out input.BowProjectile);

            return input;
        }

        public void Update(uint tick)
        {
            if (ExistsInScene == false)
                return;

            ApplyHeight();
            ApplyAppearance();
            _pose.RefreshWeapon(ReadActionInput(tick));
            ApplyDamageFlash(Time.unscaledTime);

            _assembly?.FitTorso();
        }

        public void Destroy()
        {
            _pose.DestroyWeapon();

            if (_assembly == null)
                return;

            _assembly.Destroy();
            _assembly = null;
            _hasAppliedDamageFlash = false;
        }

        /// <summary>Масштаб выводится из высоты формы: проставленный руками разъезжается с формой.</summary>
        private void ApplyHeight()
        {
            MovementBody body = _bridge.Body;
            bool isUnchanged = body.Height <= 0f || Mathf.Approximately(body.Height, _appliedHeight);

            if (isUnchanged)
                return;

            _appliedHeight = body.Height;
            _rig.transform.localScale = Vector3.one * CharacterRigConstants.ScaleFor(body.Height);
        }

        /// <remarks>Пустой набор — внешность ещё не приехала, обычное дело первых кадров. Пересборка — только на смену набора.</remarks>
        private void ApplyAppearance()
        {
            AppearanceSet appearance = _bridge.Appearance;

            if (appearance.IsFilled() == false)
                return;

            bool isAlreadyBuilt = _assembly != null && appearance.SameAs(_appliedAppearance);

            if (isAlreadyBuilt)
                return;

            Destroy();

            _appliedAppearance = appearance;
            _assembly = _assembler.Assemble(_rig, appearance);
        }

        private void ApplyDamageFlash(float now)
        {
            if (_assembly == null)
                return;

            CharacterHitReaction hitReaction = _pose.HitReaction;

            if (hitReaction.TryGetFlash(now, out float weight))
            {
                _assembly.SetDamageFlash(hitReaction.FlashColor, weight);
                _hasAppliedDamageFlash = weight > 0f;

                return;
            }

            if (_hasAppliedDamageFlash == false)
                return;

            _assembly.SetDamageFlash(hitReaction.FlashColor, 0f);
            _hasAppliedDamageFlash = false;
        }

        /// <remarks>Зрителю команды не приезжают: точку под перекрестием заменяет луч взгляда по блокам.</remarks>
        private InputCommand AimCommand()
        {
            if (_bridge.TryGetFreshInput(out InputCommand input))
                return input;

            float2 look = Look;

            return new InputCommand(0u, float2.zero, look.x, look.y, false);
        }

        private bool TryReadBowAim(
            IWorld world,
            CombatContentState combatContent,
            in HumanoidActionInput action,
            out float3 point,
            out ProjectileDefinition projectile
        )
        {
            point = float3.zero;
            projectile = null;

            bool isShooting = action.State.ActionId == (ushort)CombatActionId.Bow;
            BowWeaponDefinition bow = isShooting ? _combatCatalog.Definitions.BowWeaponById(action.EquippedWeaponId) : null;

            if (combatContent.IsValidated == false || bow == null)
                return false;

            return BowAim.TryGetShotPoint(world, combatContent.Aim, bow.Shot, action.State, FeetPosition, AimCommand(), out point, out projectile);
        }

        private bool IsShootingBow()
        {
            return _bridge.TryGetVisibleAction(out VisibleCombatAction action)
                && action.ActionId == (ushort)CombatActionId.Bow;
        }

        private HumanoidActionInput ReadActionInput(uint tick)
        {
            bool hasVisibleAction = _bridge.TryGetVisibleAction(out VisibleCombatAction visibleAction);

            return new HumanoidActionInput
            {
                HasVisibleAction = hasVisibleAction,
                VisibleAction = visibleAction,
                State = _bridge.ActionState,
                IsCombatMode = IsCombatMode(tick),
                IsDodging = IsDodging(tick),
                DodgeYaw = DodgeYaw,
                EquippedWeaponId = _bridge.EquippedWeaponId,
                Abilities = _bridge.Abilities
            };
        }
    }
}
