using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Весь выстрел: натяжение, удержание, выпуск и отход.</summary>
    /// <remarks>
    /// Фазы и их длительности — симуляции, здесь только рисунок. Удержание длится, пока игрок
    /// держит кнопку, поэтому его фаза — не путь из точки в точку, а дыхание вокруг полного натяга.
    /// </remarks>
    [Serializable]
    public sealed class BowMotionData
    {
        [Tooltip("Draw: the string is pulled back.")]
        [SerializeField] private BowPhaseMotion _draw = new BowPhaseMotion();

        [Tooltip("Hold: the string stays drawn while the player aims.")]
        [SerializeField] private BowPhaseMotion _hold = new BowPhaseMotion();

        [Tooltip("Release: the string is let go and the arrow leaves.")]
        [SerializeField] private BowPhaseMotion _release = new BowPhaseMotion();

        [Tooltip("Recovery: the arms come back to the guard.")]
        [SerializeField] private BowPhaseMotion _recovery = new BowPhaseMotion();

        public BowMotionData()
        {
        }

        public BowMotionData(
            BowPhaseMotion draw,
            BowPhaseMotion hold,
            BowPhaseMotion release,
            BowPhaseMotion recovery
        )
        {
            _draw = draw;
            _hold = hold;
            _release = release;
            _recovery = recovery;
        }

        public BowPhaseMotion Draw => _draw;
        public BowPhaseMotion Hold => _hold;
        public BowPhaseMotion Release => _release;
        public BowPhaseMotion Recovery => _recovery;

        /// <summary>Задан ли рисунок. Пустой блок в инспекторе означает «рисовать нечем».</summary>
        public bool IsFilled
        {
            get
            {
                bool hasAllPhases = _draw != null && _hold != null && _release != null && _recovery != null;

                return hasAllPhases && _draw.To.BowHand != Vector3.zero;
            }
        }
    }
}
