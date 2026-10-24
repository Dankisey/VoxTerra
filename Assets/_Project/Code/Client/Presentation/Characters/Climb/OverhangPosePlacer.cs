using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    internal sealed class OverhangPosePlacer
    {
        private const int LEAN_SEARCH_STEPS = 5;
        private const float REACH_TOLERANCE = 0.02f;

        private const float LIFT_START_OUT_SHARE = 0.85f;

        private const float GRIP_ABOVE_LIP_BOTTOM = 0.05f;

        private readonly PoseTrackDraft _draft;
        private readonly PoseTrackAnchorPoints _anchors;
        private readonly OverhangClearance _overhangClearance;

        public OverhangPosePlacer(PoseTrackDraft draft, PoseTrackAnchorPoints anchors, OverhangClearance overhangClearanceDependency)
        {
            _overhangClearance = overhangClearanceDependency;
            _draft = draft;
            _anchors = anchors;
        }

        public void FindLipAnchors(in ClimbPoseFrame frame)
        {
            CharacterClimbPoseSettings settings = frame.Settings;
            _overhangClearance.LipEnds(frame.Climb, out Vector3 underLip, out Vector3 onLipFace);
            float lipFace = Vector3.Dot(onLipFace - frame.Root, frame.Facing) + frame.Radius - settings.OffWall * frame.Body.Scale;
            float lipBottom = underLip.y + frame.Height;
            Vector3 point = frame.Root + frame.Facing * lipFace;
            point.y = lipBottom + GRIP_ABOVE_LIP_BOTTOM;
            PoseAnchorPoint anchor = new PoseAnchorPoint(point, frame.Facing);
            _anchors.Set(PosePart.LeftHand, PoseTrackKey.To, anchor);
            _anchors.Set(PosePart.RightHand, PoseTrackKey.To, anchor);
        }

        public float LiftToReach(in ClimbPoseFrame frame, float lipOutShare)
        {
            _overhangClearance.LipEnds(frame.Climb, out _, out Vector3 onLipFace);
            float outOfTheLip = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LIFT_START_OUT_SHARE, OverhangClearance.FULL_WEIGHT, lipOutShare));
            float remainingRise = Mathf.Max(0f, onLipFace.y - frame.Root.y) * outOfTheLip;
            float leftLift = LiftForReach(PosePart.LeftHand);
            float rightLift = LiftForReach(PosePart.RightHand);

            return Mathf.Min(Mathf.Max(leftLift, rightLift), remainingRise);
        }

        public void PlaceTorsoKeepingHands(float baseLean, Vector3 surge)
        {
            float lean = _draft.SampleOf(PosePart.Hips).LeanDegrees;
            _draft.PlaceBody(new PoseBodyCorrection { WorldOffset = surge });

            if (AreHandsWithinReach())
                return;

            float reachable = baseLean;
            float unreachable = lean;

            for (int step = 0; step < LEAN_SEARCH_STEPS; step++)
            {
                float middle = (reachable + unreachable) * 0.5f;
                _draft.PlaceBody(new PoseBodyCorrection { LeanDeltaDegrees = middle - lean, WorldOffset = surge });

                if (AreHandsWithinReach())
                    reachable = middle;
                else
                    unreachable = middle;
            }

            _draft.PlaceBody(new PoseBodyCorrection { LeanDeltaDegrees = reachable - lean, WorldOffset = surge });
        }

        private bool AreHandsWithinReach()
        {
            return IsWithinReach(PosePart.LeftHand) && IsWithinReach(PosePart.RightHand);
        }

        private bool IsWithinReach(PosePart part)
        {
            return _draft.TryGetPointTarget(part, out PosePointTarget target) == false
                || Vector3.Distance(target.Joint, target.RequestedPoint) <= target.Reach + REACH_TOLERANCE;
        }

        private float LiftForReach(PosePart part)
        {
            if (_draft.TryGetPointTarget(part, out PosePointTarget target) == false)
                return 0f;

            float reach = target.Reach;
            Vector3 offset = target.RequestedPoint - target.Joint;
            float horizontal = new Vector2(offset.x, offset.z).magnitude;

            if (horizontal >= reach)
                return 0f;

            float allowedHeight = Mathf.Sqrt(reach * reach - horizontal * horizontal);

            return Mathf.Max(0f, offset.y - allowedHeight);
        }
    }
    }
