using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Кривые процедурных поз: дуга между двумя точками и разгон во времени. Общие у удара и лука.</summary>
    public static class MotionCurve
    {
        private const float HALF = 0.5f;
        private const float EVEN_EASE = 1f;
        private const float EVEN_EASE_TOLERANCE = 1e-3f;

        /// <summary>Дуга из точки в точку со смещением контрольной точки от прямой.</summary>
        /// <remarks>Квадратичная кривая Безье: одной контрольной точки хватает — рез это дуга, а не змейка.</remarks>
        public static float3 Arc(float3 from, float3 to, float3 bow, float t)
        {
            float3 middle = (from + to) * HALF + bow;
            float inverse = 1f - t;

            return inverse * inverse * from + 2f * inverse * t * middle + t * t * to;
        }

        /// <summary>Доля движения по доле времени: больше единицы — разгон, меньше — торможение.</summary>
        public static float Eased(float t, float ease)
        {
            bool isEven = math.abs(ease - EVEN_EASE) < EVEN_EASE_TOLERANCE;

            return isEven ? t : math.pow(t, ease);
        }
    }
}
