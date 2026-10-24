using System;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Tests.Characters
{
    public sealed class RigRest
    {
        private readonly CreatureBone[] _bones = (CreatureBone[])Enum.GetValues(typeof(CreatureBone));

        public void Place(CreatureRigView rig)
        {
            foreach (CreatureBone bone in _bones)
                rig.PlaceAtLocalRest(bone);
        }
    }
}
