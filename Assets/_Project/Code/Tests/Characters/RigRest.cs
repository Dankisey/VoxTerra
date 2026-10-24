using System;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Tests.Characters
{
    internal static class RigRest
    {
        private static readonly CreatureBone[] _bones = (CreatureBone[])Enum.GetValues(typeof(CreatureBone));

        public static void Place(CreatureRigView rig)
        {
            foreach (CreatureBone bone in _bones)
                rig.PlaceAtLocalRest(bone);
        }
    }
}
