namespace _Project.Code.Client.Features.Input
{
    public interface ICameraLook
    {
        float Yaw { get; }

        float Pitch { get; }

        float ConsumeZoomDelta();
    }
}
