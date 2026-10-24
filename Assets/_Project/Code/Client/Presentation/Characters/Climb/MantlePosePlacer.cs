using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    internal sealed class MantlePosePlacer
    {
        private readonly PoseTrackDraft _draft;
        private readonly PoseTrackAnchorPoints _anchors;
        private readonly WallGrip _wallGrip;

        public MantlePosePlacer(PoseTrackDraft draft, PoseTrackAnchorPoints anchors, WallGrip wallGripDependency)
        {
            _wallGrip = wallGripDependency;
            _draft = draft;
            _anchors = anchors;
        }

        public void FindAnchors(in ClimbPoseFrame frame)
        {
            Vector3 from = frame.Climb.TransitionFrom;
            Vector3 to = frame.Climb.TransitionTo;
            Vector3 wallFace = from + frame.Facing * frame.Radius;
            Vector3 edge = new Vector3(wallFace.x, to.y, wallFace.z);
            Vector3 wallFoot = wallFace - frame.Facing * (frame.Settings.OffWall * frame.Body.Scale)
                + Vector3.up * (frame.Root.y - from.y);
            Vector3 ledgeFoot = edge + Vector3.up * frame.Body.AnkleHeight;
            SetAnchors(PosePart.LeftHand, edge, edge, frame.Facing);
            SetAnchors(PosePart.RightHand, edge, edge, frame.Facing);
            SetAnchors(PosePart.LeftFoot, wallFoot, ledgeFoot, frame.Facing);
            SetAnchors(PosePart.RightFoot, wallFoot, ledgeFoot, frame.Facing);
        }

        public void CheckFootholds(in ClimbPoseFrame frame, PoseTrack track, int phaseIndex)
        {
            if (frame.World == null || track == null || track.TryGetPhase(phaseIndex, out PoseTrackPhase phase) == false)
                return;

            foreach (PosePartMotion motion in phase.Parts)
            {
                bool isFoot = motion.Part == PosePart.LeftFoot || motion.Part == PosePart.RightFoot;

                if (isFoot == false || _draft.TryGetPointSpace(motion, PoseTrackKey.From, out PoseAnchorSpace space) == false)
                    continue;

                Vector3 probe = space.PointOf(motion.From.Point);
                bool hasFoothold = _wallGrip.HasWallBehind(frame.World, probe, frame.Facing);

                if (_anchors.TryGet(motion.Part, PoseTrackKey.From, out PoseAnchorPoint from))
                    _anchors.Set(motion.Part, PoseTrackKey.From, new PoseAnchorPoint(from.Position, from.ToSurface, hasFoothold));
            }
        }

        private void SetAnchors(PosePart part, Vector3 from, Vector3 to, Vector3 toSurface)
        {
            _anchors.Set(part, PoseTrackKey.From, new PoseAnchorPoint(from, toSurface));
            _anchors.Set(part, PoseTrackKey.To, new PoseAnchorPoint(to, toSurface));
        }
    }
}
