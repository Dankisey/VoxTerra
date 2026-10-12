using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Поза во времени: фазы, в каждой — ключи частей тела от тела или от якорей кода.</summary>
    /// <remarks>
    /// Время фазы дорожке даёт тот, кто её играет: фаза действия по тику, вес посадки, доля перехода. Сама
    /// дорожка о времени игры ничего не знает, поэтому одна и та же играется и в игре, и в предпросмотре.
    /// </remarks>
    [CreateAssetMenu(fileName = "PoseTrack", menuName = "CubePG/Characters/Animation/Pose Track")]
    public sealed class PoseTrack : ScriptableObject
    {
        [Tooltip("Phases in the order they are played. Who plays the track decides which phase is shown and how far it has gone.")]
        [SerializeField] private PoseTrackPhase[] _phases = Array.Empty<PoseTrackPhase>();

        public int PhaseCount => _phases?.Length ?? 0;

        public bool TryGetPhase(int index, out PoseTrackPhase phase)
        {
            bool hasPhase = index >= 0 && index < PhaseCount && _phases[index] != null;
            phase = hasPhase ? _phases[index] : null;

            return hasPhase;
        }

        public static PoseTrack Create(params PoseTrackPhase[] phases)
        {
            PoseTrack track = CreateInstance<PoseTrack>();
            track._phases = phases;

            return track;
        }
    }
}
