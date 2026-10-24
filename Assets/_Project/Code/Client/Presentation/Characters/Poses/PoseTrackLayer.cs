using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class PoseTrackLayer : IPoseLayer
    {
        private readonly SampledTrack _track = new SampledTrack();
        private readonly TrackPointFinder _points = new TrackPointFinder();
        private readonly TrackTorsoPlacer _torso;
        private readonly TrackHandPlacer _hands;
        private readonly TrackFootPlacer _feet;

        private bool _hasReportedBrokenTrack;

        public PoseTrackLayer(PoseLayerKind kind, FootPlacement walker)
        {
            Kind = kind;
            _torso = new TrackTorsoPlacer(_track, _points);
            _hands = new TrackHandPlacer(_track, _points);
            _feet = new TrackFootPlacer(_track, _points, walker);
        }

        public PoseLayerKind Kind { get; }

        public float Weight => _track.Weight;

        public bool IsShown => _track.IsShown;

        public float HeadLookPitch => _track.IsHeadFollowingLook ? math.radians(_track.Head.LeanDegrees) * Weight : 0f;

        public void ShowAt(PoseTrack track, int phaseIndex, float phaseShare, float weight, in PoseTrackHands hands)
        {
            _track.Hide();
            _points.ForgetAim();

            if (weight <= 0f)
                return;

            if (track == null || track.TryGetPhase(phaseIndex, out PoseTrackPhase phase) == false)
            {
                ReportBrokenTrack(track, phaseIndex);

                return;
            }

            _track.Show(phase, phaseShare, weight, hands);
        }

        public void AimAt(in PoseTrackAim aim)
        {
            _points.AimAt(aim);
        }

        public bool IsPosed(PosePart part)
        {
            return IsShown && _track.Of(part).IsPosed;
        }

        public BowSample BowShape()
        {
            return _track.BowShape();
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (IsShown == false)
                return false;

            return _torso.TryGetTarget(bone, frame, out target)
                || _hands.TryGetTarget(bone, frame, out target)
                || _feet.TryGetTarget(bone, frame, out target);
        }

        private void ReportBrokenTrack(PoseTrack track, int phaseIndex)
        {
            if (_hasReportedBrokenTrack)
                return;

            _hasReportedBrokenTrack = true;
            string trackName = track == null ? "no track" : track.name;
            Debug.LogError($"Pose layer {Kind}: {trackName} has no phase {phaseIndex}, the pose is not shown");
        }
    }
}
