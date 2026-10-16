using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    /// <summary>Кость, с которой двигается торс бойца: за ней следует застрявшее в торсе.</summary>
    /// <remarks>
    /// У гуманоида цельный торс растянут от таза до верха груди и повёрнут средним между ними — ближе всего
    /// к нему кость Chest; у зверей торс висит на Spine. Чистый выбор без состояния, поэтому статика.
    /// </remarks>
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
