using _Project.Code.Shared.Characters;
using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    /// <remarks>
    /// Сообщение, а не RPC на мосте: проверке нужен каталог, а в объекты FishNet контейнер
    /// не внедряет. Обработчик сообщения — обычный сервис с каталогом в конструкторе.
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
