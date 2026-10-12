using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Удар или телесная способность: дорожка позы по фазам действия и то, что удар делает с оружием.</summary>
    [CreateAssetMenu(fileName = "StrikeAnimation", menuName = "CubePG/Combat/Animation/Strike")]
    public sealed class StrikeAnimation : ActionAnimation
    {
        [Tooltip("Pose of the strike: one track phase per action phase — windup, active, recovery, finish.")]
        [SerializeField] private PoseTrack _track;

        [Tooltip("Old movement data, kept only to move it into the track. Not read by the game.")]
        [SerializeField] private StrikeMotionData _motion = new StrikeMotionData();

        [Tooltip("Whether this strike draws the weapon out of its sheath. A property of the strike, not of the weapon: only the first strike of the katana combo draws.")]
        [SerializeField] private bool _drawsFromSheath;

        [Tooltip("Whether the second hand joins the grip on this strike. The first two katana strikes are one handed; only the third is not.")]
        [SerializeField] private bool _isTwoHandedGrip;

        [Tooltip("Whether this strike puts the weapon back into its sheath while it holds the final pose. True for the last strike of a combo, so the combo ends where it began.")]
        [SerializeField] private bool _sheathesOnFinish;

        public PoseTrack Track => _track;

        /// <summary>Прежний формат движения: из него переносится дорожка.</summary>
        public StrikeMotionData Motion => _motion;

        public override bool HasMotion => _track != null;
        public bool DrawsFromSheath => _drawsFromSheath;
        public bool IsTwoHandedGrip => _isTwoHandedGrip;
        public bool SheathesOnFinish => _sheathesOnFinish;

        public static StrikeAnimation Create(PoseTrack track)
        {
            StrikeAnimation animation = CreateInstance<StrikeAnimation>();
            animation._track = track;

            return animation;
        }
    }
}
