using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>
    /// Находит по начавшемуся действию клип и его длину в тиках.
    /// </summary>
    /// <remarks>
    /// <b>Длина берётся из боевого каталога, а не из самого клипа.</b> Клип обязан лечь
    /// на фазы действия кадр в кадр: у первого удара катаны это 4 тика замаха, 2 активной
    /// фазы и 6 отхода, и клинок должен оказаться в цели ровно на пятом кадре. Возьми мы
    /// длину у клипа, любая правка тайминга в каталоге молча разъехалась бы с картинкой.
    /// Совпадение длины клипа с этой суммой стережёт тест настоящих ассетов.
    ///
    /// <b>Клипы есть не у всякого действия, и это нормально.</b> У рывка своя процедурная
    /// поза, у натяжения лука нет заранее известной длины, а у способностей клипов пока
    /// нет вовсе. Отсутствие клипа — обычный ответ <c>false</c>, а не ошибка.
    ///
    /// Класс чистый: ни аниматора, ни костей, ни сцены. Поэтому проверяется тестами.
    /// </remarks>
    public static class ActionClips
    {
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
            durationTicks = timing.WindupTicks + timing.ActiveTicks + timing.RecoveryTicks;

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

        private static int PhaseTicksOf(CombatActionTiming timing, CombatActionPhase phase)
        {
            if (phase == CombatActionPhase.Windup)
                return timing.WindupTicks;

            if (phase == CombatActionPhase.Active)
                return timing.ActiveTicks;

            return timing.RecoveryTicks;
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
