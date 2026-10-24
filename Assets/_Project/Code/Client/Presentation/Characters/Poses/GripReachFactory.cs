using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;
using UnityEngine;
using GripReach = _Project.Code.Client.Presentation.Characters.Poses.OffHandLayer.GripReach;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class GripReachFactory
    {
        internal GripReach From(CreatureRigView rig, CharacterEquipment equipment, StrikeAnimation strike)
        {
            bool hasGrip = equipment.TryGetOffHandGrip(out WeaponGrip grip);
            Transform hand = hasGrip ? rig.BoneOf(grip.OffHandBone) : null;
            if (hand == null)
                return default(GripReach);
            Transform root = rig.transform;
            Vector3 startLocal = root.InverseTransformPoint(hand.position);
            Quaternion startLocalRotation = Quaternion.Inverse(root.rotation) * hand.rotation;
            return new GripReach(grip.OffHandBone, startLocal, startLocalRotation, strike.GripReachArc, strike.GripReachSeconds, 0f);
        }
    }
}
