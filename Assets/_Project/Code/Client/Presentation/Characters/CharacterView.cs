using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Один персонаж на экране: арматура, мост, собранные по внешности части и постановка стоп.
    /// </summary>
    /// <remarks>
    /// Реестр (<see cref="CharacterViewRegistry"/>) создаёт и убирает эти объекты, шагатель
    /// (<see cref="CharacterRigDriver"/>) правит по ним кости. Разделены они затем, что
    /// у сборки внешности и у постановки стоп разный порядок в кадре: кости надо тронуть
    /// после аниматора, а торс подтянуть уже после костей.
    ///
    /// Масштаб и внешность пересчитываются каждый кадр, а не один раз при появлении: и то,
    /// и другое приезжает от сервера синхронизируемым полем, и в момент спавна у клиента
    /// их ещё может не быть. Сравнение с прошлым значением делает обе проверки почти
    /// бесплатными, а пересборка при смене внешности достаётся тем же кодом даром.
    /// </remarks>
    public sealed class CharacterView
    {
        private readonly CharacterRigView _rig;
        private readonly PlayerNetworkBridge _bridge;
        private readonly CharacterAssembler _assembler;
        private readonly WeaponAssembler _weaponAssembler;
        private readonly CombatCatalog _combatCatalog;
        private readonly CombatAnimationCatalog _presentationCatalog;
        private readonly CharacterAnimationSettings _settings;
        private readonly FootPlacement _feet = new FootPlacement();
        private readonly BodyMotion _body = new BodyMotion();
        private readonly ClipPlayback _clip = new ClipPlayback();
        private readonly StrikePlayback _strike = new StrikePlayback();
        private readonly RigSmoothing _rigSmoothing = new RigSmoothing();
        private readonly StrikePlayback _bow = new StrikePlayback();

        private CharacterAssembly _assembly;
        private WeaponAssembly _weapon;
        private StrikeMotionData _lastStrikeMotion;
        private CombatActionPhase _lastStrikeFinalPhase = CombatActionPhase.Finish;
        private BowMotionData _lastBowMotion;
        private AppearanceSet _appliedAppearance;
        private float _appliedHeight;
        private ushort _appliedWeaponId;
        private bool _hasAppliedWeapon;
        private uint _startedActionInstanceId;
        private bool _hasStartedAction;
        private float _aimStance;
        private float _hitStopUntilTime;
        private float _reactionStartedAtTime;
        private float _reactionEndsAtTime;
        private float _reactionLeanDegrees;
        private float _flashPeak;
        private Vector3 _reactionDirection;
        private Color _flashColor;
        private bool _hasDamageReaction;
        private bool _hasAppliedDamageFlash;

        public CharacterView(
            CharacterRigView rig,
            PlayerNetworkBridge bridge,
            CharacterAssembler assembler,
            WeaponAssembler weaponAssembler,
            CombatCatalog combatCatalog,
            CombatAnimationCatalog presentationCatalog,
            CharacterAnimationSettings settings)
        {
            _rig = rig;
            _bridge = bridge;
            _assembler = assembler;
            _weaponAssembler = weaponAssembler;
            _combatCatalog = combatCatalog;
            _presentationCatalog = presentationCatalog;
            _settings = settings;
        }

        /// <summary>Арматура персонажа. У уничтоженного объекта равна <c>null</c>.</summary>
        public CharacterRigView Rig => _rig;

        /// <summary>Постановка стоп этого персонажа. Ведёт её шагатель.</summary>
        public FootPlacement Feet => _feet;

        /// <summary>Вторичное движение: кисти, качание и наклон корпуса, присед, голова.</summary>
        public BodyMotion Body => _body;

        /// <summary>Позиция внутри играющего клипа. Пока он играет, верхом тела владеет он.</summary>
        public ClipPlayback Clip => _clip;

        /// <summary>
        /// Куда смотрит игрок: курс и наклон в радианах. Своему персонажу — прямо
        /// из предсказания, чужому — синхронизируемым полем моста.
        /// </summary>
        public float2 Look => IsAlive ? _bridge.Look : float2.zero;

        /// <summary>Свой ли это персонаж. Отладочные клавиши дёргают только своего.</summary>
        public bool IsOwner => IsAlive && _bridge.IsOwner;

        /// <summary>Стабильный идентификатор персонажа для transient presentation-событий.</summary>
        public uint NetworkId => IsAlive ? _bridge.NetworkId : 0u;

        /// <summary>Авторитетная или предсказанная смерть; состояние объекта сцены тут недостаточно.</summary>
        public bool IsDead => IsAlive && _bridge.IsDead;

        /// <summary>Нельзя ли ранить персонажа в этом тике: защита появления и кадры рывка.</summary>
        /// <summary>Открыто ли у персонажа окно парирования прямо сейчас.</summary>
        /// <remarks>
        /// Срок серверный и едет полем моста, как и неуязвимость: вывести его на клиенте
        /// неоткуда. Спрашивает это не только обводка, но и косметика попадания — удар,
        /// который поймает окно, урона не нанесёт, и рисовать по нему цифру нельзя.
        /// </remarks>
        public bool IsParrying(uint tick)
        {
            return IsAlive && _bridge.IsParrying(tick);
        }

        public bool IsInvulnerable(uint tick)
        {
            return IsAlive && _bridge.IsInvulnerable(tick);
        }

        /// <summary>Логическая точка ступней из сетевого корня, без смещения арматуры.</summary>
        public float3 FeetPosition => IsAlive ? (float3)_bridge.transform.position : float3.zero;

        public ushort EquippedWeaponId => IsAlive ? _bridge.EquippedWeaponId : (ushort)0;

        /// <summary>
        /// Включён ли у персонажа боевой режим в этом тике.
        /// </summary>
        /// <remarks>
        /// Ответ берётся у моста целиком, а не считается здесь сравнением границы режима
        /// с номером тика: у чужого игрока граница задана <b>его</b> счётчиком тиков, а он
        /// на каждой машине свой.
        /// </remarks>
        public bool IsCombatMode(uint tick)
        {
            return IsAlive && _bridge.IsInCombatMode(tick);
        }

        /// <summary>Идёт ли у персонажа скользящий рывок в указанном тике.</summary>
        public bool IsDodging(uint tick)
        {
            return IsAlive && _bridge.IsDodging(tick);
        }

        /// <summary>Курс, зафиксированный симуляцией на старте текущего рывка.</summary>
        public float DodgeYaw => IsAlive ? _bridge.DodgeYaw : 0f;

        /// <summary>Текущее действие только для отображения и отладочных гизмо.</summary>
        public bool TryGetCombatAction(out ushort actionId, out byte phaseIndex, out byte comboIndex, out float lockedYaw)
        {
            if (IsAlive == false)
            {
                actionId = 0;
                phaseIndex = 0;
                comboIndex = 0;
                lockedYaw = 0f;

                return false;
            }

            return _bridge.TryGetCombatAction(out actionId, out phaseIndex, out comboIndex, out lockedYaw);
        }

        /// <summary>Предсказываемое состояние доступно только локально связанному игроку.</summary>
        public bool TryGetSimulationState(out PlayerSimulationState state)
        {
            state = default(PlayerSimulationState);

            return IsAlive && _bridge.TryGetSimulationState(out state);
        }

        /// <summary>Серверная команда и добровольный PvP для клиентского cosmetic prediction.</summary>
        public bool TryGetTeam(out byte teamId, out bool isPvPEnabled)
        {
            teamId = 0;
            isPvPEnabled = false;

            return IsAlive && _bridge.TryGetTeam(out teamId, out isPvPEnabled);
        }

        /// <summary>
        /// Стоит ли персонаж на опоре, как это посчитала симуляция.
        /// </summary>
        /// <remarks>
        /// Отображение берёт флаг отсюда, а не выводит щупом: щуп находит землю за метр
        /// до касания, и присед при ударе успевал распрямиться ещё в полёте.
        /// </remarks>
        public bool IsGrounded => IsAlive && _bridge.IsGrounded;

        /// <summary>
        /// Форма столкновений, как её прислал сервер: радиус и высота. Её рисует гизмо.
        /// </summary>
        /// <remarks>
        /// Габарит собранной модели с этой формой <b>не совпадает и не должен</b>: кисти
        /// и стопы обязаны выходить за коробку, иначе шаг не читается. Поэтому расхождение
        /// не запрещается тестом, а показывается гизмо.
        /// </remarks>
        public MovementBody Shape => IsAlive ? _bridge.Body : default(MovementBody);

        /// <summary>Точка хвата второй руки на вынутом двуручном оружии.</summary>
        /// <remarks>
        /// Отдаётся шагателю, а не считается им: где на модели лежит рукоять, знает каталог
        /// оружия, и второй источник этого числа означал бы кисть, висящую рядом с мечом.
        /// </remarks>
        public bool TryGetOffHandGrip(out WeaponGrip grip)
        {
            grip = default(WeaponGrip);

            return IsAlive && _weapon != null && _weapon.TryGetOffHandGrip(out grip);
        }

        /// <summary>
        /// Поза удара на этот кадр и её вес против процедурной позы.
        /// </summary>
        /// <remarks>
        /// Движение считается кодом, а не играется клипом: клип задаёт позу только в ключах,
        /// а между ними Unity крутит суставы как придётся, и траектория клинка получается
        /// какая получится. Здесь она — чистая функция от фазы и доли внутри неё.
        ///
        /// <b>Вес нужен только на выходе из удара.</b> Пока удар идёт, он равен единице.
        /// Когда действие кончилось, поза фиксации ещё несколько тиков отдаёт кости обратно
        /// процедурной стойке: без этого возврата кисть с клинком прыгала в стойку за один
        /// кадр, и каждая связка заканчивалась щелчком.
        /// </remarks>
        public bool TryGetStrikeSample(uint tick, float alpha, out StrikeSample sample, out float weight)
        {
            sample = default(StrikeSample);
            weight = 0f;

            if (IsAlive == false)
            {
                _strike.Stop();

                return false;
            }

            bool hasAction = _bridge.TryGetVisibleAction(out VisibleCombatAction action);
            StrikeMotionData motion = null;
            int phaseDurationTicks = 0;
            bool resolved = hasAction && ActionClips.TryResolveMotion(
                _combatCatalog,
                _presentationCatalog,
                _bridge.EquippedWeaponId,
                _bridge.Abilities,
                action,
                out motion,
                out phaseDurationTicks);

            if (resolved)
            {
                _strike.Update(tick, alpha, action, phaseDurationTicks);
                _lastStrikeMotion = motion;
                _lastStrikeFinalPhase = ActionClips.FinalPhaseOf(action.ActionId);
                sample = StrikeMotion.Evaluate(motion, _strike.Phase, _strike.Progress);
                weight = 1f;

                return true;
            }

            // Доигрывается только удар, дошедший до своей последней фазы и не сменившийся
            // другим действием: держать позу прерванного удара значило бы показывать то,
            // чего в симуляции нет. Последняя фаза у удара и у способности разная —
            // у способности фиксации нет вовсе, и ждать её значило бы бросить её позу
            // на одном кадре.
            bool wasFinished = hasAction == false
                && _bridge.VisibleActionPhase == CombatActionPhase.Neutral
                && _strike.Phase == _lastStrikeFinalPhase;

            // Прерванный удар тоже доигрывается, и это не то же самое, что «держать позу
            // незаконченного удара». Прерывание гасит действие в тот же тик, в который удар
            // попал в чужое окно, то есть в самом начале активной фазы: без этой ветки замах
            // пропадал за один кадр, и отбитый удар выглядел как не начинавшийся вовсе.
            // Теперь клинок проходит остаток дуги с падающим весом.
            bool wasInterrupted = _bridge.VisibleActionPhase == CombatActionPhase.Stagger;
            int releaseTicks = wasInterrupted
                ? _settings.Pose.StrikeInterruptTicks
                : _settings.Pose.StrikeReleaseTicks;

            if (_lastStrikeMotion == null
                || _strike.Release(tick, alpha, releaseTicks, wasFinished || wasInterrupted) == false)
            {
                return false;
            }

            sample = StrikeMotion.Evaluate(_lastStrikeMotion, _strike.Phase, _strike.Progress);
            weight = _strike.Weight;

            return true;
        }

        /// <summary>
        /// Рисует персонажа между тиками, когда его не сглаживает ни FishNet, ни сеть.
        /// </summary>
        /// <remarks>
        /// Двигается арматура, а не корень объекта: корень читает <c>NetworkTransform</c>,
        /// чтобы разослать его дальше, и сдвинутый корень уехал бы всем наблюдателям.
        /// Арматура же и есть графический объект — тот самый, который в остальных случаях
        /// двигает смузер предсказания FishNet.
        ///
        /// Зовётся первым в кадровом проходе шагателя: постановка стоп выводит скорость тела
        /// из разницы позиций арматуры за кадр, и считать её надо уже по сглаженной.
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

        /// <summary>
        /// Поза лука на этот кадр и её вес против процедурной стойки.
        /// </summary>
        /// <remarks>
        /// Устроено так же, как поза удара, и по той же причине: положение внутри движения
        /// обязано быть чистой функцией от тика. Отличие одно — фазы. У лука их четыре свои
        /// (натяжение, удержание, выпуск, отход), и длительности им даёт <c>BowWeaponDefinition</c>.
        ///
        /// Возврат тоже общий: когда выстрел кончился, поза ещё несколько тиков отдаёт кисти
        /// процедурной стойке. Проверки «дошёл ли до конца» тут нет — в отличие от удара,
        /// оборванное натяжение это обычное действие игрока, а не прерванная анимация.
        /// </remarks>
        public bool TryGetBowSample(uint tick, float alpha, out BowSample sample, out float weight)
        {
            sample = default(BowSample);
            weight = 0f;

            if (IsAlive == false)
            {
                _bow.Stop();

                return false;
            }

            bool hasAction = _bridge.TryGetVisibleAction(out VisibleCombatAction action);
            BowMotionData motion = null;
            int phaseDurationTicks = 0;
            bool resolved = hasAction && ActionClips.TryResolveBowMotion(
                _combatCatalog,
                _presentationCatalog,
                _bridge.EquippedWeaponId,
                action,
                out motion,
                out phaseDurationTicks);

            if (resolved)
            {
                _bow.Update(tick, alpha, action, phaseDurationTicks);
                _lastBowMotion = motion;
                sample = BowMotion.Evaluate(motion, _bow.Phase, _bow.Progress);
                weight = 1f;

                return true;
            }

            if (_lastBowMotion == null
                || _bow.Release(tick, alpha, _settings.Pose.StrikeReleaseTicks, true) == false)
            {
                return false;
            }

            sample = BowMotion.Evaluate(_lastBowMotion, CombatActionPhase.Recovery, 1f);
            weight = _bow.Weight;

            return true;
        }

        /// <summary>
        /// Насколько персонаж уже встал в стойку лучника: ноль — фронтально, единица — боком.
        /// </summary>
        /// <remarks>
        /// Доля сглаживается по кадрам, а не переключается флагом: разворот на девяносто
        /// градусов за один кадр читается как рывок всего тела. Отображение, поэтому
        /// <c>deltaTime</c> здесь законен.
        /// </remarks>
        public float AdvanceAimStance(bool isAiming, float deltaTime)
        {
            _aimStance = FootStepper.SmoothedScalar(
                _aimStance,
                isAiming ? 1f : 0f,
                deltaTime,
                _settings.Pose.AimStanceTimeConstant);

            return _aimStance;
        }

        /// <summary>Кость, держащая оружие, и постоянный доворот куска на ней.</summary>
        /// <summary>Телесное ли действие идёт сейчас: способности бьют телом, а не оружием.</summary>
        /// <remarks>
        /// От этого зависит, чью кисть ведёт поза. У удара оружия — ту, что держит оружие;
        /// у телесного действия всегда правую, потому что позы нарисованы для неё, а левая
        /// у лучника занята луком.
        /// </remarks>
        public bool IsBodyAction =>
            _bridge != null
            && _bridge.TryGetVisibleAction(out VisibleCombatAction action)
            && action.ActionId == (ushort)CombatActionId.Ability
            && IsAbilityArmed == false;

        /// <summary>Держит ли идущая способность оружие в ведущей кисти.</summary>
        /// <remarks>
        /// Телесных способностей восемь из девяти, и у них кисть пуста. Девятая —
        /// парирование: она сама вынимает клинок и держит его перед собой, а значит ведёт
        /// ту кисть, в которой оружие, и доворачивает её по направлению клинка. Без этого
        /// вопроса поза парирования считалась телесной, и меч оставался торчать вверх
        /// в своём постоянном довороте на кости.
        ///
        /// Ножны спрашиваются отдельно от «оружие в руке»: лук в руке всегда, и без этого
        /// условия любая телесная способность лучника уехала бы в кисть с луком.
        /// </remarks>
        private bool IsAbilityArmed => _weapon != null && _weapon.StowsInGuard && IsHoldingWeapon;

        /// <summary>Держит ли кисть оружие прямо сейчас, а не просто «персонаж вооружён».</summary>
        /// <remarks>
        /// Разница видна на способностях: катана в бою всегда «взята», но на телесной
        /// способности лежит в ножнах. Пока кисть пуста, доворачивать её по направлению
        /// клинка нельзя — клинка на экране нет, а кисть от этого крутится вокруг себя.
        /// </remarks>
        public bool IsHoldingWeapon => IsAlive && _weapon != null && _weapon.IsDrawn && _weapon.IsStowed == false;

        public bool TryGetHeldPiece(out HumanBodyBones bone, out Quaternion placementRotation)
        {
            bone = HumanBodyBones.RightHand;
            placementRotation = Quaternion.identity;

            return IsAlive && _weapon != null && _weapon.TryGetHeldPiece(out bone, out placementRotation);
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

        /// <summary>Точка боевой стойки вынутого оружия и кость, которая его держит.</summary>
        /// <remarks>
        /// На возврате из финальной позы стойкой считается <b>хват убранного оружия</b>,
        /// а не боевая точка перед грудью. Иначе кисть уезжает из финальной позы сначала
        /// в центр, и клинок на мгновение мелькает посреди тела — отголоском той стойки,
        /// из которой связка давно вышла.
        /// </remarks>
        public bool TryGetGuard(out Vector3 localPosition, out HumanBodyBones holdingBone)
        {
            localPosition = Vector3.zero;
            holdingBone = HumanBodyBones.RightHand;

            return IsAlive
                && _weapon != null
                && _weapon.TryGetGuard(_strike.IsReleasing, out localPosition, out holdingBone);
        }

        /// <summary>Жив ли ещё объект на сцене.</summary>
        public bool IsAlive => _rig != null && _bridge != null;

        /// <summary>Замораживает только кости атакующего; сеть и чужой мир продолжают идти.</summary>
        public void ApplyHitStop(float now, float durationSeconds)
        {
            _hitStopUntilTime = Mathf.Max(_hitStopUntilTime, now + Mathf.Max(0f, durationSeconds));
        }

        public bool IsHitStopped(float now)
        {
            return now < _hitStopUntilTime;
        }

        /// <summary>Запускает клиентскую вспышку и короткий наклон жертвы без gameplay stagger.</summary>
        public void ApplyDamageReaction(
            Vector3 direction,
            float now,
            CombatFeedbackSettings settings)
        {
            ApplyBodyReaction(direction, now, settings, settings == null ? 0f : settings.FlashPeak);
        }

        /// <summary>Та же реакция тела, но без красной вспышки: толчок был, урона не было.</summary>
        /// <remarks>
        /// Нужно отбитому удару. Красный цвет в игре означает ровно одно — «мне прошёл урон», —
        /// и красить им участников парирования значит врать: урон погашен, а на экране они
        /// выглядят ранеными. Корпус при этом двигается точно так же: толчок в тело одинаков,
        /// чем бы он ни кончился.
        /// </remarks>
        public void ApplyPushReaction(
            Vector3 direction,
            float now,
            CombatFeedbackSettings settings)
        {
            ApplyBodyReaction(direction, now, settings, 0f);
        }

        private void ApplyBodyReaction(
            Vector3 direction,
            float now,
            CombatFeedbackSettings settings,
            float flashPeak)
        {
            if (settings == null)
                return;

            _reactionStartedAtTime = now;
            _reactionEndsAtTime = now + settings.ReactionSeconds;
            _reactionLeanDegrees = settings.ReactionLeanDegrees;
            _reactionDirection = direction.sqrMagnitude > Mathf.Epsilon ? direction.normalized : Vector3.forward;
            _flashPeak = flashPeak;
            _flashColor = settings.FlashColor;
            _hasDamageReaction = true;
        }

        public bool TryGetDamageReaction(float now, out Vector3 direction, out float leanDegrees)
        {
            direction = _reactionDirection;
            leanDegrees = 0f;

            if (_hasDamageReaction == false || now >= _reactionEndsAtTime)
                return false;

            float duration = _reactionEndsAtTime - _reactionStartedAtTime;
            float progress = duration <= Mathf.Epsilon
                ? 1f
                : Mathf.Clamp01((now - _reactionStartedAtTime) / duration);
            leanDegrees = Mathf.Sin(progress * Mathf.PI) * _reactionLeanDegrees;

            return leanDegrees > 0f;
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

            if (_assembly != null)
                _assembly.FitTorso();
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

        /// <summary>
        /// Показывает два состояния тела: белую обводку неуязвимости и призрака невидимости.
        /// </summary>
        /// <remarks>
        /// Оба срока приезжают от сервера полями моста и потому одинаковы у всех, кто смотрит
        /// на этого персонажа. Считать их здесь из предсказания нельзя: неуязвимость и
        /// невидимость выдаёт серверный конвейер эффектов, владелец их не предсказывает.
        ///
        /// Ставится это каждый кадр, а не по событию: срок кончается по номеру тика, и ловить
        /// его отдельным таймером значило бы завести второе представление того же числа.
        /// </remarks>
        private void ApplyBodyState(uint tick)
        {
            if (_assembly == null)
                return;

            CombatFeedbackSettings feedback = _presentationCatalog.Feedback;

            _assembly.SetOutline(
                TryGetOutlineColor(tick, feedback, out Color outlineColor) ? feedback.StateOutlineWidth : 0f,
                outlineColor);

            float ghost = _bridge.IsInvisible(tick) ? feedback.InvisibleGhost : 0f;
            _assembly.SetGhost(ghost);

            if (_weapon != null)
                _weapon.SetGhost(ghost);
        }

        /// <summary>
        /// Какого цвета обводка сейчас — и нужна ли она вообще.
        /// </summary>
        /// <remarks>
        /// Состояния перебираются по важности для того, кто на персонажа смотрит:
        /// «его нельзя ранить» отменяет любое действие атакующего, «у него открыто
        /// парирование» отменяет только удар, «он помечен» не отменяет ничего. Показывать
        /// их одновременно нечем — обводка одна, и второй цвет пришлось бы мигать.
        /// </remarks>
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

        private void ApplyDamageFlash(float now)
        {
            if (_assembly == null)
                return;

            if (_hasDamageReaction == false)
            {
                if (_hasAppliedDamageFlash)
                {
                    _assembly.SetDamageFlash(_flashColor, 0f);
                    _hasAppliedDamageFlash = false;
                }

                return;
            }

            float duration = _reactionEndsAtTime - _reactionStartedAtTime;
            float progress = duration <= Mathf.Epsilon
                ? 1f
                : Mathf.Clamp01((now - _reactionStartedAtTime) / duration);
            float weight = now < _reactionEndsAtTime
                ? Mathf.Sin(progress * Mathf.PI) * _flashPeak
                : 0f;

            _assembly.SetDamageFlash(_flashColor, weight);
            _hasAppliedDamageFlash = weight > 0f;

            if (now >= _reactionEndsAtTime)
                _hasDamageReaction = false;
        }

        /// <remarks>
        /// Пустой набор означает «сервер ещё не прислал внешность», и это обычное
        /// состояние первых кадров после спавна, а не ошибка. Пересборка идёт только
        /// на смену набора: сравнение шести номеров и шести цветов дешевле, чем создание
        /// объектов, и уж точно дешевле, чем мигание персонажа каждый кадр.
        /// </remarks>
        private void ApplyAppearance()
        {
            AppearanceSet appearance = _bridge.Appearance;

            if (appearance.IsFilled() == false)
                return;

            if (_assembly != null && appearance.SameAs(_appliedAppearance))
                return;

            Destroy();

            _appliedAppearance = appearance;
            _assembly = _assembler.Assemble(_rig, appearance);
        }

        /// <summary>Держит на персонаже модель его оружия и её состояние «в руке» или «убрано».</summary>
        /// <remarks>
        /// Оружие пересобирается только на смену номера, а состояние ставится каждый кадр:
        /// проверка внутри сборки отсекает повторы, а решает, вынуто ли оружие, симуляция.
        ///
        /// Ноль означает «оружия нет», и это обычное состояние первых кадров после спавна:
        /// синхронизируемое поле ещё не приехало. Сборка на такой номер не строится вовсе.
        /// </remarks>
        private void ApplyWeapon(uint tick)
        {
            ushort weaponId = _bridge.EquippedWeaponId;

            if (_hasAppliedWeapon == false || weaponId != _appliedWeaponId)
            {
                DestroyWeapon();

                _appliedWeaponId = weaponId;
                _hasAppliedWeapon = true;
                _weapon = _weaponAssembler.Assemble(_rig, weaponId);
            }

            if (_weapon == null)
                return;

            bool isArmed = IsCombatMode(tick);

            _weapon.SetState(isArmed, isArmed && IsBladeStowed(), _bridge.VisibleActionPhase);
        }

        /// <summary>
        /// Лежит ли клинок ещё в ножнах.
        /// </summary>
        /// <remarks>
        /// В боевой стойке катана убрана: правая кисть держит рукоять, левая — ножны. Наружу
        /// клинок выходит в активной фазе того удара, который помечен как вынимающий,
        /// и уходит обратно, как только удары кончились: каждая связка начинается вынимаением.
        ///
        /// <b>Защёлки «вынул один раз и держит» здесь нет намеренно.</b> Она была, и с ней
        /// боевая стойка после первого же удара оставалась с обнажённым клинком и двумя
        /// руками перед собой — то есть ровно тем, от чего уходили. Ответ выводится
        /// из текущего действия и ни от какой истории не зависит, поэтому зритель видит
        /// то же самое, что и владелец, без единого сетевого поля.
        /// </remarks>
        private bool IsBladeStowed()
        {
            StrikeAnimation strike = null;
            bool hasStrike = _bridge.TryGetVisibleAction(out VisibleCombatAction action)
                && ActionClips.TryResolveStrike(
                    _combatCatalog,
                    _presentationCatalog,
                    _bridge.EquippedWeaponId,
                    _bridge.Abilities,
                    action,
                    out strike);

            // Действия нет — оружие в стойке, и убрано оно или нет, знает каталог моделей.
            // У катаны убрано: клинок переезжает в ножны сразу, потому что у удара,
            // кончающегося рядом с ножнами, он иначе торчал бы у бедра лишние тики.
            // У лука ножен нет вовсе, и это же правило держало его на спине даже
            // в натяжении — анимация у лука не разбирается, и её отсутствие читалось как «убрано».
            // Ножны спрашиваются и в ветке с анимацией: способности играются любым оружием,
            // а «вынимает из ножен» у лука не значит ничего.
            //
            if (hasStrike == false)
                return _weapon != null && _weapon.StowsInGuard;

            // Способность — отдельная ветка, а не частный случай удара, и читается флаг
            // в ней ровно наоборот. У связки «этот удар не вынимает» означает «клинок уже
            // снаружи, его вынул предыдущий»; у способности связки нет вовсе, она начинается
            // из стойки, и «не вынимает» значит «клинок остаётся в ножнах».
            //
            // Почти все способности телесные, и клинок им не нужен: без этой ветки катана
            // торчала в руке весь бросок ножа и спорила с проверкой поз, которая считает
            // заход в тело без клинка. Но парирование держит меч перед собой — оно вынимает
            // его само, на всё действие, и тогда клинок обязан быть в руке с первого кадра:
            // ловить чужой удар нечем, если меча на экране нет.
            if (action.ActionId == (ushort)CombatActionId.Ability)
                return _weapon != null && _weapon.StowsInGuard && strike.DrawsFromSheath == false;

            return _weapon != null
                && _weapon.StowsInGuard
                && strike.DrawsFromSheath
                && _bridge.VisibleActionPhase == CombatActionPhase.Windup;
        }

        /// <summary>
        /// Кладётся ли сейчас вторая кисть на рукоять.
        /// </summary>
        /// <remarks>
        /// У катаны это только третий удар связки: первые два одноручные, а в стойке
        /// левая кисть занята ножнами. Раньше вторая кисть приезжала на рукоять всегда —
        /// оружие считалось двуручным целиком, без разбора по ударам.
        /// </remarks>
        public bool IsTwoHandedGrip()
        {
            if (_weapon == null || _weapon.IsStowed)
                return false;

            // Действия нет — значит клинок уже в ножнах, и вторая кисть лежит на них же.
            if (_bridge.TryGetVisibleAction(out VisibleCombatAction action) == false)
                return false;

            if (ActionClips.TryResolveStrike(
                    _combatCatalog,
                    _presentationCatalog,
                    _bridge.EquippedWeaponId,
                    _bridge.Abilities,
                    action,
                    out StrikeAnimation strike) == false)
                return true;

            // Вторая кисть сходит с рукояти ровно в тот момент, когда клинок поехал в ножны,
            // и до конца действия остаётся на них. Раньше она отпускала рукоять с началом
            // отхода — то есть пока удар ещё держал позу, — и хват выглядел брошенным;
            // а проверка одной только фазы возвращала двуручный хват на фиксации, и кисть
            // прыгала с ножен на рукоять и обратно.
            return strike.IsTwoHandedGrip && IsCarryingToSheath(strike) == false;
        }

        /// <summary>Идёт ли прямо сейчас перенос клинка в ножны.</summary>
        /// <remarks>
        /// Это часть фиксации, а не отдельная фаза: сперва поза стоит, и только последняя
        /// доля фиксации (<c>HoldShare</c> движения) уводит клинок. Момент берётся из того же
        /// числа, что ведёт саму дугу, — второе число тут разошлось бы с первым.
        /// </remarks>
        private bool IsCarryingToSheath(StrikeAnimation strike)
        {
            return strike.SheathesOnFinish
                && _bridge.VisibleActionPhase == CombatActionPhase.Finish
                && _strike.IsActive
                && _strike.Progress >= strike.Motion.Finish.HoldShare;
        }

        /// <summary>Точка покоя свободной кисти, когда её не зовут на рукоять.</summary>
        public bool TryGetOffHandRest(out Vector3 localPosition, out HumanBodyBones offHandBone)
        {
            localPosition = Vector3.zero;
            offHandBone = HumanBodyBones.LeftHand;

            return IsAlive && _weapon != null && _weapon.TryGetOffHandRest(out localPosition, out offHandBone);
        }

        private void DestroyWeapon()
        {
            if (_weapon == null)
                return;

            _weapon.Destroy();
            _weapon = null;
        }

        /// <remarks>
        /// Масштаб выводится из высоты формы, а не проставляется руками в префабе.
        /// Ровно на этом расхождении в вехе M2 уже наступили: меш капсулы радиусом 0.5
        /// разъехался с формой радиусом 0.4, и увидеть это можно было только глазами
        /// у стены.
        /// </remarks>
        private void ApplyHeight()
        {
            MovementBody body = _bridge.Body;

            if (body.Height <= 0f || Mathf.Approximately(body.Height, _appliedHeight))
                return;

            _appliedHeight = body.Height;
            _rig.transform.localScale = Vector3.one * CharacterRigConstants.ScaleFor(body.Height);
        }
    }
}
