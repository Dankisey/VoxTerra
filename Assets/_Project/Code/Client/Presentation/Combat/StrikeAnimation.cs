using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Удар, посчитанный кодом: дуги кисти и клинка по фазам действия.</summary>
    /// <remarks>
    /// Клипами боевые действия не рисуются: их траекторию нельзя прогнать тестом. Тем же видом
    /// рисуются способности — у них те же кисть, клинок и корпус, а фаз даже меньше.
    /// </remarks>
    [CreateAssetMenu(fileName = "StrikeAnimation", menuName = "CubePG/Combat/Animation/Strike")]
    public sealed class StrikeAnimation : ActionAnimation
    {
        [Tooltip("Movement of the hand and the blade, phase by phase.")]
        [SerializeField] private StrikeMotionData _motion = new StrikeMotionData();

        [Tooltip("Whether this strike draws the weapon out of its sheath. A property of the strike, not of the weapon: only the first strike of the katana combo draws.")]
        [SerializeField] private bool _drawsFromSheath;

        [Tooltip("Whether the second hand joins the grip on this strike. The first two katana strikes are one handed; only the third is not.")]
        [SerializeField] private bool _isTwoHandedGrip;

        [Tooltip("Whether this strike puts the weapon back into its sheath while it holds the final pose. True for the last strike of a combo, so the combo ends where it began.")]
        [SerializeField] private bool _sheathesOnFinish;

        public StrikeMotionData Motion => _motion;
        public override bool HasMotion => _motion != null && _motion.IsFilled;
        public bool DrawsFromSheath => _drawsFromSheath;
        public bool IsTwoHandedGrip => _isTwoHandedGrip;
        public bool SheathesOnFinish => _sheathesOnFinish;

        /// <summary>Собирает удар в памяти — для авторинга и тестов.</summary>
        public static StrikeAnimation Create(StrikeMotionData motion)
        {
            StrikeAnimation animation = CreateInstance<StrikeAnimation>();
            animation._motion = motion;

            return animation;
        }
    }
}
