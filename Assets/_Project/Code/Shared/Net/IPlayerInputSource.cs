namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Откуда мост берёт намерение владельца на конкретный тик.
    /// </summary>
    /// <remarks>
    /// Интерфейс живёт в сетевом слое, а не рядом с чтением клавиатуры, потому что
    /// <c>Shared</c> не видит <c>Client</c> (инвариант 6), а мост обязан уметь спросить ввод
    /// сам. Кто именно за ним стоит — клавиатура, геймпад или запись для теста, — мосту
    /// знать незачем.
    /// </remarks>
    public interface IPlayerInputSource
    {
        InputCommand ReadCommand(uint tick);
    }
}
