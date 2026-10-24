using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public struct PoseTrackDraftContext
    {
        public PoseTrack Track;
        public int FirstPhase;
        public int SecondPhase;
        public float Blend;
        public float PhaseShare;
        public PoseCycleTime Clocks;
        public PoseFrame Frame;
        public Quaternion PoseRotation;
        public float BodyLeanDegrees;
        public Vector3 BodyPivot;
        public Vector3 GliderLeftGrip;
        public Vector3 GliderRightGrip;
        public bool HasGliderGrips;
        public PoseTrackAnchorPoints AnchorPoints;
        public float HandReach;
        public float BodyWeight;
        public float LegsWeight;
    }
}
