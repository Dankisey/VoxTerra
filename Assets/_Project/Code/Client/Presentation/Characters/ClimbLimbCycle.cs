using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Где по высоте конечность лазающего относительно тела: стоит на опоре и быстро тянется к следующей.</summary>
    /// <remarks>
    /// Шаг от пути, а не от времени: висящий на месте не перебирает руками. Пока конечность стоит,
    /// она опускается относительно тела ровно на пройденный путь, то есть неподвижна на стене; затем
    /// за остаток цикла плавно уходит вверх к следующей опоре.
    /// </remarks>
    public static class ClimbLimbCycle
    {
        private const float HALF = 0.5f;

        /// <param name="pathMeters">Путь по стене с начала лазания.</param>
        /// <param name="phaseShift">Сдвиг цикла этой конечности в долях: противоположные конечности сдвинуты на половину.</param>
        /// <param name="stride">Путь одного цикла, в метрах.</param>
        /// <param name="plantShare">Доля цикла, в которой конечность стоит на опоре.</param>
        public static float HeightOffset(float pathMeters, float phaseShift, float stride, float plantShare)
        {
            float phase = pathMeters / stride + phaseShift;
            float share = phase - math.floor(phase);
            float plantedTravel = stride * plantShare;

            if (share < plantShare)
                return plantedTravel * (HALF - share / plantShare);

            float reach = (share - plantShare) / (1f - plantShare);

            return plantedTravel * (math.smoothstep(0f, 1f, reach) - HALF);
        }
    }
}
