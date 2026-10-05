using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Camera
{
    /// <summary>Боец под перекрестием таким, каким его видит игрок: номер и коробка его формы попадания.</summary>
    public readonly struct VisibleCharacter
    {
        public readonly uint NetworkId;
        public readonly float3 Minimum;
        public readonly float3 Maximum;

        public VisibleCharacter(uint networkId, float3 minimum, float3 maximum)
        {
            NetworkId = networkId;
            Minimum = minimum;
            Maximum = maximum;
        }
    }
}
