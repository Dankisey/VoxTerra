using System;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Glide
{
    /// <summary>Часы, переходы и положение планера. Авторская поза — в дорожке, геометрия и точки хвата — в модели.</summary>
    [Serializable]
    public sealed class CharacterGlidePoseSettings
    {
        [SerializeField] private PoseTrack _track;

        [Tooltip("Replaceable glider prefab. Its grip anchors place the hands.")]
        [SerializeField] private GliderModel _model;

        [Header("Fade")]
        [Tooltip("Time to blend into the gliding pose and unfold the wing after the glider opens, in seconds.")]
        [SerializeField, Min(0.01f)] private float _enterSeconds = 0.15f;

        [Tooltip("Time to blend back to the ordinary pose and fold the wing after the glider closes, in seconds.")]
        [SerializeField, Min(0.01f)] private float _exitSeconds = 0.2f;

        [Tooltip("How fast the shown nose angle and bank follow the simulation, in seconds. They arrive once per tick.")]
        [SerializeField, Min(0.01f)] private float _angleTimeConstant = 0.08f;

        [Header("Placement")]
        [Tooltip("Height above the feet origin the body turns around, in meters: about the chest, where the body hangs from the bar.")]
        [SerializeField, Min(0f)] private float _bodyPivotHeight = 1.3f;

        [Tooltip("Height of the wing above the body pivot along the glider up, in meters.")]
        [SerializeField, Min(0f)] private float _wingAbovePivot = 0.95f;

        [Tooltip("Time of one sway of the feet, in seconds.")]
        [SerializeField, Min(0.1f)] private float _swaySeconds = 1.6f;

        public PoseTrack Track => _track;
        public GliderModel Model => _model;
        public float EnterSeconds => _enterSeconds;
        public float ExitSeconds => _exitSeconds;
        public float AngleTimeConstant => _angleTimeConstant;
        public float BodyPivotHeight => _bodyPivotHeight;
        public float WingAbovePivot => _wingAbovePivot;
        public float SwaySeconds => _swaySeconds;

        public void WithTrackForAuthoring(PoseTrack track)
        {
            _track = track;
        }

        public void WithModelForAuthoring(GliderModel model)
        {
            _model = model;
        }
    }
}
