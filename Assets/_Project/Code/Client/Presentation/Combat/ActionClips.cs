using _Project.Code.Shared.Combat;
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
            CombatPresentationCatalog presentation,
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

            if (presentation.TryGetCue(timing.CueId, out CombatPresentationCue cue) == false || cue.HasClip == false)
                return false;

            stateName = cue.AnimatorStateName;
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
        /// </remarks>
        /// <summary>
        /// Находит cue текущего действия. Нужен тем, кто читает не движение, а его признаки:
        /// вынимает ли удар оружие из ножен и двуручный ли на нём хват.
        /// </summary>
        public static bool TryResolveCue(
            CombatCatalog combat,
            CombatPresentationCatalog presentation,
            ushort weaponId,
            in VisibleCombatAction action,
            out CombatPresentationCue cue)
        {
            cue = null;

            if (presentation == null)
                return false;

            if (TryFindTiming(combat, weaponId, action, out CombatActionTiming timing) == false)
                return false;

            return presentation.TryGetCue(timing.CueId, out cue);
        }

        public static bool TryResolveMotion(
            CombatCatalog combat,
            CombatPresentationCatalog presentation,
            ushort weaponId,
            in VisibleCombatAction action,
            out StrikeMotionData motion,
            out int phaseDurationTicks)
        {
            motion = null;
            phaseDurationTicks = 0;

            if (TryFindTiming(combat, weaponId, action, out CombatActionTiming timing) == false)
                return false;

            if (presentation.TryGetCue(timing.CueId, out CombatPresentationCue cue) == false || cue.HasMotion == false)
                return false;

            motion = cue.Motion;
            phaseDurationTicks = PhaseTicksOf(timing, (CombatActionPhase)action.PhaseIndex);

            return phaseDurationTicks > 0;
        }

        /// <summary>
        /// Находит движение лука и длительность его текущей фазы.
        /// </summary>
        /// <remarks>
        /// Cue у лука один на все фазы, и лежит его номер в <c>BowDefinition</c> — там же,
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
            CombatPresentationCatalog presentation,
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

            if (presentation.TryGetCue(bow.CueId, out CombatPresentationCue cue) == false || cue.HasBowMotion == false)
                return false;

            motion = cue.Bow;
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
