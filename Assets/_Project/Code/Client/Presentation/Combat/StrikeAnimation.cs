using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Удар, посчитанный кодом: дуги кисти и клинка по фазам действия.</summary>
    /// <remarks>
    /// <b>Боевые действия рисуются только кодом, клипами — никогда.</b> Траекторию клипа
    /// нельзя прогнать тестом: она лежит ключами внутри ассета, и «клинок не заходит в тело
    /// ни в одной точке» там проверяется только глазами и лечится вслед за жалобой.
    /// Движение, заданное числами, — обычная функция, и её достаточно прогнать целиком.
    ///

    /// Этим же видом рисуются способности: у них те же кисть, клинок и корпус, а фаз даже
    /// меньше. Отличается только то, откуда берутся тики, и какая фаза считается последней.
    ///
    /// <b>Поза авторится дугой, а не углами костей.</b> Обратный подход уже проваливался:
    /// позы набирали углами, а судили по дуге, и первый удар уехал по X всего на 0.14 м —
    /// рез не пересекал среднюю линию тела и читался как отмахивание.
    /// </remarks>
    [CreateAssetMenu(fileName = "StrikeAnimation", menuName = "CubePG/Combat/Animation/Strike")]
    public sealed class StrikeAnimation : ScriptableObject
    {
        [Tooltip("Movement of the hand and the blade, phase by phase.")]
        [SerializeField] private StrikeMotionData _motion = new StrikeMotionData();

        [Tooltip("Whether this strike draws the weapon out of its sheath. A property of the strike, not of the weapon: only the first strike of the katana combo draws.")]
        [SerializeField] private bool _drawsFromSheath;

        [Tooltip("Whether the second hand joins the grip on this strike. The first two katana strikes are one handed; only the third is not.")]
        [SerializeField] private bool _isTwoHandedGrip;

        [Tooltip("Whether this strike puts the weapon back into its sheath while it holds the final pose. True for the last strike of a combo, so the combo ends where it began.")]
        [SerializeField] private bool _sheathesOnFinish;

        /// <summary>Движение удара по фазам.</summary>
        public StrikeMotionData Motion => _motion;

        /// <summary>Заполнено ли движение. Пустое означает, что рисовать нечем.</summary>
        public bool HasMotion => _motion != null && _motion.IsFilled;

        public bool DrawsFromSheath => _drawsFromSheath;
        public bool IsTwoHandedGrip => _isTwoHandedGrip;
        public bool SheathesOnFinish => _sheathesOnFinish;

        /// <summary>Собирает удар в памяти. Для авторинга и тестов.</summary>
        public static StrikeAnimation Create(StrikeMotionData motion)
        {
            StrikeAnimation animation = CreateInstance<StrikeAnimation>();
            animation._motion = motion;

            return animation;
        }
    }
}
