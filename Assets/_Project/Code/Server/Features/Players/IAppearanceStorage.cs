using _Project.Code.Shared.Characters;

namespace _Project.Code.Server.Features.Players
{
    /// <remarks>
    /// Настоящая реализация придёт в M10 вместе с сейвами. Ключ временный: <c>ClientId</c>
    /// живёт до отключения, настоящим станет идентификатор аккаунта. Методы синхронные —
    /// иначе асинхронным пришлось бы делать весь путь спавна ради килобайтов.
    /// </remarks>
    public interface IAppearanceStorage
    {
        bool TryLoad(int clientId, out AppearanceSet appearance);

        void Save(int clientId, AppearanceSet appearance);
    }
}
