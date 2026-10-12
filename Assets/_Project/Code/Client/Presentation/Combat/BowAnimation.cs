using _Project.Code.Client.Presentation.Characters.Poses;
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
        [Tooltip("Pose of the shot: one track phase per shot phase — draw, hold, release, recovery. The track is authored level; the game turns it onto the launch line.")]
        [SerializeField] private PoseTrack _track;

        [Tooltip("Old movement data, kept only to move it into the track. Not read by the game.")]
        [SerializeField] private BowMotionData _motion = new BowMotionData();

        public PoseTrack Track => _track;

        /// <summary>Прежний формат движения: из него переносится дорожка.</summary>
        public BowMotionData Motion => _motion;

        public override bool HasMotion => _track != null;

        public static BowAnimation Create(PoseTrack track)
        {
            BowAnimation animation = CreateInstance<BowAnimation>();
            animation._track = track;

            return animation;
        }
    }
}
