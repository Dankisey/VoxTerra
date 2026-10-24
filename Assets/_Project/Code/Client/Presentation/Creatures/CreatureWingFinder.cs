using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Creatures
{
    public sealed class CreatureWingFinder
    {
        public List<CreatureLimb> WingsOf(CreatureRigDefinition rig)
        {
            List<CreatureLimb> wings = new List<CreatureLimb>();
            foreach (CreatureLimb limb in rig.Limbs)
            {
                if (limb.Kind == CreatureLimbKind.Wing)
                    wings.Add(limb);
            }

            return wings;
        }

        public Vector3 WingRootsMiddleOf(CreatureRigView rig, List<CreatureLimb> wings)
        {
            Vector3 sum = Vector3.zero;
            foreach (CreatureLimb wing in wings)
                sum += rig.RestPositionOf(wing.Root);
            return sum / wings.Count;
        }
    }
}
