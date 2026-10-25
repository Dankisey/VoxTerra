using System.Collections.Generic;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Server.Features.Players
{
    // Lives as long as the session's world; a world save replaces it.
    public sealed class SessionAppearanceStorage : IAppearanceStorage
    {
        private readonly Dictionary<string, AppearanceSet> _appearancesByProfile = new();

        public bool TryLoad(string profileId, out AppearanceSet appearance)
        {
            return _appearancesByProfile.TryGetValue(profileId, out appearance);
        }

        public void Save(string profileId, AppearanceSet appearance)
        {
            _appearancesByProfile[profileId] = appearance;
        }
    }
}
