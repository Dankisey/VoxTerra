using System;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Tests.Characters
{
    /// <summary>Арматура в позе покоя — так сборщик кадра начинает каждую кость, когда слоёв ниже нет.</summary>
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
