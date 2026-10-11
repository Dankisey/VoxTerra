namespace _Project.Code.Shared.EntitasCore
{
    public interface ISimulationClock
    {
        /// <summary>Тик в общей для сервера и клиентов оси, а не локальный счётчик машины.</summary>
        uint Tick { get; }

        /// <summary>Доля пути от последнего тика к следующему, 0..1 — для интерполяции отображения.</summary>
        float Alpha { get; }
    }
}
