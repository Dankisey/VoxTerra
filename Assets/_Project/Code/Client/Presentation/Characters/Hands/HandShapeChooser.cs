using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Hands
{
    // Picks each hand's shape from what the body is doing. Earlier rules win: support and holds first, then weapons.
    public sealed class HandShapeChooser
    {
        public HandShape ShapeOf(HumanoidPose pose, in HumanoidPoseInput input, CreatureBone hand)
        {
            bool isOpenForSupport = pose.StaggerSeat.IsSupportingGround
                || pose.SwimPose.IsStroking
                || pose.CarriedPose.IsFlailing;

            if (isOpenForSupport)
                return HandShape.Open;

            if (pose.ClimbPose.IsHoldingWall || pose.GlidePose.IsHoldingBar)
                return HandShape.BladeGrip;

            if (pose.BowLayer.HasBow)
                return BowShapeOf(pose.BowLayer, hand);

            if (pose.StrikeLayer.HasStrike && pose.StrikeLayer.IsEmptyHanded)
                return EmptyHandStrikeShapeOf(pose, input.Action);

            if (TryGetWeaponShape(pose, input.Action, hand, out HandShape weaponShape))
                return weaponShape;

            if (input.IsAirborne)
                return HandShape.Open;

            return input.IsRunning ? HandShape.Fist : HandShape.Relaxed;
        }

        private HandShape BowShapeOf(BowLayer bow, CreatureBone hand)
        {
            if (hand != bow.StringHand)
                return bow.HoldsBow ? HandShape.BowGrip : HandShape.Relaxed;

            bool isDrawing = bow.StringPhase == CombatActionPhase.Draw || bow.StringPhase == CombatActionPhase.Hold;

            if (isDrawing)
                return HandShape.Pinch;

            return bow.StringPhase == CombatActionPhase.Release ? HandShape.Open : HandShape.Relaxed;
        }

        private HandShape EmptyHandStrikeShapeOf(HumanoidPose pose, in HumanoidActionInput action)
        {
            if (pose.Equipment.TryGetStrikePose(action, out StrikeAnimation strike) == false)
                return HandShape.Fist;

            bool isBeforeRelease = action.VisiblePhase == CombatActionPhase.Windup;

            return isBeforeRelease ? strike.EmptyHandShape : strike.ReleasedHandShape;
        }

        private bool TryGetWeaponShape(HumanoidPose pose, in HumanoidActionInput action, CreatureBone hand, out HandShape shape)
        {
            CharacterEquipment equipment = pose.Equipment;
            shape = equipment.IsBowEquipped ? HandShape.BowGrip : HandShape.BladeGrip;
            bool holdsPiece = equipment.TryGetPosedPieceOnHand(out WeaponHold pieceHold) && pieceHold.Bone == hand;
            bool holdsGuard = action.IsCombatMode && equipment.TryGetGuard(out Vector3 _, out CreatureBone guardHand) && guardHand == hand;

            if (holdsPiece || holdsGuard)
                return true;

            shape = HandShape.BladeGrip;
            bool gripsWithSecondHand = pose.OffHandLayer.IsGripping && hand == pose.FreeHand;
            bool restsOnSheath = action.IsCombatMode
                && pose.OffHandLayer.IsResting
                && equipment.TryGetOffHandRest(out Vector3 _, out CreatureBone restHand)
                && restHand == hand;

            return gripsWithSecondHand || restsOnSheath;
        }
    }
}
