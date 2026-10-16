namespace _Project.Code.Shared.Net.Input
{
    public interface IPlayerInputSource
    {
        InputCommand ReadCommand(uint tick);
    }
}
