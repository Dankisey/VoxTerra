using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    /// <summary>Кисти и стопы на гранях блоков: где искать опору по циклу перехвата и как поставить конечность.</summary>
    internal sealed class ClimbLimbPlacement
    {
        /// <summary>Вперёд за плоскость стены, в метрах.</summary>
        private const float HAND_REACH_AHEAD = 0.4f;

        /// <summary>Как далеко вперёд за плоскость стены стопа ищет грань, в метрах: под карнизом стена отступает.</summary>
        private const float FOOT_REACH_AHEAD = 0.6f;

        private const float FOOT_REACH_SHARE = 1f;

        /// <summary>Зазор между левой и правой конечностью в самой близкой точке хода вбок, в метрах.</summary>
        private const float NO_CROSS_GAP = 0.05f;

        /// <summary>Короче этого направление не считается: вдоль грани берётся ось вбок.</summary>
        private const float MIN_DIRECTION = 0.0005f;

        private readonly PoseTrackDraft _draft;
        private readonly ClimbHoldMemory _memory;

        public ClimbLimbPlacement(PoseTrackDraft draft, ClimbHoldMemory memory)
        {
            _draft = draft;
            _memory = memory;
        }

        /// <param name="index">Кость из <see cref="ClimbPoseBones"/>: кисть или стопа.</param>
        /// <param name="side">Сдвиг вбок от середины тела, в долях масштаба: минус — влево.</param>
        /// <param name="phaseShift">Сдвиг цикла перехвата: противоположные конечности идут в противофазе.</param>
        /// <param name="joint">Плечо или таз: досягаемость меряется от настоящего сустава.</param>
        /// <param name="pathMeters">Путь тела по стене: от него, а не от времени, идёт цикл.</param>
        /// <param name="motion">Единичное направление движения тела по стене, в мире.</param>
        public ClimbHold Aim(
            in ClimbPoseFrame frame,
            int index,
            float side,
            float height,
            float phaseShift,
            Vector3 joint,
            float pathMeters,
            Vector3 motion
        )
        {
            ClimbHold aim = AimOnCycle(frame, index, side, height, phaseShift, joint, pathMeters, motion);

            return _memory.WithRegrab(LimbOf(index), aim);
        }

        public static void KeepApart(ref ClimbHold left, ref ClimbHold right, float minGap, in ClimbPoseFrame frame)
        {
            Vector3 between = right.Point - left.Point;
            float distance = between.magnitude;

            if (distance >= minGap)
                return;

            Vector3 apart = distance > MIN_DIRECTION ? between / distance : frame.Right;
            float push = (minGap - distance) * 0.5f;

            left = new ClimbHold(left.Point - AlongSurface(apart, left.ToSurface, frame) * push, left.ToSurface);
            right = new ClimbHold(right.Point + AlongSurface(apart, right.ToSurface, frame) * push, right.ToSurface);
        }

        public void ReleaseUnreachableHolds()
        {
            ReleaseUnreachableHold(PosePart.LeftHand, ClimbPoseBones.LEFT_HAND);
            ReleaseUnreachableHold(PosePart.RightHand, ClimbPoseBones.RIGHT_HAND);
            ReleaseUnreachableHold(PosePart.LeftFoot, ClimbPoseBones.LEFT_FOOT);
            ReleaseUnreachableHold(PosePart.RightFoot, ClimbPoseBones.RIGHT_FOOT);
        }

        private static int LimbOf(int index)
        {
            return index - ClimbPoseBones.LEFT_HAND;
        }

        private static Vector3 AlongSurface(Vector3 direction, Vector3 toSurface, in ClimbPoseFrame frame)
        {
            Vector3 along = Vector3.ProjectOnPlane(direction, toSurface);

            return along.sqrMagnitude > MIN_DIRECTION ? along.normalized : Vector3.ProjectOnPlane(frame.Right, toSurface).normalized;
        }

        private static float StanceSide(float side, float plantedTravel, in ClimbPoseFrame frame, Vector3 motion)
        {
            float sideways = Mathf.Abs(Vector3.Dot(motion, frame.Right));
            float apart = Mathf.Max(Mathf.Abs(side), plantedTravel * 0.5f + NO_CROSS_GAP) * Mathf.Sign(side);

            return Mathf.Lerp(side, apart, sideways);
        }

        private ClimbHold AimOnCycle(
            in ClimbPoseFrame frame,
            int index,
            float side,
            float height,
            float phaseShift,
            Vector3 joint,
            float pathMeters,
            Vector3 motion
        )
        {
            CharacterClimbPoseSettings settings = frame.Settings;
            float scale = frame.Body.Scale;
            float stride = settings.Stride * scale;
            float cycleOffset = ClimbLimbCycle.HeightOffset(pathMeters, phaseShift, stride, settings.PlantShare);
            float stanceSide = StanceSide(side * scale, stride * settings.PlantShare, frame, motion);
            Vector3 start = frame.Root + Vector3.up * height + frame.Right * stanceSide + motion * cycleOffset;
            bool hasNewHold = TryFindHold(frame, index, start, joint, out ClimbHold newHold);
            ClimbHold aim = hasNewHold ? newHold : WithoutHold(frame, index);
            bool isPlanted = ClimbLimbCycle.IsPlanted(pathMeters, phaseShift, stride, settings.PlantShare);
            float swingShare = ClimbLimbCycle.SwingShare(pathMeters, phaseShift, stride, settings.PlantShare);

            return _memory.Follow(LimbOf(index), start, hasNewHold, newHold, aim, isPlanted, swingShare);
        }

        private bool TryFindHold(in ClimbPoseFrame frame, int index, Vector3 start, Vector3 joint, out ClimbHold hold)
        {
            float offWall = frame.Settings.OffWall * frame.Body.Scale;

            if (frame.World == null)
            {
                hold = new ClimbHold(start + frame.Facing * (frame.Radius - offWall), frame.Facing);

                return true;
            }

            Vector3 wallDirection = WallFinder.DirectionOf(frame.Climb.Wall);
            Vector3 fromWallDirection = WallFinder.DirectionOf(frame.Climb.FromWall);
            float sideSign = Mathf.Sign(Vector3.Dot(start - frame.Root, frame.Right));
            Vector3 aroundTheEdge = (frame.Facing - frame.Right * sideSign).normalized;

            return TryFindHoldAhead(frame, index, start, joint, frame.Facing, out hold)
                || TryFindHoldAhead(frame, index, start, joint, wallDirection, out hold)
                || TryFindHoldAhead(frame, index, start, joint, fromWallDirection, out hold)
                || TryFindHoldAhead(frame, index, start, joint, aroundTheEdge, out hold);
        }

        private bool TryFindHoldAhead(in ClimbPoseFrame frame, int index, Vector3 start, Vector3 joint, Vector3 forward, out ClimbHold hold)
        {
            hold = default(ClimbHold);

            if (forward.sqrMagnitude <= 0f)
                return false;

            float offWall = frame.Settings.OffWall * frame.Body.Scale;
            Vector3 bodyCenter = frame.BodyCenterAt(start.y);
            bool isHand = index == ClimbPoseBones.LEFT_HAND || index == ClimbPoseBones.RIGHT_HAND;

            if (isHand)
            {
                Vector3 towardBody = frame.Root - start;
                towardBody.y = 0f;
                towardBody = towardBody.normalized;

                bool hasHandHold = ClimbHoldFinder.TryFindHandHold(
                    frame.World,
                    bodyCenter,
                    start,
                    forward,
                    towardBody,
                    frame.Radius + HAND_REACH_AHEAD,
                    offWall,
                    out hold
                );

                return hasHandHold && Vector3.Distance(hold.Point, joint) <= frame.HandReach;
            }

            bool hasFoothold = ClimbHoldFinder.TryFindFootHold(
                frame.World,
                bodyCenter,
                start,
                forward,
                frame.Radius + FOOT_REACH_AHEAD,
                offWall,
                out hold
            );

            return hasFoothold && Vector3.Distance(hold.Point, joint) <= frame.Body.LegReach * FOOT_REACH_SHARE;
        }

        /// <summary>Без опоры конечность остаётся в позе под лазанием — в воздухе как в прыжке, — а не тянется в пустоту.</summary>
        private ClimbHold WithoutHold(in ClimbPoseFrame frame, int index)
        {
            return new ClimbHold(_draft.BeneathPointOf(ClimbPoseBones.BoneAt(index)), frame.Facing);
        }

        private void ReleaseUnreachableHold(PosePart part, int index)
        {
            if (_draft.TryGetPointTarget(part, out PosePointTarget target))
                _memory.ReleaseIfOutOfReach(LimbOf(index), target.RequestedPoint, target.Joint, target.Reach, target.LimitedPoint);
        }
    }
}
