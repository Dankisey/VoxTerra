using _Project.Code.Shared.Characters;
using FishNet.Broadcast;

namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Запрос игрока «хочу вот такую внешность». Едет от клиента серверу.
    /// </summary>
    /// <remarks>
    /// Это <b>намерение, а не результат</b> (инвариант 10 в <c>CLAUDE.md</c>): сервер проверяет
    /// набор по каталогу и применяет его сам, а клиент узнаёт о результате из синхронизируемого
    /// поля моста — тем же путём, каким узнают о нём все остальные. Своей внешности клиент
    /// не ставит никогда, иначе она разъедется с тем, что видят другие.
    ///
    /// Сообщение, а не RPC на мосте: проверка требует каталога, а объекты, созданные FishNet,
    /// контейнер не обрабатывает, и <c>[Inject]</c> в них молча не срабатывает. Обработчик
    /// сообщения — обычный сервис, и каталог ему приходит конструктором.
    ///
    /// Канал общий, а не отладочный: им же будет пользоваться экран редактора персонажа,
    /// а результат ляжет в сейв.
    /// </remarks>
    public readonly struct AppearanceRequestMessage : IBroadcast
    {
        public readonly AppearanceSet Appearance;

        public AppearanceRequestMessage(AppearanceSet appearance)
        {
            Appearance = appearance;
        }
    }
}
