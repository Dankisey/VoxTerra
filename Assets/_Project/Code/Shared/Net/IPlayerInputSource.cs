namespace _Project.Code.Shared.Net
{
    public interface IPlayerInputSource
    {
        InputCommand ReadCommand(uint tick);
    }
}
