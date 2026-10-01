using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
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
        private const float NO_OUTLINE = 0f;
        private const float NOT_GHOST = 0f;

        private readonly CreatureRigView _rig;
        private readonly PlayerNetworkBridge _bridge;
        private readonly CharacterAssembler _assembler;
        private readonly WeaponAssembler _weaponAssembler;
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
        private AppearanceSet _appliedAppearance;
        private float _appliedHeight;
        private ushort _appliedWeaponId;
        private bool _hasAppliedWeapon;
        private float _aimStance;
        private bool _hasAppliedDamageFlash;

        public CharacterView(
            CreatureRigView rig,
            PlayerNetworkBridge bridge,
            CharacterAssembler assembler,
            WeaponAssembler weaponAssembler,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            CharacterAnimationSettings settings
        )
        {
            _rig = rig;
            _bridge = bridge;
            _assembler = assembler;
            _weaponAssembler = weaponAssembler;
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

        /// <summary>Куда смотрит игрок: курс и наклон в радианах.</summary>
        public float2 Look => IsAlive ? _bridge.Look : float2.zero;

        public bool IsOwner => IsAlive && _bridge.IsOwner;
        public uint NetworkId => IsAlive ? _bridge.NetworkId : 0u;

        /// <summary>Авторитетная или предсказанная смерть: состояния объекта сцены тут недостаточно.</summary>
        public bool IsDead => IsAlive && _bridge.IsDead;

        /// <summary>Логическая точка ступней из сетевого корня, без смещения арматуры.</summary>
        public float3 FeetPosition => IsAlive ? (float3)_bridge.transform.position : float3.zero;

        /// <summary>Ступни там, где персонаж нарисован: арматуру двигает сглаживание FishNet, а не корень.</summary>
        public float3 VisibleFeetPosition => IsAlive ? (float3)_rig.transform.position : float3.zero;

        public ushort EquippedWeaponId => IsAlive ? _bridge.EquippedWeaponId : (ushort)0;

        /// <summary>Курс, зафиксированный симуляцией на старте текущего рывка.</summary>
        public float DodgeYaw => IsAlive ? _bridge.DodgeYaw : 0f;

        /// <summary>Стоит ли персонаж на опоре по мнению симуляции: щуп объявлял землю за метр до касания.</summary>
        public bool IsGrounded => IsAlive && _bridge.IsGrounded;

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

        /// <summary>Отбит ли удар, сделанный на этом тике; отбитый удар цифры не рисует.</summary>
        public bool IsStrikeParriedAt(uint strikeTick)
        {
            return IsAlive && _bridge.IsStrikeParriedAt(strikeTick);
        }

        public bool IsInvulnerable(uint tick)
        {
            return IsAlive && _bridge.IsInvulnerable(tick);
        }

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

        /// <summary>Команда и добровольный PvP из полей моста — для косметики владельца.</summary>
        public bool TryGetTeam(out byte teamId, out bool isPvPEnabled)
        {
            teamId = 0;
            isPvPEnabled = false;

            return IsAlive && _bridge.TryGetTeam(out teamId, out isPvPEnabled);
        }

        /// <summary>Сторона в бою из полей моста — для косметики владельца.</summary>
        public bool TryGetParty(out CombatParty party)
        {
            bool hasTeam = TryGetTeam(out byte teamId, out bool isPvPEnabled);
            party = CombatParty.Player(teamId, isPvPEnabled);

            return hasTeam;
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

        public void ApplyHitStop(float now, float durationSeconds)
        {
            _hitReaction.ApplyHitStop(now, durationSeconds);
        }

        public bool IsHitStopped(float now)
        {
            return _hitReaction.IsHitStopped(now);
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
            ApplyBodyState(tick);

            _assembly?.FitTorso();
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

            bool isArmed = IsCombatMode(tick);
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

        /// <summary>Обводка состояния и призрак невидимости. Сроки — поля моста, одинаковые у всех зрителей.</summary>
        private void ApplyBodyState(uint tick)
        {
            if (_assembly == null)
                return;

            CombatFeedbackSettings feedback = _presentationCatalog.Feedback;
            bool hasOutline = TryGetOutlineColor(tick, feedback, out Color outlineColor);
            float outlineWidth = hasOutline ? feedback.StateOutlineWidth : NO_OUTLINE;
            float ghost = _bridge.IsInvisible(tick) ? feedback.InvisibleGhost : NOT_GHOST;

            _assembly.SetOutline(outlineWidth, outlineColor);
            _assembly.SetGhost(ghost);
            _weapon?.SetGhost(ghost);
        }

        /// <summary>Цвет обводки по важности для смотрящего: неуязвим, затем парирует, затем помечен.</summary>
        /// <remarks>Обводка одна: показать два состояния сразу можно было бы только миганием.</remarks>
        private bool TryGetOutlineColor(uint tick, CombatFeedbackSettings feedback, out Color color)
        {
            if (_bridge.IsInvulnerable(tick))
            {
                color = feedback.InvulnerableOutlineColor;

                return true;
            }

            if (_bridge.IsParrying(tick))
            {
                color = feedback.ParryOutlineColor;

                return true;
            }

            if (_bridge.IsMarked(tick))
            {
                color = feedback.MarkedOutlineColor;

                return true;
            }

            color = Color.clear;

            return false;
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

        private void DestroyWeapon()
        {
            if (_weapon == null)
                return;

            _weapon.Destroy();
            _weapon = null;
        }
    }
}
