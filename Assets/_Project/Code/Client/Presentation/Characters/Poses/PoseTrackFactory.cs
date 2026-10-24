using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class PoseTrackFactory
    {
        public PoseTrack Create(params PoseTrackPhase[] phases)
        {
            PoseTrack instance = ScriptableObject.CreateInstance<PoseTrack>();
            instance.Configure(phases);
            return instance;
        }
    }
}
