using _Project.Code.Shared.Characters;

namespace _Project.Code.Server.Features.Players
{
    /// <summary>
    /// Заглушка хранилища внешности: сохранения нет никогда.
    /// </summary>
    /// <remarks>
    /// Не забыта и не недоделана — так задумано до вехи M10. Игрок каждый раз получает
    /// внешность по умолчанию из каталога, а смена внешности живёт до конца сессии.
    /// </remarks>
    public sealed class EmptyAppearanceStorage : IAppearanceStorage
    {
        public bool TryLoad(int clientId, out AppearanceSet appearance)
        {
            appearance = default(AppearanceSet);

            return false;
        }

        public void Save(int clientId, AppearanceSet appearance)
        {
        }
    }
}
