using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Выстрел из лука: натяжение, удержание, выпуск и отход.</summary>
    /// <remarks>
    /// Отдельный вид, а не удар: фазы у лука другие, и вторая кисть тянет тетиву, а не лежит на рукояти.
    /// </remarks>
    [CreateAssetMenu(fileName = "BowAnimation", menuName = "CubePG/Combat/Animation/Bow")]
    public sealed class BowAnimation : ActionAnimation
    {
        [Tooltip("Movement of both hands and the bow, phase by phase.")]
        [SerializeField] private BowMotionData _motion = new BowMotionData();

        public BowMotionData Motion => _motion;
        public override bool HasMotion => _motion != null && _motion.IsFilled;

        /// <summary>Собирает выстрел в памяти — для авторинга и тестов.</summary>
        public static BowAnimation Create(BowMotionData motion)
        {
            BowAnimation animation = CreateInstance<BowAnimation>();
            animation._motion = motion;

            return animation;
        }
    }
}
