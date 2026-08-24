using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>
    /// Источник команд ввода для локального игрока.
    /// </summary>
    /// <remarks>
    /// Интерфейс отделяет устройство от симуляции: за ним стоит клавиатура, позже встанет
    /// геймпад, а в автотестах — заранее записанная последовательность команд. Симуляция
    /// в любом случае видит только InputCommand и про устройство не знает.
    ///
    /// Наследуется от <see cref="IPlayerInputSource"/>, потому что за командой в итоге
    /// приходит мост из <c>Shared</c>, а он клиентских типов не видит.
    /// </remarks>
    public interface IInputSource : IPlayerInputSource
    {
    }
}
