using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    internal readonly struct PosePointSpaceContext
    {
        public readonly PoseTrackDraftContext Draft;
        public readonly Quaternion BodyRotation;
        public readonly Quaternion DesiredBodyRotation;
        public readonly PoseBodyCorrection BodyCorrection;
        public readonly Vector3[] SourcePoints;
        public readonly Quaternion[] SourceRotations;
        public readonly Vector3[] PlacedSourcePoints;
        public readonly Quaternion[] PlacedSourceRotations;
        public readonly int BoneIndex;

        public PosePointSpaceContext(
            PoseTrackDraftContext draft,
            Quaternion bodyRotation,
            Quaternion desiredBodyRotation,
            PoseBodyCorrection bodyCorrection,
            Vector3[] sourcePoints,
            Quaternion[] sourceRotations,
            Vector3[] placedSourcePoints,
            Quaternion[] placedSourceRotations,
            int boneIndex
        )
        {
            Draft = draft;
            BodyRotation = bodyRotation;
            DesiredBodyRotation = desiredBodyRotation;
            BodyCorrection = bodyCorrection;
            SourcePoints = sourcePoints;
            SourceRotations = sourceRotations;
            PlacedSourcePoints = placedSourcePoints;
            PlacedSourceRotations = placedSourceRotations;
            BoneIndex = boneIndex;
        }
    }
}
