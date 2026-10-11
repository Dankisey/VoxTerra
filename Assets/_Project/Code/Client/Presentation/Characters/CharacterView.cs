using System.Collections.Generic;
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
        private const float NO_WEIGHT = 0f;
        private const float AIMING = 1f;
        private const float NOT_AIMING = 0f;
        private const float BETWEEN_HANDS = 0.5f;

        private readonly CreatureRigView _rig;
        private readonly PlayerNetworkBridge _bridge;
        private readonly CharacterAssembler _assembler;
        private readonly WeaponAssembler _weaponAssembler;
        private readonly GliderWingAssembler _gliderAssembler;
        private readonly CombatCatalog _combatCatalog;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly CharacterAnimationSettings _settings;
        private readonly FootPlacement _feet = new FootPlacement();
        private readonly BodyMotion _body = new BodyMotion();
        private readonly RigSmoothing _rigSmoothing = new RigSmoothing();
        private readonly CharacterHitReaction _hitReaction = new CharacterHitReaction();
        private readonly ActionPoseSampler _poses;

        private CharacterAssembly _assembly;
        private WeaponAssembly _weapon;
        private GliderWing _gliderWing;
        private AppearanceSet _appliedAppearance;
        private float _appliedHeight;
        private ushort _appliedWeaponId;
        private bool _hasAppliedWeapon;
        private float _aimStance;
        private float _bowPitch;
        private bool _hasBowPitch;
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
            _weaponAssembler = weaponAssembler;
            _gliderAssembler = gliderAssembler;
            _combatCatalog = combatCatalog;
            _presentationCatalog = presentationCatalog;
            _settings = settings;
            _poses = new ActionPoseSampler(bridge, combatCatalog, presentationCatalog, settings);
        }

        /// <summary>Жив ли ещё объект на сцене.</summary>
        public bool ExistsInScene => _rig != null && _bridge != null;

        public CreatureRigView Rig => _rig;

        public FootPlacement Feet => _feet;

        public BodyMotion Body => _body;

        public StaggerHeadMotion HeadStagger { get; } = new StaggerHeadMotion();

        public CharacterStaggerPose StaggerPose { get; } = new CharacterStaggerPose();

        public CharacterClimbPose ClimbPose { get; } = new CharacterClimbPose();

        public CharacterSwimPose SwimPose { get; } = new CharacterSwimPose();

        public CharacterGlidePose GlidePose { get; } = new CharacterGlidePose();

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

        public bool IsSteppingUp => math.lengthsq(StepUpDirection) > 0f;

        /// <summary>Форма столкновений от сервера. С габаритом модели совпадать не обязана — её показывает гизмо.</summary>
        public MovementBody Shape => ExistsInScene ? _bridge.Body : default(MovementBody);

        /// <summary>Телесное ли действие идёт: у него ведущая кисть всегда правая — позы нарисованы для неё.</summary>
        public bool IsBodyAction =>
            _bridge != null
            && _bridge.TryGetVisibleAction(out VisibleCombatAction action)
            && action.ActionId == (ushort)CombatActionId.Ability
            && IsAbilityArmed == false;

        /// <summary>Держит ли кисть оружие прямо сейчас, а не просто «персонаж вооружён».</summary>
        /// <remarks>Катана в бою «взята», но на телесной способности лежит в ножнах: пустую кисть по клинку не доворачивать.</remarks>
        public bool IsHoldingWeapon => ExistsInScene && _weapon != null && _weapon.IsDrawn && _weapon.IsStowed == false;

        /// <summary>Держит ли идущая способность оружие в ведущей кисти — как парирование, которое вынимает клинок.</summary>
        /// <remarks>Ножны спрашиваются отдельно: лук в руке всегда, и иначе любая способность лучника уехала бы в кисть с луком.</remarks>
        private bool IsAbilityArmed => _weapon != null && _weapon.IsStowedInGuard && IsHoldingWeapon;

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

        public bool TryGetOffHandGrip(out WeaponGrip grip)
        {
            grip = default(WeaponGrip);

            return ExistsInScene && _weapon != null && _weapon.TryGetOffHandGrip(out grip);
        }

        public bool TryGetOffHandRest(out Vector3 localPosition, out CreatureBone offHandBone)
        {
            localPosition = Vector3.zero;
            offHandBone = CreatureBone.LeftHand;

            return ExistsInScene && _weapon != null && _weapon.TryGetOffHandRest(out localPosition, out offHandBone);
        }

        public bool TryGetHeldPiece(out CreatureBone bone, out Quaternion placementRotation)
        {
            bone = CreatureBone.RightHand;
            placementRotation = Quaternion.identity;

            return ExistsInScene && _weapon != null && _weapon.TryGetHeldPiece(out bone, out placementRotation);
        }

        /// <remarks>
        /// На возврате из финальной позы стойкой считается хват убранного оружия: иначе кисть едет
        /// через центр тела, и клинок мелькает посреди него.
        /// </remarks>
        public bool TryGetGuard(out Vector3 localPosition, out CreatureBone holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = CreatureBone.RightHand;

            return ExistsInScene
                && _weapon != null
                && _weapon.TryGetGuard(_poses.Strike.IsReleasing, out localPosition, out holdingBone);
        }

        public bool TryGetStrikeSample(uint tick, float alpha, out StrikeSample sample, out float weight)
        {
            if (ExistsInScene)
                return _poses.TryGetStrikeSample(tick, alpha, out sample, out weight);

            _poses.StopStrike();
            sample = default(StrikeSample);
            weight = NO_WEIGHT;

            return false;
        }

        public bool TryGetBowSample(uint tick, float alpha, out BowSample sample, out float weight)
        {
            if (ExistsInScene)
                return _poses.TryGetBowSample(tick, alpha, out sample, out weight);

            _poses.StopBow();
            sample = default(BowSample);
            weight = NO_WEIGHT;

            return false;
        }

        public bool IsTwoHandedGrip()
        {
            if (_weapon == null || _weapon.IsStowed)
                return false;

            // Действия нет — клинок уже в ножнах, и вторая кисть лежит на них.
            if (_bridge.TryGetVisibleAction(out VisibleCombatAction action) == false)
                return false;

            if (TryFindStrike(action, out StrikeAnimation strike) == false)
                return true;

            // Кисть сходит с рукояти ровно тогда, когда клинок поехал в ножны: отпущенный раньше хват выглядит
            // брошенным, а по одной фазе кисть прыгает с ножен на рукоять и обратно.
            return strike.IsTwoHandedGrip && IsCarryingToSheath(strike) == false;
        }

        public void SmoothRig(uint tick, float alpha)
        {
            if (ExistsInScene == false)
                return;

            if (_bridge.NeedsOwnSmoothing == false)
            {
                _rigSmoothing.Reset();

                return;
            }

            Transform root = _bridge.transform;

            _rigSmoothing.Sample(tick, root.position, root.rotation);
            _rig.transform.SetPositionAndRotation(_rigSmoothing.PositionAt(alpha), _rigSmoothing.RotationAt(alpha));
        }

        /// <summary>Ноль — фронтально, единица — боком.</summary>
        /// <remarks>Сглаживается по кадрам: поворот боком за один кадр читается рывком всего тела.</remarks>
        public float AdvanceAimStance(bool isAiming, float deltaTime)
        {
            float target = isAiming ? AIMING : NOT_AIMING;
            _aimStance = FootStepper.SmoothedScalar(_aimStance, target, deltaTime, _settings.Pose.AimStanceTimeConstant);

            return _aimStance;
        }

        /// <param name="hasAim">Пришли ли от сервера числа прицела. Без них лук смотрит по взгляду.</param>
        public float AdvanceBowPitch(IWorld world, CombatAimParams aim, bool hasAim, float deltaTime)
        {
            float targetPitch = BowPitchTarget(world, aim, hasAim);

            _bowPitch = _hasBowPitch
                ? FootStepper.SmoothedScalar(_bowPitch, targetPitch, deltaTime, _settings.Pose.BowPitchTimeConstant)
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
            if (ExistsInScene)
                _weapon?.ApplyBowPose(stringHandPosition, aimDirection);
        }

        public void ResetBowPose()
        {
            if (ExistsInScene)
                _weapon?.ResetBowPose();
        }

        /// <summary>Освобождает руки до постановки позы и возвращает оружие перед новой атакой.</summary>
        public void RefreshWeaponForPose(uint tick)
        {
            if (ExistsInScene)
                ApplyWeapon(tick);
        }

        public void ApplyHitStop(float now, float durationSeconds)
        {
            _hitReaction.ApplyHitStop(now, durationSeconds);
        }

        public bool IsHitStopped(float now)
        {
            return _hitReaction.IsHitStopped(now);
        }

        public void AddZoneMeshesTo(byte zone, List<MeshFilter> meshes)
        {
            if (ExistsInScene)
                BodyZoneMeshes.AddTo(zone, _rig, _assembly?.Renderers, meshes);
        }

        public void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            _hitReaction.StartWithFlash(direction, now, settings);
        }

        /// <summary>Тот же толчок в тело, но без красной вспышки: у отбитого удара урона нет.</summary>
        public void ApplyPushReaction(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            _hitReaction.StartWithoutFlash(direction, now, settings);
        }

        public bool TryGetDamageReaction(float now, out Vector3 direction, out float leanDegrees)
        {
            return _hitReaction.TryGetLean(now, out direction, out leanDegrees);
        }

        public void Update(uint tick)
        {
            if (ExistsInScene == false)
                return;

            ApplyHeight();
            ApplyAppearance();
            ApplyWeapon(tick);
            ApplyDamageFlash(Time.unscaledTime);

            _assembly?.FitTorso();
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

        public void Destroy()
        {
            DestroyWeapon();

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

        /// <remarks>Пересборка — на смену номера; состояние ставится каждый кадр, повторы отсекает сама сборка.</remarks>
        private void ApplyWeapon(uint tick)
        {
            ushort weaponId = _bridge.EquippedWeaponId;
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

            bool isArmed = IsCombatMode(tick)
                && StaggerPose.IsSupportingGround == false
                && ClimbPose.IsHoldingWall == false
                && SwimPose.IsStroking == false
                && GlidePose.IsHoldingBar == false;
            bool isStowed = isArmed && IsBladeStowed();

            _weapon.SetState(isArmed, isStowed, _bridge.VisibleActionPhase);
        }

        private void ApplyDamageFlash(float now)
        {
            if (_assembly == null)
                return;

            if (_hitReaction.TryGetFlash(now, out float weight))
            {
                _assembly.SetDamageFlash(_hitReaction.FlashColor, weight);
                _hasAppliedDamageFlash = weight > 0f;

                return;
            }

            if (_hasAppliedDamageFlash == false)
                return;

            _assembly.SetDamageFlash(_hitReaction.FlashColor, 0f);
            _hasAppliedDamageFlash = false;
        }

        /// <remarks>Доигрывая отпущенный выстрел после конца действия, лук держит последний наклон.</remarks>
        private float BowPitchTarget(IWorld world, CombatAimParams aim, bool hasAim)
        {
            CombatActionState action = _bridge.ActionState;
            bool isShooting = action.ActionId == (ushort)CombatActionId.Bow;

            if (isShooting == false)
                return _hasBowPitch ? _bowPitch : Look.y;

            BowWeaponDefinition bow = _combatCatalog.Definitions.BowWeaponById(_bridge.EquippedWeaponId);

            if (hasAim == false || bow == null)
                return Look.y;

            bool isLaunchKnown = BowLaunchPitch.TryOf(
                world,
                aim,
                bow.Shot,
                action,
                VisibleFeetPosition,
                Shape.Height,
                AimInput(),
                out float launchPitch
            );

            return isLaunchKnown ? launchPitch : Look.y;
        }

        /// <remarks>Зрителю команды не приезжают: точку под перекрестием заменяет луч взгляда по блокам.</remarks>
        private InputCommand AimInput()
        {
            if (_bridge.TryGetFreshInput(out InputCommand input))
                return input;

            float2 look = Look;

            return new InputCommand(0u, float2.zero, look.x, look.y, false);
        }

        private bool IsShootingBow()
        {
            return _bridge.TryGetVisibleAction(out VisibleCombatAction action)
                && action.ActionId == (ushort)CombatActionId.Bow;
        }

        /// <remarks>
        /// Выводится из текущего действия без истории, поэтому зритель видит то же, что владелец, без сетевого поля.
        /// Защёлка «вынул и держит» оставила бы стойку после первого удара с обнажённым клинком.
        /// </remarks>
        private bool IsBladeStowed()
        {
            bool stowsInGuard = _weapon != null && _weapon.IsStowedInGuard;
            StrikeAnimation strike = null;
            bool hasStrike = _bridge.TryGetVisibleAction(out VisibleCombatAction action)
                && TryFindStrike(action, out strike);

            // В стойке — как велит каталог моделей: катана в ножнах, у лука ножен нет.
            if (hasStrike == false)
                return stowsInGuard;

            // У способности флаг читается наоборот: связки нет, и «не вынимает» значит «остаётся в ножнах».
            // Парирование вынимает клинок само и держит его всё действие.
            if (action.ActionId == (ushort)CombatActionId.Ability)
                return stowsInGuard && strike.DrawsFromSheath == false;

            return stowsInGuard
                && strike.DrawsFromSheath
                && _bridge.VisibleActionPhase == CombatActionPhase.Windup;
        }

        /// <summary>Идёт ли сейчас перенос клинка в ножны — последняя доля фиксации, по тому же числу, что ведёт дугу.</summary>
        private bool IsCarryingToSheath(StrikeAnimation strike)
        {
            StrikePlayback playback = _poses.Strike;

            return strike.SheathesOnFinish
                && _bridge.VisibleActionPhase == CombatActionPhase.Finish
                && playback.IsActive
                && playback.Progress >= strike.Motion.Finish.HoldShare;
        }

        private bool TryFindStrike(in VisibleCombatAction action, out StrikeAnimation strike)
        {
            return ActionMotionFinder.TryFindStrike(
                _combatCatalog,
                _presentationCatalog,
                _bridge.EquippedWeaponId,
                _bridge.Abilities,
                action,
                out strike
            );
        }

        /// <remarks>
        /// Снятое оружие обязано собраться заново при следующей постановке: пересборка внешности
        /// уничтожает и его, а номер оружия при этом не меняется.
        /// </remarks>
        private void DestroyWeapon()
        {
            _hasAppliedWeapon = false;

            if (_weapon == null)
                return;

            _weapon.Destroy();
            _weapon = null;
        }
    }
}
