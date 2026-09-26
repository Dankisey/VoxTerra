using _Project.Code.Shared.Characters;

namespace _Project.Code.Server.Features.Players
{
    /// <remarks>Так задумано до вехи M10: смена внешности живёт до конца сессии.</remarks>
    public sealed class EmptyAppearanceStorage : IAppearanceStorage
    {
        public bool TryLoad(int clientId, out AppearanceSet appearance)
        {
            appearance = default;

            return false;
        }

        public void Save(int clientId, AppearanceSet appearance)
        {
        }
    }
}
