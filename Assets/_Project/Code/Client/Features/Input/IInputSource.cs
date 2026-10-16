using _Project.Code.Shared.Net.Input;

namespace _Project.Code.Client.Features.Input
{
    /// <remarks>
    /// Свой интерфейс поверх <see cref="IPlayerInputSource"/> нужен клиентской стороне,
    /// а наследование — мосту из <c>Shared</c>, который клиентских типов не видит.
    /// </remarks>
    public interface IInputSource : IPlayerInputSource
    {
    }
}
