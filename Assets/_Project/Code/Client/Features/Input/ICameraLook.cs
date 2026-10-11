namespace _Project.Code.Client.Features.Input
{
    /// <remarks>
    /// Отдельно от <see cref="IInputSource"/>: наклон и приближение нужны только камере,
    /// и сервер про них знать не должен.
    /// </remarks>
    public interface ICameraLook
    {
        /// <summary>Радианы.</summary>
        float Yaw { get; }

        /// <summary>Радианы, положительный — взгляд вниз.</summary>
        float Pitch { get; }

        float ConsumeZoomDelta();
    }
}
