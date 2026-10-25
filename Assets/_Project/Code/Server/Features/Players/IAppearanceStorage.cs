using _Project.Code.Shared.Characters;

namespace _Project.Code.Server.Features.Players
{
    public interface IAppearanceStorage
    {
        bool TryLoad(string profileId, out AppearanceSet appearance);

        void Save(string profileId, AppearanceSet appearance);
    }
}
