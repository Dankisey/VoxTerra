using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Где по высоте конечность лазающего относительно тела и как тело тянется за руками.</summary>
    /// <remarks>
    /// Шаг от пути, а не от времени: висящий на месте не перебирает руками. Пока конечность стоит,
    /// она опускается относительно тела ровно на пройденный путь, то есть неподвижна на стене; затем
    /// за остаток цикла быстро уходит вверх к следующей опоре. Тело между перехватами идёт рывком:
    /// отстаёт, пока рука тянется, и обгоняет ровный ход, когда она взялась.
    /// </remarks>
    public static class ClimbLimbCycle
    {
        private const float HALF = 0.5f;
        private const float HALF_CYCLES_PER_CYCLE = 2f;

        /// <summary>Наибольшее отклонение smoothstep(s) − s от нуля: им рывок приводится к заданной высоте.</summary>
        private const float SURGE_PEAK = 0.0962f;

        /// <param name="pathMeters">Путь по стене с начала лазания.</param>
        /// <param name="phaseShift">Сдвиг цикла этой конечности в долях: противоположные конечности сдвинуты на половину.</param>
        /// <param name="stride">Путь одного цикла, в метрах.</param>
        /// <param name="plantShare">Доля цикла, в которой конечность стоит на опоре.</param>
        public static float HeightOffset(float pathMeters, float phaseShift, float stride, float plantShare)
        {
            float share = CycleShare(pathMeters, phaseShift, stride);
            float plantedTravel = stride * plantShare;

            if (share < plantShare)
                return plantedTravel * (HALF - share / plantShare);

            float reach = (share - plantShare) / (1f - plantShare);

            return plantedTravel * (math.smoothstep(0f, 1f, reach) - HALF);
        }

        /// <summary>Стоит ли конечность на опоре, а не тянется к следующей.</summary>
        public static bool IsPlanted(float pathMeters, float phaseShift, float stride, float plantShare)
        {
            return CycleShare(pathMeters, phaseShift, stride) < plantShare;
        }

        /// <summary>Какая доля перехвата пройдена: 0 — конечность только оторвалась, 1 — берётся за новую опору.</summary>
        public static float SwingShare(float pathMeters, float phaseShift, float stride, float plantShare)
        {
            float share = CycleShare(pathMeters, phaseShift, stride);

            return math.saturate((share - plantShare) / (1f - plantShare));
        }

        /// <summary>Насколько тело отстаёт от ровного подъёма (минус) или обгоняет его (плюс), в метрах.</summary>
        /// <remarks>
        /// Каждая рука тянется раз за цикл, поэтому рывков два на цикл. Полуцикл начинается с броска
        /// руки: тело в нём сначала отстаёт, потом подтягивается за взявшейся рукой.
        /// </remarks>
        public static float SurgeOffset(float pathMeters, float stride, float plantShare, float surgeHeight)
        {
            float halfCycle = HALF_CYCLES_PER_CYCLE * (pathMeters / stride - plantShare);
            float share = halfCycle - math.floor(halfCycle);
            float lead = math.smoothstep(0f, 1f, share) - share;

            return surgeHeight * lead / SURGE_PEAK;
        }

        private static float CycleShare(float pathMeters, float phaseShift, float stride)
        {
            float phase = pathMeters / stride + phaseShift;

            return phase - math.floor(phase);
        }
    }
}
