namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    public readonly struct MobSpeciesIdReader
    {
        private const ushort NO_ID = 0;
        public ushort IdOf(MobSpeciesDefinition species)
        {
            return species == null ? NO_ID : species.Id;
        }
    }
}
