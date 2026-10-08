using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Кость, с которой двигается торс бойца: за ней следует застрявшее в торсе.</summary>
    /// <remarks>
    /// У гуманоида (игрок, гоблин) цельный торс растянут от таза до верха груди и повёрнут средним между ними —
    /// ближе всего к нему кость Chest. У зверей (волколак, мышь) часть торса висит на Spine.
    /// Чистый выбор по арматуре без состояния, поэтому статика.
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
