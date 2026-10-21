using _Project.Code.Shared.Characters;

namespace _Project.Code.Server.Features.Players
{
    public interface IAppearanceStorage
    {
        bool TryLoad(int clientId, out AppearanceSet appearance);

        void Save(int clientId, AppearanceSet appearance);
    }
}
