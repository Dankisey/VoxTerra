using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Состояние позы одного гуманоида между кадрами: шагатель, слои, выборка действия, оружие в руках.</summary>
    /// <remarks>Про сеть не знает: всё о симуляции приходит входом кадра, поэтому позу можно гонять без моста.</remarks>
    public sealed class HumanoidPose
    {
        private const float NO_WEIGHT = 0f;
        private const float AIMING = 1f;
        private const float NOT_AIMING = 0f;

        private readonly CreatureRigView _rig;
        private readonly WeaponAssembler _weaponAssembler;
        private readonly GliderWingAssembler _gliderAssembler;
        private readonly CombatCatalog _combatCatalog;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly CharacterAnimationSettings _settings;
        private readonly FootPlacement _feet = new FootPlacement();
        private readonly BodyMotion _body = new BodyMotion();
        private readonly RigSmoothing _rigSmoothing = new RigSmoothing();
        private readonly CharacterHitReaction _hitReaction = new CharacterHitReaction();
        private readonly ActionPoseSampler _actions;
        private readonly List<IHumanoidPoseLayer> _orderedLayers = new List<IHumanoidPoseLayer>();

        private WeaponAssembly _weapon;
        private GliderWing _gliderWing;
        private ushort _appliedWeaponId;
        private bool _hasAppliedWeapon;
        private float _aimStance;
        private float _bowPitch;
        private bool _hasBowPitch;

        public HumanoidPose(
            CreatureRigView rig,
            WeaponAssembler weaponAssembler,
            GliderWingAssembler gliderAssembler,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            CharacterAnimationSettings settings
        )
        {
            _rig = rig;
            _weaponAssembler = weaponAssembler;
            _gliderAssembler = gliderAssembler;
            _combatCatalog = combatCatalog;
            _presentationCatalog = presentationCatalog;
            _settings = settings;
            _actions = new ActionPoseSampler(combatCatalog, presentationCatalog, settings);
            StepperLayer = new StepperLayer(_feet, _body, settings);
            BodyMotionLayer = new BodyMotionLayer(this, settings);
            StrikeLayer = new StrikeLayer(this);
            OffHandLayer = new OffHandLayer(this, StrikeLayer);
            BowLayer = new BowLayer(this);
            DamageLeanLayer = new DamageLeanLayer(_hitReaction);
            ClimbLayer = new OverlayPoseLayer(HumanoidPoseLayerKind.Climb, ClimbPose);
            SwimLayer = new OverlayPoseLayer(HumanoidPoseLayerKind.Swim, SwimPose);
            GlideLayer = new OverlayPoseLayer(HumanoidPoseLayerKind.Glide, GlidePose);
            StaggerSeatLayer = new OverlayPoseLayer(HumanoidPoseLayerKind.StaggerSeat, StaggerPose);
            StaggerHeadLayer = new StaggerHeadLayer(HeadStagger);
        }

        public CreatureRigView Rig => _rig;

        public FootPlacement Feet => _feet;

        public BodyMotion Body => _body;

        public CharacterHitReaction HitReaction => _hitReaction;

        public StaggerHeadMotion HeadStagger { get; } = new StaggerHeadMotion();

        public CharacterStaggerPose StaggerPose { get; } = new CharacterStaggerPose();

        public CharacterClimbPose ClimbPose { get; } = new CharacterClimbPose();

        public CharacterSwimPose SwimPose { get; } = new CharacterSwimPose();

        public CharacterGlidePose GlidePose { get; } = new CharacterGlidePose();

        public StepperLayer StepperLayer { get; }

        public BodyMotionLayer BodyMotionLayer { get; }

        public StrikeLayer StrikeLayer { get; }

        public OffHandLayer OffHandLayer { get; }

        public BowLayer BowLayer { get; }

        public DamageLeanLayer DamageLeanLayer { get; }

        public OverlayPoseLayer ClimbLayer { get; }

        public OverlayPoseLayer SwimLayer { get; }

        public OverlayPoseLayer GlideLayer { get; }

        public OverlayPoseLayer StaggerSeatLayer { get; }

        public StaggerHeadLayer StaggerHeadLayer { get; }

        /// <summary>Слои снизу вверх в порядке из настроек.</summary>
        /// <remarks>Собираются при первом обращении: вью без настроек — обычное дело тестов, которым поза не нужна.</remarks>
        public IReadOnlyList<IHumanoidPoseLayer> Layers
        {
            get
            {
                if (_orderedLayers.Count == 0)
                    OrderLayers();

                return _orderedLayers;
            }
        }

        /// <summary>Кисть, которую сборщик ставит первой: с неё вторая берёт хват.</summary>
        public CreatureBone FirstHand => TryGetHeldPiece(out CreatureBone bone, out _) ? bone : CreatureBone.RightHand;

        /// <summary>Держит ли кисть оружие прямо сейчас, а не просто «персонаж вооружён».</summary>
        /// <remarks>Катана в бою «взята», но на телесной способности лежит в ножнах: пустую кисть по клинку не доворачивать.</remarks>
        public bool IsHoldingWeapon => _weapon != null && _weapon.IsDrawn && _weapon.IsStowed == false;

        /// <summary>Держит ли идущая способность оружие в ведущей кисти — как парирование, которое вынимает клинок.</summary>
        /// <remarks>Ножны спрашиваются отдельно: лук в руке всегда, и иначе любая способность лучника уехала бы в кисть с луком.</remarks>
        private bool IsAbilityArmed => _weapon != null && _weapon.IsStowedInGuard && IsHoldingWeapon;

        /// <summary>Телесное ли действие идёт: у него ведущая кисть всегда правая — позы нарисованы для неё.</summary>
        public bool IsBodyAction(in HumanoidActionInput action)
        {
            return action.HasVisibleAction
                && action.VisibleAction.ActionId == (ushort)CombatActionId.Ability
                && IsAbilityArmed == false;
        }

        public bool TryGetOffHandGrip(out WeaponGrip grip)
        {
            grip = default(WeaponGrip);

            return _weapon != null && _weapon.TryGetOffHandGrip(out grip);
        }

        public bool TryGetOffHandRest(out Vector3 localPosition, out CreatureBone offHandBone)
        {
            localPosition = Vector3.zero;
            offHandBone = CreatureBone.LeftHand;

            return _weapon != null && _weapon.TryGetOffHandRest(out localPosition, out offHandBone);
        }

        public bool TryGetHeldPiece(out CreatureBone bone, out Quaternion placementRotation)
        {
            bone = CreatureBone.RightHand;
            placementRotation = Quaternion.identity;

            return _weapon != null && _weapon.TryGetHeldPiece(out bone, out placementRotation);
        }

        /// <remarks>
        /// На возврате из финальной позы стойкой считается хват убранного оружия: иначе кисть едет
        /// через центр тела, и клинок мелькает посреди него.
        /// </remarks>
        public bool TryGetGuard(out Vector3 localPosition, out CreatureBone holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = CreatureBone.RightHand;

            return _weapon != null && _weapon.TryGetGuard(_actions.Strike.IsReleasing, out localPosition, out holdingBone);
        }

        public bool TryGetStrikeSample(in HumanoidActionInput action, uint tick, float alpha, out StrikeSample sample, out float weight)
        {
            return _actions.TryGetStrikeSample(action, tick, alpha, out sample, out weight);
        }

        public bool TryGetBowSample(in HumanoidActionInput action, uint tick, float alpha, out BowSample sample, out float weight)
        {
            return _actions.TryGetBowSample(action, tick, alpha, out sample, out weight);
        }

        public bool IsTwoHandedGrip(in HumanoidActionInput action)
        {
            if (_weapon == null || _weapon.IsStowed)
                return false;

            // Действия нет — клинок уже в ножнах, и вторая кисть лежит на них.
            if (action.HasVisibleAction == false)
                return false;

            if (TryFindStrike(action, out StrikeAnimation strike) == false)
                return true;

            // Кисть сходит с рукояти ровно тогда, когда клинок поехал в ножны: отпущенный раньше хват выглядит
            // брошенным, а по одной фазе кисть прыгает с ножен на рукоять и обратно.
            return strike.IsTwoHandedGrip && IsCarryingToSheath(action, strike) == false;
        }

        public void SmoothRig(in HumanoidPoseInput input)
        {
            if (input.NeedsOwnSmoothing == false)
            {
                _rigSmoothing.Reset();

                return;
            }

            _rigSmoothing.Sample(input.Clock.Tick, input.RootPosition, input.RootRotation);
            _rig.transform.SetPositionAndRotation(_rigSmoothing.PositionAt(input.Clock.Alpha), _rigSmoothing.RotationAt(input.Clock.Alpha));
        }

        /// <summary>Ноль — фронтально, единица — боком.</summary>
        /// <remarks>Сглаживается по кадрам: поворот боком за один кадр читается рывком всего тела.</remarks>
        public float AdvanceAimStance(bool isAiming, float deltaTime)
        {
            float target = isAiming ? AIMING : NOT_AIMING;
            _aimStance = FootStepper.SmoothedScalar(_aimStance, target, deltaTime, _settings.Pose.AimStanceTimeConstant);

            return _aimStance;
        }

        public float AdvanceBowPitch(IWorld world, in HumanoidPoseInput input)
        {
            float targetPitch = BowPitchTarget(world, input);

            _bowPitch = _hasBowPitch
                ? FootStepper.SmoothedScalar(_bowPitch, targetPitch, input.Clock.DeltaTime, _settings.Pose.BowPitchTimeConstant)
                : targetPitch;
            _hasBowPitch = true;

            return _bowPitch;
        }

        /// <summary>Лук опущен: следующее натяжение начнётся с нового наклона, а не догонит старый.</summary>
        public void StopBowPitch()
        {
            _hasBowPitch = false;
        }

        public void ApplyBowPose(Vector3 stringHandPosition, Vector3 aimDirection)
        {
            _weapon?.ApplyBowPose(stringHandPosition, aimDirection);
        }

        public void ResetBowPose()
        {
            _weapon?.ResetBowPose();
        }

        /// <summary>Собирает оружие по номеру и ставит его состояние: освобождает руки слоям и возвращает перед атакой.</summary>
        /// <remarks>Пересборка — на смену номера; состояние ставится каждый кадр, повторы отсекает сама сборка.</remarks>
        public void RefreshWeapon(in HumanoidActionInput action)
        {
            ushort weaponId = action.EquippedWeaponId;
            bool isWeaponChanged = _hasAppliedWeapon == false || weaponId != _appliedWeaponId;

            if (isWeaponChanged)
            {
                DestroyWeapon();

                _appliedWeaponId = weaponId;
                _hasAppliedWeapon = true;
                _weapon = _weaponAssembler.Assemble(_rig, weaponId);
            }

            if (_weapon == null)
                return;

            bool isArmed = action.IsCombatMode
                && StaggerPose.IsSupportingGround == false
                && ClimbPose.IsHoldingWall == false
                && SwimPose.IsStroking == false
                && GlidePose.IsHoldingBar == false;
            bool isStowed = isArmed && IsBladeStowed(action);

            _weapon.SetState(isArmed, isStowed, action.VisiblePhase);
        }

        /// <remarks>Зовётся после постановки позы: крыло и кисти берутся из одной её точки.</remarks>
        public void RefreshGliderWing()
        {
            float weight = GlidePose.Weight;

            if (weight <= NO_WEIGHT)
            {
                _gliderWing?.Hide();

                return;
            }

            _gliderWing ??= _gliderAssembler?.Assemble(_rig.transform);
            _gliderWing?.Place(GlidePose.WingPosition, GlidePose.WingRotation, weight);
        }

        /// <remarks>
        /// Снятое оружие обязано собраться заново при следующей постановке: пересборка внешности
        /// уничтожает и его, а номер оружия при этом не меняется.
        /// </remarks>
        public void DestroyWeapon()
        {
            _hasAppliedWeapon = false;

            if (_weapon == null)
                return;

            _weapon.Destroy();
            _weapon = null;
        }

        /// <remarks>Битый список в настройках — ошибка контента: поза строится по умолчанию, а не пропадает.</remarks>
        private void OrderLayers()
        {
            HumanoidPoseLayerKind[] order = _settings.LayerOrder;

            if (CharacterAnimationSettings.IsCompleteLayerOrder(order) == false)
            {
                Debug.LogError($"{nameof(CharacterAnimationSettings)}: порядок слоёв позы должен перечислять каждый слой ровно один раз; взят порядок по умолчанию");
                order = CharacterAnimationSettings.DefaultLayerOrder();
            }

            foreach (HumanoidPoseLayerKind kind in order)
                _orderedLayers.Add(LayerOf(kind));
        }

        private IHumanoidPoseLayer LayerOf(HumanoidPoseLayerKind kind)
        {
            return kind switch
            {
                HumanoidPoseLayerKind.Stepper => StepperLayer,

                HumanoidPoseLayerKind.BodyMotion => BodyMotionLayer,

                HumanoidPoseLayerKind.Strike => StrikeLayer,

                HumanoidPoseLayerKind.OffHand => OffHandLayer,

                HumanoidPoseLayerKind.Bow => BowLayer,

                HumanoidPoseLayerKind.DamageLean => DamageLeanLayer,

                HumanoidPoseLayerKind.Climb => ClimbLayer,

                HumanoidPoseLayerKind.Swim => SwimLayer,

                HumanoidPoseLayerKind.Glide => GlideLayer,

                HumanoidPoseLayerKind.StaggerSeat => StaggerSeatLayer,

                HumanoidPoseLayerKind.StaggerHead => StaggerHeadLayer,

                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "слой без объекта")
            };
        }

        /// <remarks>Доигрывая отпущенный выстрел после конца действия, лук держит последний наклон.</remarks>
        private float BowPitchTarget(IWorld world, in HumanoidPoseInput input)
        {
            CombatActionState action = input.Action.State;
            bool isShooting = action.ActionId == (ushort)CombatActionId.Bow;

            if (isShooting == false)
                return _hasBowPitch ? _bowPitch : input.Look.y;

            BowWeaponDefinition bow = _combatCatalog.Definitions.BowWeaponById(input.Action.EquippedWeaponId);

            if (input.HasAim == false || bow == null)
                return input.Look.y;

            bool isLaunchKnown = BowLaunchPitch.TryOf(
                world,
                input.Aim,
                bow.Shot,
                action,
                _rig.transform.position,
                input.Shape.Height,
                input.AimCommand,
                out float launchPitch
            );

            return isLaunchKnown ? launchPitch : input.Look.y;
        }

        /// <remarks>
        /// Выводится из текущего действия без истории, поэтому зритель видит то же, что владелец, без сетевого поля.
        /// Защёлка «вынул и держит» оставила бы стойку после первого удара с обнажённым клинком.
        /// </remarks>
        private bool IsBladeStowed(in HumanoidActionInput action)
        {
            bool stowsInGuard = _weapon != null && _weapon.IsStowedInGuard;
            StrikeAnimation strike = null;
            bool hasStrike = action.HasVisibleAction && TryFindStrike(action, out strike);

            // В стойке — как велит каталог моделей: катана в ножнах, у лука ножен нет.
            if (hasStrike == false)
                return stowsInGuard;

            // У способности флаг читается наоборот: связки нет, и «не вынимает» значит «остаётся в ножнах».
            // Парирование вынимает клинок само и держит его всё действие.
            if (action.VisibleAction.ActionId == (ushort)CombatActionId.Ability)
                return stowsInGuard && strike.DrawsFromSheath == false;

            return stowsInGuard
                && strike.DrawsFromSheath
                && action.VisiblePhase == CombatActionPhase.Windup;
        }

        /// <summary>Идёт ли сейчас перенос клинка в ножны — последняя доля фиксации, по тому же числу, что ведёт дугу.</summary>
        private bool IsCarryingToSheath(in HumanoidActionInput action, StrikeAnimation strike)
        {
            StrikePlayback playback = _actions.Strike;

            return strike.SheathesOnFinish
                && action.VisiblePhase == CombatActionPhase.Finish
                && playback.IsActive
                && playback.Progress >= strike.Motion.Finish.HoldShare;
        }

        private bool TryFindStrike(in HumanoidActionInput action, out StrikeAnimation strike)
        {
            return ActionMotionFinder.TryFindStrike(
                _combatCatalog,
                _presentationCatalog,
                action.EquippedWeaponId,
                action.Abilities,
                action.VisibleAction,
                out strike
            );
        }
    }
}
