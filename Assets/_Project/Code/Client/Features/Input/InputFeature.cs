using _Project.Code.Client.Features.Input.Systems;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>
    /// Клиентская половина ввода: превратить устройство в команду на тик и запомнить её.
    /// </summary>
    /// <remarks>
    /// Живёт в сборке Client, потому что на сервере клавиатуры нет. Вторая половина ввода —
    /// применение команды к симуляции — лежит в Shared, в фиче движения: её выполняют
    /// и сервер, и клиент при переигрывании.
    ///
    /// В раннере регистрируется до фич симуляции: команда должна попасть в компонент
    /// раньше, чем движение начнёт её читать.
    /// </remarks>
    public sealed class InputFeature : Feature
    {
        public InputFeature(SystemsFactory systems) : base(nameof(InputFeature))
        {
            Add(systems.Get<ReadLocalInputSystem>());
            Add(systems.Get<RecordInputHistorySystem>());
        }
    }
}
