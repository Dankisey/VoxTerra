using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Выстрел из лука: натяжение, удержание, выпуск и отход.</summary>
    /// <remarks>
    /// Отдельный вид, а не тот же удар: фазы у лука другие, и вторая кисть делает своё
    /// дело, а не лежит на рукояти. Одно движение на все четыре фазы, потому что руки
    /// делают одно дело, а не четыре разных.
    /// </remarks>
    [CreateAssetMenu(fileName = "BowAnimation", menuName = "CubePG/Combat/Animation/Bow")]
    public sealed class BowAnimation : ScriptableObject
    {
        [Tooltip("Movement of both hands and the bow, phase by phase.")]
        [SerializeField] private BowMotionData _motion = new BowMotionData();

        /// <summary>Движение лука по фазам.</summary>
        public BowMotionData Motion => _motion;

        /// <summary>Заполнено ли движение. Пустое означает, что рисовать нечем.</summary>
        public bool HasMotion => _motion != null && _motion.IsFilled;

        /// <summary>Собирает выстрел в памяти. Для авторинга и тестов.</summary>
        public static BowAnimation Create(BowMotionData motion)
        {
            BowAnimation animation = CreateInstance<BowAnimation>();
            animation._motion = motion;

            return animation;
        }
    }
}
