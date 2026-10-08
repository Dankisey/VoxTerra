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
    /// <summary>Один персонаж на экране: арматура, мост, собранные части и оружие, постановка стоп.</summary>
    /// <remarks>
    /// Реестр создаёт и убирает вью, <see cref="CharacterRigDriver"/> правит по нему кости. Масштаб,
    /// внешность и оружие проверяются каждый кадр: они приезжают полями и в момент спавна могут ещё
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
        public bool IsAlive => _rig != null && _bridge != null;

        /// <summary>Арматура персонажа. У уничтоженного объекта равна <c>null</c>.</summary>
        public CreatureRigView Rig => _rig;

        public FootPlacement Feet => _feet;

        /// <summary>Вторичное движение: кисти, качание и наклон корпуса, присед, голова.</summary>
        public BodyMotion Body => _body;

        /// <summary>Добавочное покачивание головы на время ошеломления.</summary>
        public StaggerHeadMotion HeadStagger { get; } = new StaggerHeadMotion();

        /// <summary>Сидячая поза при ошеломлении; освобождает обе кисти для опоры о землю.</summary>
        public CharacterStaggerPose StaggerPose { get; } = new CharacterStaggerPose();

        /// <summary>Поза на стене и при подтягивании; освобождает обе кисти для опоры о стену.</summary>
        public CharacterClimbPose ClimbPose { get; } = new CharacterClimbPose();

        /// <summary>Поза в воде: корпус вдоль движения, гребки руками и ногами.</summary>
        public CharacterSwimPose SwimPose { get; } = new CharacterSwimPose();

        /// <summary>Поза на планере: тело под крылом, кисти на перекладине.</summary>
        public CharacterGlidePose GlidePose { get; } = new CharacterGlidePose();

        /// <summary>Лазание персонажа так, как его знает эта машина.</summary>
        public ClimbState Climb => IsAlive ? _bridge.Climb : default(ClimbState);

        /// <summary>Планер персонажа так, как его знает эта машина.</summary>
        public GlideState Glide => IsAlive ? _bridge.Glide : default(GlideState);

        /// <summary>Куда смотрит игрок: курс и наклон в радианах.</summary>
        public float2 Look => IsAlive ? _bridge.Look : float2.zero;

        public bool IsOwner => IsAlive && _bridge.IsOwner;
        public uint NetworkId => IsAlive ? _bridge.NetworkId : 0u;

        /// <summary>Логическая точка ступней из сетевого корня, без смещения арматуры.</summary>
        public float3 FeetPosition => IsAlive ? (float3)_bridge.transform.position : float3.zero;

        /// <summary>Ступни там, где персонаж нарисован: арматуру двигает сглаживание FishNet, а не корень.</summary>
        public float3 VisibleFeetPosition => IsAlive ? (float3)_rig.transform.position : float3.zero;

        /// <remarks>Арматура: на ней висят части, оружие и крыло планера.</remarks>
        public Transform VisibleBody => IsAlive ? _rig.transform : null;

        public Transform HeadBone => IsAlive ? _rig.BoneOf(CreatureBone.Head) : null;

        public Transform TorsoBone => IsAlive ? CombatantTorsoBone.Of(_rig) : null;

        public Vector3 VisibleHeadTop
        {
            get
            {
                Vector3 fallback = (Vector3)VisibleFeetPosition + Vector3.up * Shape.Height;
                Transform head = IsAlive ? _rig.BoneOf(CreatureBone.Head) : null;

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
                Transform rightHand = IsAlive ? _rig.BoneOf(CreatureBone.RightHand) : null;

                if (rightHand == null)
                    return chest;

                Transform leftHand = _rig.BoneOf(CreatureBone.LeftHand);
                bool isNockedArrow = IsShootingBow() && leftHand != null;

                return isNockedArrow
                    ? Vector3.Lerp(leftHand.position, rightHand.position, BETWEEN_HANDS)
                    : rightHand.position;
            }
        }

        public ushort EquippedWeaponId => IsAlive ? _bridge.EquippedWeaponId : (ushort)0;

        /// <summary>Курс, зафиксированный симуляцией на старте текущего рывка.</summary>
        public float DodgeYaw => IsAlive ? _bridge.DodgeYaw : 0f;

        /// <summary>Стоит ли персонаж на опоре по мнению симуляции: щуп объявлял землю за метр до касания.</summary>
        public bool IsGrounded
        {
            get
            {
                if (IsAlive == false)
                    return false;

                PlayerSimulationState state = default(PlayerSimulationState);
                bool hasOwnState = IsOwner && TryGetSimulationState(out state);

                return hasOwnState ? state.Movement.IsGrounded : _bridge.IsGrounded;
            }
        }

        /// <summary>Плывёт ли персонаж по мнению симуляции: у владельца — предсказанное, у зрителя — реплицированное.</summary>
        public bool IsSwimming
        {
            get
            {
                if (IsAlive == false)
                    return false;

                PlayerSimulationState state = default(PlayerSimulationState);
                bool hasOwnState = IsOwner && TryGetSimulationState(out state);

                return hasOwnState ? state.Movement.IsSwimming : _bridge.IsSwimming;
            }
        }

        /// <summary>Куда персонаж всходит на ступень; ноль — не всходит. Симуляция держит его не на земле, но это не полёт.</summary>
        public float3 StepUpDirection
        {
            get
            {
                if (IsAlive == false)
                    return float3.zero;

                PlayerSimulationState state = default(PlayerSimulationState);
                bool hasOwnState = IsOwner && TryGetSimulationState(out state);

                return hasOwnState ? state.Movement.StepUpDirection : _bridge.StepUpDirection;
            }
        }

        public bool IsSteppingUp => math.lengthsq(StepUpDirection) > 0f;

        /// <summary>Форма столкновений от сервера. С габаритом модели совпадать не обязана — её показывает гизмо.</summary>
        public MovementBody Shape => IsAlive ? _bridge.Body : default(MovementBody);

        /// <summary>Телесное ли действие идёт: у него ведущая кисть всегда правая — позы нарисованы для неё.</summary>
        public bool IsBodyAction =>
            _bridge != null
            && _bridge.TryGetVisibleAction(out VisibleCombatAction action)
            && action.ActionId == (ushort)CombatActionId.Ability
            && IsAbilityArmed == false;

        /// <summary>Держит ли кисть оружие прямо сейчас, а не просто «персонаж вооружён».</summary>
        /// <remarks>Катана в бою «взята», но на телесной способности лежит в ножнах: пустую кисть по клинку не доворачивать.</remarks>
        public bool IsHoldingWeapon => IsAlive && _weapon != null && _weapon.IsDrawn && _weapon.IsStowed == false;

        /// <summary>Держит ли идущая способность оружие в ведущей кисти — как парирование, которое вынимает клинок.</summary>
        /// <remarks>Ножны спрашиваются отдельно: лук в руке всегда, и иначе любая способность лучника уехала бы в кисть с луком.</remarks>
        private bool IsAbilityArmed => _weapon != null && _weapon.StowsInGuard && IsHoldingWeapon;

        /// <summary>Боевой режим в этом тике. Ответ целиком у моста: граница режима чужого — в его счётчике тиков.</summary>
        public bool IsCombatMode(uint tick)
        {
            return IsAlive && _bridge.IsInCombatMode(tick);
        }

        public bool IsDodging(uint tick)
        {
            return IsAlive && _bridge.IsDodging(tick);
        }

        /// <summary>Текущее действие — только для отображения и отладочных гизмо.</summary>
        public bool TryGetCombatAction(out ushort actionId, out byte phaseIndex, out byte comboIndex, out float lockedYaw)
        {
            if (IsAlive)
                return _bridge.TryGetCombatAction(out actionId, out phaseIndex, out comboIndex, out lockedYaw);

            actionId = 0;
            phaseIndex = 0;
            comboIndex = 0;
            lockedYaw = 0f;

            return false;
        }

        /// <summary>Какое боевое действие сейчас видно на персонаже, вместе с его definition.</summary>
        public bool TryGetVisibleActionDefinition(out VisibleCombatAction action, out CombatActionDefinition definition)
        {
            action = default(VisibleCombatAction);
            definition = null;

            bool hasAction = IsAlive && _bridge.TryGetVisibleAction(out action);

            return hasAction && VisibleActionDefinitionFinder.TryFind(
                _combatCatalog,
                _bridge.EquippedWeaponId,
                _bridge.Abilities,
                action,
                out definition
            );
        }

        /// <summary>Точка рядом с костью в позе этого кадра: смещение задано в осях персонажа.</summary>
        /// <returns><c>false</c>, если у арматуры нет такой кости.</returns>
        public bool TryGetPointNearBone(CreatureBone bone, Vector3 offset, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;

            Transform boneTransform = IsAlive ? _rig.BoneOf(bone) : null;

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

            return IsAlive && _bridge.TryGetSimulationState(out state);
        }

        /// <summary>Точка хвата второй руки на вынутом двуручном оружии. Её знает каталог оружия, а не шагатель.</summary>
        public bool TryGetOffHandGrip(out WeaponGrip grip)
        {
            grip = default(WeaponGrip);

            return IsAlive && _weapon != null && _weapon.TryGetOffHandGrip(out grip);
        }

        public bool TryGetOffHandRest(out Vector3 localPosition, out CreatureBone offHandBone)
        {
            localPosition = Vector3.zero;
            offHandBone = CreatureBone.LeftHand;

            return IsAlive && _weapon != null && _weapon.TryGetOffHandRest(out localPosition, out offHandBone);
        }

        public bool TryGetHeldPiece(out CreatureBone bone, out Quaternion placementRotation)
        {
            bone = CreatureBone.RightHand;
            placementRotation = Quaternion.identity;

            return IsAlive && _weapon != null && _weapon.TryGetHeldPiece(out bone, out placementRotation);
        }

        /// <summary>Точка боевой стойки вынутого оружия и кость, которая его держит.</summary>
        /// <remarks>
        /// На возврате из финальной позы стойкой считается хват убранного оружия: иначе кисть едет
        /// через центр тела, и клинок мелькает посреди него.
        /// </remarks>
        public bool TryGetGuard(out Vector3 localPosition, out CreatureBone holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = CreatureBone.RightHand;

            return IsAlive
                && _weapon != null
                && _weapon.TryGetGuard(_poses.Strike.IsReleasing, out localPosition, out holdingBone);
        }

        public bool TryGetStrikeSample(uint tick, float alpha, out StrikeSample sample, out float weight)
        {
            if (IsAlive)
                return _poses.TryGetStrikeSample(tick, alpha, out sample, out weight);

            _poses.StopStrike();
            sample = default(StrikeSample);
            weight = NO_WEIGHT;

            return false;
        }

        public bool TryGetBowSample(uint tick, float alpha, out BowSample sample, out float weight)
        {
            if (IsAlive)
                return _poses.TryGetBowSample(tick, alpha, out sample, out weight);

            _poses.StopBow();
            sample = default(BowSample);
            weight = NO_WEIGHT;

            return false;
        }

        /// <summary>Кладётся ли сейчас вторая кисть на рукоять. У катаны — только на третьем ударе связки.</summary>
        public bool IsTwoHandedGrip()
        {
            if (_weapon == null || _weapon.IsStowed)
                return false;

            // Действия нет — клинок уже в ножнах, и вторая кисть лежит на них.
            if (_bridge.TryGetVisibleAction(out VisibleCombatAction action) == false)
                return false;

            if (TryFindStrike(action, out StrikeAnimation strike) == false)
                return true;

            // Кисть сходит с рукояти ровно тогда, когда клинок поехал в ножны: раньше хват выглядел
            // брошенным, а по одной фазе кисть прыгала с ножен на рукоять и обратно.
            return strike.IsTwoHandedGrip && IsCarryingToSheath(strike) == false;
        }

        /// <summary>Рисует персонажа между тиками, когда его не сглаживает FishNet — чужой игрок на хосте.</summary>
        /// <remarks>
        /// Двигается арматура, а не корень: корень читает <c>NetworkTransform</c> и разослал бы сдвиг всем.
        /// Зовётся первым: шагатель берёт скорость тела по сглаженной арматуре.
        /// </remarks>
        public void SmoothRig(uint tick, float alpha)
        {
            if (IsAlive == false)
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

        /// <summary>Насколько персонаж встал в стойку лучника: ноль — фронтально, единица — боком.</summary>
        /// <remarks>Сглаживается по кадрам: разворот на 90° за кадр читается рывком всего тела.</remarks>
        public float AdvanceAimStance(bool isAiming, float deltaTime)
        {
            float target = isAiming ? AIMING : NOT_AIMING;
            _aimStance = FootStepper.SmoothedScalar(_aimStance, target, deltaTime, _settings.Pose.AimStanceTimeConstant);

            return _aimStance;
        }

        /// <summary>Наклон натянутого лука в этом кадре: туда, куда уйдёт стрела, со сглаживанием по кадрам.</summary>
        /// <param name="hasAim">Пришли ли от сервера числа прицела. Без них лук смотрит по взгляду, как раньше.</param>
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

        /// <summary>Сводит тянущую кисть, середину тетивы и хвост стрелы.</summary>
        public void ApplyBowPose(Vector3 stringHandPosition, Vector3 aimDirection)
        {
            if (IsAlive)
                _weapon?.ApplyBowPose(stringHandPosition, aimDirection);
        }

        /// <summary>Возвращает тетиву в стойку, когда процедурная поза лука закончилась.</summary>
        public void ResetBowPose()
        {
            if (IsAlive)
                _weapon?.ResetBowPose();
        }

        /// <summary>Освобождает руки до постановки позы и возвращает оружие перед новой атакой.</summary>
        public void RefreshWeaponForPose(uint tick)
        {
            if (IsAlive)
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
            if (IsAlive)
                BodyZoneMeshes.AddTo(zone, _rig, _assembly?.Renderers, meshes);
        }

        /// <summary>Вспышка и короткий наклон жертвы — без игрового прерывания.</summary>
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
            if (IsAlive == false)
                return;

            ApplyHeight();
            ApplyAppearance();
            ApplyWeapon(tick);
            ApplyDamageFlash(Time.unscaledTime);

            _assembly?.FitTorso();
        }

        /// <summary>Ставит крыло туда, где его держит поза планера; без позы крыло спрятано.</summary>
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

        /// <summary>Масштаб выводится из высоты формы: проставленный руками разъезжался с формой ещё в M2.</summary>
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

        /// <summary>Держит на персонаже модель оружия и её состояние «в руке» или «убрано».</summary>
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

        /// <summary>Лежит ли клинок ещё в ножнах.</summary>
        /// <remarks>
        /// Выводится из текущего действия без истории, поэтому зритель видит то же, что владелец, без
        /// сетевого поля. Защёлки «вынул и держит» нет намеренно: с ней стойка после первого удара
        /// оставалась с обнажённым клинком.
        /// </remarks>
        private bool IsBladeStowed()
        {
            bool stowsInGuard = _weapon != null && _weapon.StowsInGuard;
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
