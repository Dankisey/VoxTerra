using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    /// <summary>Карниз и потолок: перелезание через кромку, срыв под глубоким карнизом, голова под блоком.</summary>
    internal sealed class OverhangPosePlacer
    {
        private const float NO_WEIGHT = 0f;
        private const float FULL_WEIGHT = 1f;
        private const float SLIP_CEILING_CLEARANCE = 0.1f;
        private const float CEILING_SEARCH_MARGIN = 0.1f;

        /// <summary>Полтолщины корпуса, в метрах: лёжа на спине, грудь выше таза на столько.</summary>
        private const float BODY_HALF_DEPTH = 0.25f;

        private const int LEAN_SEARCH_STEPS = 5;
        private const float REACH_TOLERANCE = 0.02f;

        /// <summary>С какой доли выхода из-под карниза тело можно подбросить к кромке: раньше голова зашла бы в него.</summary>
        private const float LIFT_START_OUT_SHARE = 0.85f;

        private const float GRIP_ABOVE_LIP_BOTTOM = 0.05f;

        private readonly PoseTrackDraft _draft;
        private readonly PoseTrackAnchorPoints _anchors;

        public OverhangPosePlacer(PoseTrackDraft draft, PoseTrackAnchorPoints anchors)
        {
            _draft = draft;
            _anchors = anchors;
        }

        /// <remarks>Под глубоким карнизом коробка симуляции остаётся внизу, и из неё кисти не достали бы до его нижней грани.</remarks>
        public static float SlipLiftOf(in ClimbPoseFrame frame, float leanBackDegrees, Vector3 hips)
        {
            if (frame.Climb.Mode != ClimbMode.Slipping)
                return 0f;

            CharacterProportions body = frame.Body;
            float lean = leanBackDegrees * Mathf.Deg2Rad;
            float lipBottom = frame.Climb.TransitionFrom.y + frame.Height;
            float headTopAboveHips = (CharacterRigConstants.RIG_HEIGHT * body.Scale - body.HipHeight) * Mathf.Cos(lean);
            float chestAboveHips = BODY_HALF_DEPTH * body.Scale * Mathf.Sin(lean);
            float highestTop = Mathf.Max(headTopAboveHips, chestAboveHips);
            float highestHips = lipBottom - SLIP_CEILING_CLEARANCE * body.Scale - highestTop;

            return Mathf.Max(0f, highestHips - hips.y);
        }

        /// <summary>Насколько тело на перелезании через карниз вышло из-под него: 0 — у стены, 1 — перед его гранью.</summary>
        public static float LipOutShareOf(in ClimbPoseFrame frame)
        {
            if (frame.Climb.Mode != ClimbMode.PassingOverhang)
                return NO_WEIGHT;

            LipEnds(frame.Climb, out Vector3 underLip, out Vector3 onLipFace);
            float across = HorizontalDistance(underLip, onLipFace);

            return across > 0f ? Mathf.Clamp01(HorizontalDistance(underLip, frame.Root) / across) : FULL_WEIGHT;
        }

        /// <remarks>Где кромка, знает сам переход: на передней грани карниза стоит его верхний конец, а нижний упирается макушкой в нижнюю грань.</remarks>
        public void FindLipAnchors(in ClimbPoseFrame frame)
        {
            CharacterClimbPoseSettings settings = frame.Settings;
            LipEnds(frame.Climb, out Vector3 underLip, out Vector3 onLipFace);
            float lipFace = Vector3.Dot(onLipFace - frame.Root, frame.Facing) + frame.Radius - settings.OffWall * frame.Body.Scale;
            float lipBottom = underLip.y + frame.Height;
            Vector3 point = frame.Root + frame.Facing * lipFace;
            point.y = lipBottom + GRIP_ABOVE_LIP_BOTTOM;
            PoseAnchorPoint anchor = new PoseAnchorPoint(point, frame.Facing);
            _anchors.Set(PosePart.LeftHand, PoseTrackKey.To, anchor);
            _anchors.Set(PosePart.RightHand, PoseTrackKey.To, anchor);
        }

        /// <remarks>
        /// Руки коротки: выйдя из-под карниза, тело ещё ниже его кромки, и кисти висели бы под ней в воздухе.
        /// Рывок подбрасывает тело к кромке раньше коробки симуляции — ровно настолько, чтобы кисти достали,
        /// и не выше передней грани карниза, куда тело и так придёт.
        /// </remarks>
        public float LiftToReach(in ClimbPoseFrame frame, float lipOutShare)
        {
            LipEnds(frame.Climb, out _, out Vector3 onLipFace);
            float outOfTheLip = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LIFT_START_OUT_SHARE, FULL_WEIGHT, lipOutShare));
            float remainingRise = Mathf.Max(0f, onLipFace.y - frame.Root.y) * outOfTheLip;
            float leftLift = LiftForReach(PosePart.LeftHand);
            float rightLift = LiftForReach(PosePart.RightHand);

            return Mathf.Min(Mathf.Max(leftLift, rightLift), remainingRise);
        }

        /// <remarks>Руки коротки: сильно отогнутое тело держалось бы за воздух.</remarks>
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

        /// <summary>Под любым потолком тело опускается так, чтобы над поставленной головой оставался зазор.</summary>
        public static void KeepHeadUnderCeiling(in ClimbPoseFrame frame)
        {
            CreatureRigView rig = frame.Rig;
            Transform head = rig.BoneOf(CreatureBone.Head);
            Transform hips = rig.BoneOf(CreatureBone.Hips);
            bool hasBones = head != null && hips != null && frame.World != null;

            if (hasBones == false)
                return;

            float scale = frame.Body.Scale;
            float headSize = (CharacterRigConstants.RIG_HEIGHT - rig.RestPositionOf(CreatureBone.Head).y) * scale;
            Vector3 headUp = head.rotation * Quaternion.Inverse(rig.RestRotationOf(CreatureBone.Head)) * Vector3.up;
            float headTopRise = Mathf.Max(0f, headUp.y * headSize);
            float searchHeight = headTopRise + SLIP_CEILING_CLEARANCE * scale + CEILING_SEARCH_MARGIN;
            bool hasCeiling = VoxelRaycast.TryFirstSolid(frame.World, head.position, Vector3.up, searchHeight, out float ceilingDistance);

            if (hasCeiling == false)
                return;

            float sink = headTopRise + SLIP_CEILING_CLEARANCE * scale - ceilingDistance;

            if (sink > 0f)
                hips.position -= Vector3.up * sink;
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

        /// <summary>Насколько поднять сустав, чтобы конечность достала опору; сбоку недостающее подъёмом не добрать.</summary>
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

        /// <summary>Концы перелезания в какую бы сторону оно ни шло: под карнизом у стены и на его передней грани.</summary>
        private static void LipEnds(ClimbState climb, out Vector3 underLip, out Vector3 onLipFace)
        {
            bool isGoingUp = climb.TransitionTo.y >= climb.TransitionFrom.y;
            underLip = isGoingUp ? climb.TransitionFrom : climb.TransitionTo;
            onLipFace = isGoingUp ? climb.TransitionTo : climb.TransitionFrom;
        }

        private static float HorizontalDistance(Vector3 from, Vector3 to)
        {
            return Vector2.Distance(new Vector2(from.x, from.z), new Vector2(to.x, to.z));
        }
    }
}
