using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    public static class CombatantTorsoBone
    {
        public static Transform Of(CreatureRigView rig)
        {
            if (rig == null)
                return null;

            bool isHumanoid = rig.BoneOf(CreatureBone.UpperChest) != null;
            Transform bone = isHumanoid ? rig.BoneOf(CreatureBone.Chest) : rig.BoneOf(CreatureBone.Spine);

            return bone != null ? bone : rig.BoneOf(CreatureBone.Hips);
        }
    }
}
