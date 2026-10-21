namespace _Project.Code.Shared.EntitasCore
{
    public interface ISimulationClock
    {
        uint Tick { get; }

        float Alpha { get; }
    }
}
