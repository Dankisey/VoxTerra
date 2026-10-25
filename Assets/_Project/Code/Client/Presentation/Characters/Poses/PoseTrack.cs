using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    [CreateAssetMenu(fileName = "PoseTrack", menuName = "VoxTerra/Characters/Animation/Pose Track")]
    public sealed class PoseTrack : ScriptableObject
    {
        internal const string PHASES_FIELD = nameof(_phases);

        [Tooltip("Phases in the order they are played. Who plays the track decides which phase is shown and how far it has gone.")]
        [SerializeField] private PoseTrackPhase[] _phases = Array.Empty<PoseTrackPhase>();

        public int PhaseCount => _phases?.Length ?? 0;

        public bool TryGetPhase(int index, out PoseTrackPhase phase)
        {
            bool hasPhase = index >= 0 && index < PhaseCount && _phases[index] != null;
            phase = hasPhase ? _phases[index] : null;

            return hasPhase;
        }

        internal void Configure(params PoseTrackPhase[] phases)
        {
            _phases = phases;
        }
    }
}
