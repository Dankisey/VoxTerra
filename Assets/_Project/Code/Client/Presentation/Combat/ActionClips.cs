using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>
    /// Находит по начавшемуся действию клип и его длину в тиках.
    /// </summary>
    /// <remarks>
    /// <b>Длина берётся из боевого каталога, а не из самого клипа.</b> Клип обязан лечь
    /// на фазы действия кадр в кадр, и клинок должен оказаться в цели ровно в тот тик,
    /// в который открывается окно попадания. Возьми мы длину у клипа, любая правка тайминга
    /// в каталоге молча разъехалась бы с картинкой. Совпадение длины клипа с этой суммой
    /// стережёт тест настоящих ассетов.
    ///
    /// <b>Клипы есть не у всякого действия, и это нормально.</b> У рывка своя процедурная
    /// поза, у натяжения лука нет заранее известной длины, а у способностей клипов пока
    /// нет вовсе. Отсутствие клипа — обычный ответ <c>false</c>, а не ошибка.
    ///
    /// Класс чистый: ни аниматора, ни костей, ни сцены. Поэтому проверяется тестами.
    /// </remarks>
    public static class ActionClips
    {
        /// <summary>Длина цикла дыхания на удержании лука. Своей длительности у фазы нет.</summary>
        private const int HOLD_CYCLE_TICKS = 30;

        public static bool TryResolve(
            CombatCatalog combat,
            CombatAnimationCatalog presentation,
            ushort weaponId,
            in VisibleCombatAction action,
            out string stateName,
            out int durationTicks)
        {
            stateName = null;
            durationTicks = 0;

            if (combat == null || presentation == null)
                return false;

            if (action.ActionId != (ushort)CombatActionId.Katana)
                return false;

            WeaponDefinition weapon = combat.Definitions.WeaponById(weaponId);

            if (weapon == null || action.ComboIndex >= weapon.Actions.Count)
                return false;

            CombatActionTiming timing = weapon.Actions[action.ComboIndex];

            if (timing == null)
                return false;

            if (presentation.TryGetAnimation(timing.AnimationId, out CombatAnimation animation) == false || animation.HasClip == false)
                return false;

            stateName = animation.AnimatorStateName;
            durationTicks = timing.WindupTicks + timing.ActiveTicks + timing.RecoveryTicks + timing.FinishTicks;

            return durationTicks > 0;
        }

        /// <summary>
        /// Находит по действию его процедурное движение и длительность текущей фазы.
        /// </summary>
        /// <remarks>
        /// Длительность фазы берётся из боевого каталога, а не из данных движения: тайминги
        /// принадлежат симуляции, и рисунок обязан подстраиваться под них, а не наоборот.
        /// Поэтому же движение задано долями фазы, а не кадрами: поменял тайминг в каталоге —
        /// удар стал длиннее, а рисунок остался тем же.
        ///
        /// <b>Способности ведутся тем же движением, что и удары.</b> Отдельного типа данных
        /// им не завели нарочно: у способности те же кисть, клинок и корпус, а фаз даже
        /// меньше — фиксации у неё нет вовсе. Отличается только то, откуда берутся тики:
        /// у удара из оружия, у способности из её собственного definition.
        /// </remarks>
        /// <summary>
        /// Находит анимацию текущего действия. Нужен тем, кто читает не движение, а его признаки:
        /// вынимает ли удар оружие из ножен и двуручный ли на нём хват.
        /// </summary>
        public static bool TryResolveAnimation(
            CombatCatalog combat,
            CombatAnimationCatalog presentation,
            ushort weaponId,
            in AbilitySlots abilities,
            in VisibleCombatAction action,
            out CombatAnimation animation)
        {
            animation = null;

            if (presentation == null)
                return false;

            if (TryFindAbility(abilities, action, out AbilityDefinition ability))
                return presentation.TryGetAnimation(ability.AnimationId, out animation);

            if (TryFindTiming(combat, weaponId, action, out CombatActionTiming timing) == false)
                return false;

            return presentation.TryGetAnimation(timing.AnimationId, out animation);
        }

        /// <summary>
        /// Фаза, на которой действие кончается и держит финальную позу.
        /// </summary>
        /// <remarks>
        /// У ударов катаны это фиксация, у способностей — отход: своей фиксации у них нет,
        /// и последняя фаза способности и есть та, из которой поза отдаётся процедурной
        /// стойке. Без этого различия поза способности бросалась бы на одном кадре — возврат
        /// начинается только с той фазы, которую отображение считает финальной.
        /// </remarks>
        public static CombatActionPhase FinalPhaseOf(ushort actionId)
        {
            return actionId == (ushort)CombatActionId.Ability
                ? CombatActionPhase.Recovery
                : CombatActionPhase.Finish;
        }

        public static bool TryResolveMotion(
            CombatCatalog combat,
            CombatAnimationCatalog presentation,
            ushort weaponId,
            in AbilitySlots abilities,
            in VisibleCombatAction action,
            out StrikeMotionData motion,
            out int phaseDurationTicks)
        {
            motion = null;
            phaseDurationTicks = 0;

            if (presentation == null)
                return false;

            if (TryFindAbility(abilities, action, out AbilityDefinition ability))
            {
                if (presentation.TryGetAnimation(ability.AnimationId, out CombatAnimation abilityAnimation) == false
                    || abilityAnimation.HasMotion == false)
                {
                    return false;
                }

                motion = abilityAnimation.Motion;
                phaseDurationTicks = AbilityPhaseTicksOf(ability, (CombatActionPhase)action.PhaseIndex);

                return phaseDurationTicks > 0;
            }

            if (TryFindTiming(combat, weaponId, action, out CombatActionTiming timing) == false)
                return false;

            if (presentation.TryGetAnimation(timing.AnimationId, out CombatAnimation animation) == false || animation.HasMotion == false)
                return false;

            motion = animation.Motion;
            phaseDurationTicks = PhaseTicksOf(timing, (CombatActionPhase)action.PhaseIndex);

            return phaseDurationTicks > 0;
        }

        /// <summary>
        /// Находит движение лука и длительность его текущей фазы.
        /// </summary>
        /// <remarks>
        /// Анимация у лука одна на все фазы, и её номер лежит в <c>BowDefinition</c> — там же,
        /// где остальные авторитетные числа выстрела. Длительности фаз берутся оттуда же:
        /// натяжение длится столько, сколько считает симуляция, и рисунок обязан уложиться
        /// ровно в него.
        ///
        /// У удержания своей длительности нет вовсе — игрок держит кнопку сколько хочет, —
        /// поэтому фазе даётся постоянный цикл: в нём поза не едет из точки в точку,
        /// а дышит вокруг полного натяга.
        /// </remarks>
        public static bool TryResolveBowMotion(
            CombatCatalog combat,
            CombatAnimationCatalog presentation,
            ushort weaponId,
            in VisibleCombatAction action,
            out BowMotionData motion,
            out int phaseDurationTicks)
        {
            motion = null;
            phaseDurationTicks = 0;

            if (combat == null || presentation == null)
                return false;

            if (action.ActionId != (ushort)CombatActionId.Bow)
                return false;

            WeaponDefinition weapon = combat.Definitions.WeaponById(weaponId);
            BowDefinition bow = weapon?.Bow;

            if (bow == null)
                return false;

            if (presentation.TryGetAnimation(bow.AnimationId, out CombatAnimation animation) == false || animation.HasBowMotion == false)
                return false;

            motion = animation.Bow;
            phaseDurationTicks = BowPhaseTicksOf(bow, (CombatActionPhase)action.PhaseIndex);

            return phaseDurationTicks > 0;
        }

        private static int BowPhaseTicksOf(BowDefinition bow, CombatActionPhase phase)
        {
            if (phase == CombatActionPhase.Draw)
                return bow.MaxDrawTicks;

            if (phase == CombatActionPhase.Hold)
                return HOLD_CYCLE_TICKS;

            if (phase == CombatActionPhase.Release)
                return bow.ReleaseTicks;

            if (phase == CombatActionPhase.Recovery)
                return bow.RecoveryTicks;

            return 0;
        }

        /// <summary>Длительность фазы способности. Фиксации у способностей нет.</summary>
        private static int AbilityPhaseTicksOf(AbilityDefinition ability, CombatActionPhase phase)
        {
            if (phase == CombatActionPhase.Windup)
                return ability.WindupTicks;

            if (phase == CombatActionPhase.Active)
                return ability.ActiveTicks;

            return phase == CombatActionPhase.Recovery ? ability.RecoveryTicks : 0;
        }

        /// <summary>
        /// Находит способность, которую играет действие.
        /// </summary>
        /// <remarks>
        /// По сети едет номер слота, а не номер способности, и разложить его обратно можно
        /// только <b>набором этого игрока</b>. Выводить набор из порядка definition в каталоге
        /// нельзя: способности динамические, игрок сам решает, какую поставить в какой слот,
        /// и на чужом персонаже такой вывод нарисовал бы свою способность вместо применённой.
        /// Набор приезжает зрителю полем моста и лежит в сущности — оттуда его и берёт
        /// вызывающий, тем же путём, что и симуляция.
        /// </remarks>
        private static bool TryFindAbility(
            in AbilitySlots abilities,
            in VisibleCombatAction action,
            out AbilityDefinition ability)
        {
            ability = null;

            if (action.ActionId != (ushort)CombatActionId.Ability)
                return false;

            ability = abilities.At(action.ComboIndex);

            return ability != null;
        }

        private static int PhaseTicksOf(CombatActionTiming timing, CombatActionPhase phase)
        {
            if (phase == CombatActionPhase.Windup)
                return timing.WindupTicks;

            if (phase == CombatActionPhase.Active)
                return timing.ActiveTicks;

            if (phase == CombatActionPhase.Recovery)
                return timing.RecoveryTicks;

            return timing.FinishTicks;
        }

        private static bool TryFindTiming(
            CombatCatalog combat,
            ushort weaponId,
            in VisibleCombatAction action,
            out CombatActionTiming timing)
        {
            timing = null;

            if (combat == null || action.ActionId != (ushort)CombatActionId.Katana)
                return false;

            WeaponDefinition weapon = combat.Definitions.WeaponById(weaponId);

            if (weapon == null || action.ComboIndex >= weapon.Actions.Count)
                return false;

            timing = weapon.Actions[action.ComboIndex];

            return timing != null;
        }
    }
}
