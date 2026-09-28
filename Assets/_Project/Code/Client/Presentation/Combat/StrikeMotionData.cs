using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Весь удар: четыре фазы, каждая своими числами.</summary>
    /// <remarks>
    /// Фазы и длительности — симуляции, здесь только рисунок: окно попадания отсюда не сдвинуть.
    /// Фиксация не мёртвая нарочно: пара сантиметров осадки читается весом клинка,
    /// а замерший кадр — зависшей игрой.
    /// </remarks>
    [Serializable]
    public sealed class StrikeMotionData
    {
        [Tooltip("Wind up: the blade is carried back and the attack is announced.")]
        [SerializeField] private StrikePhaseMotion _windup = new StrikePhaseMotion();

        [Tooltip("Active phase: the cut itself, the only part that can hit.")]
        [SerializeField] private StrikePhaseMotion _active = new StrikePhaseMotion();

        [Tooltip("Recovery: the blade is braked after the cut.")]
        [SerializeField] private StrikePhaseMotion _recovery = new StrikePhaseMotion();

        [Tooltip("Finish: the final pose is held, and this is what sells the weight of the strike.")]
        [SerializeField] private StrikePhaseMotion _finish = new StrikePhaseMotion();

        [Tooltip("Which foot the motion drives, if any. Leave at None for anything that hits with the weapon: the walker keeps both feet.")]
        [SerializeField] private StrikeFootSide _footSide;

        [Tooltip("Drive the free hand too, from the off hand point of each pose. Needed by gestures made with both hands, like a war cry.")]
        [SerializeField] private bool _usesOffHand;

        public StrikeMotionData()
        {
        }

        /// <param name="finish">Без фиксации поза просто стоит в конце отхода.</param>
        public StrikeMotionData(
            StrikePhaseMotion windup,
            StrikePhaseMotion active,
            StrikePhaseMotion recovery,
            StrikePhaseMotion finish = null,
            StrikeFootSide footSide = StrikeFootSide.None,
            bool usesOffHand = false
        )
        {
            _windup = windup;
            _active = active;
            _recovery = recovery;
            _finish = finish ?? StandStillAt(recovery.To);
            _footSide = footSide;
            _usesOffHand = usesOffHand;
        }

        public StrikePhaseMotion Windup => _windup;
        public StrikePhaseMotion Active => _active;
        public StrikePhaseMotion Recovery => _recovery;
        public StrikePhaseMotion Finish => _finish;
        public StrikeFootSide FootSide => _footSide;

        /// <summary>Ведёт ли движение вторую кисть. Жест силы одной рукой не читается.</summary>
        public bool UsesOffHand => _usesOffHand;

        /// <summary>Задан ли рисунок. Пустой блок в инспекторе означает «рисовать нечем».</summary>
        public bool IsFilled
        {
            get
            {
                bool hasAllPhases = _windup != null && _active != null && _recovery != null && _finish != null;

                if (hasAllPhases == false)
                    return false;

                return _windup.To.Hand != Vector3.zero || _active.To.Hand != Vector3.zero;
            }
        }

        private static StrikePhaseMotion StandStillAt(StrikePose pose)
        {
            return new StrikePhaseMotion(pose, pose, Vector3.zero, Vector3.zero);
        }
    }
}
