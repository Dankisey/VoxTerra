using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Подтягивание на уступ: кисти на краю, корпус переваливается через него, стопы закидываются наверх.</summary>
    internal sealed class MantlePosePlacer
    {
        private const float LEFT = -1f;
        private const float RIGHT = 1f;
        private const float LEAD_FOOT_START_RISE_SHARE = 0.6f;

        private readonly ClimbPoseBones _bones;
        private readonly ClimbLimbPlacement _limbs;

        public MantlePosePlacer(ClimbPoseBones bones, ClimbLimbPlacement limbs)
        {
            _bones = bones;
            _limbs = limbs;
        }

        public void Place(in ClimbPoseFrame frame)
        {
            CharacterClimbPoseSettings settings = frame.Settings;
            float scale = frame.Body.Scale;
            Vector3 from = frame.Climb.TransitionFrom;
            Vector3 to = frame.Climb.TransitionTo;
            float rise = Mathf.InverseLerp(from.y, to.y, frame.Root.y);
            Vector2 flatFrom = new Vector2(from.x, from.z);
            Vector2 flatTo = new Vector2(to.x, to.z);
            Vector2 flatRoot = new Vector2(frame.Root.x, frame.Root.z);
            float forward = Mathf.InverseLerp(0f, Vector2.Distance(flatFrom, flatTo), Vector2.Distance(flatFrom, flatRoot));
            float lean = Mathf.Lerp(-settings.LeanBackDegrees, settings.MantleLeanDegrees, Mathf.SmoothStep(0f, 1f, rise));

            _bones.PlaceTorso(frame, lean, Vector3.zero);
            _bones.TiltHead(frame, settings.HeadUpDegrees * (1f - rise));

            Vector3 wallFaceAtStart = from + frame.Facing * frame.Radius;
            Vector3 edge = new Vector3(wallFaceAtStart.x, to.y, wallFaceAtStart.z);
            Vector3 handsOnEdge = edge + frame.Facing * (settings.MantleHandOverEdge * scale);
            Vector3 leftHand = handsOnEdge + frame.Right * (LEFT * settings.MantleHandSide * scale);
            Vector3 rightHand = handsOnEdge + frame.Right * (RIGHT * settings.MantleHandSide * scale);

            _limbs.PlaceHand(frame, ClimbPoseBones.LEFT_HAND, CreatureBone.LeftUpperArm, new ClimbHold(leftHand, frame.Facing));
            _limbs.PlaceHand(frame, ClimbPoseBones.RIGHT_HAND, CreatureBone.RightUpperArm, new ClimbHold(rightHand, frame.Facing));

            float feetHeightOnWall = frame.Root.y - from.y + settings.FootRaise * scale;
            Vector3 feetOnWall = wallFaceAtStart - frame.Facing * (settings.OffWall * scale) + Vector3.up * feetHeightOnWall;
            Vector3 feetOnLedge = edge + frame.Facing * (settings.MantleFootOverEdge * scale) + Vector3.up * frame.Body.AnkleHeight;
            float leadFoot = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LEAD_FOOT_START_RISE_SHARE, 1f, rise));
            float trailFoot = Mathf.SmoothStep(0f, 1f, forward);

            PlaceFoot(frame, ClimbPoseBones.LEFT_FOOT, LEFT, feetOnWall, feetOnLedge, leadFoot);
            PlaceFoot(frame, ClimbPoseBones.RIGHT_FOOT, RIGHT, feetOnWall, feetOnLedge, trailFoot);
        }

        /// <param name="share">Доля пути стопы со стены на уступ.</param>
        private void PlaceFoot(in ClimbPoseFrame frame, int index, float side, Vector3 onWall, Vector3 onLedge, float share)
        {
            Vector3 sideways = frame.Right * (side * frame.Settings.FootSide * frame.Body.Scale);
            Vector3 wallFoot = FootholdOrAir(frame, index, onWall + sideways);
            Vector3 target = Vector3.Lerp(wallFoot, onLedge + sideways, share);

            _limbs.PlaceFoot(frame, index, new ClimbHold(target, frame.Facing));
        }

        private Vector3 FootholdOrAir(in ClimbPoseFrame frame, int index, Vector3 target)
        {
            bool hasFoothold = frame.World == null || WallGrip.HasWallBehind(frame.World, target, frame.Facing);

            return hasFoothold ? target : _bones.BeneathPositionOf(index);
        }
    }
}
