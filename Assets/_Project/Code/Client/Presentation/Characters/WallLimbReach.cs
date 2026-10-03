using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Точка на стене, до которой конечность дотягивается: при нехватке длины укорачивается ход по стене, а не отрыв от неё.</summary>
    /// <remarks>
    /// Обычное ограничение тянет точку к суставу, и кисть, не достающая до цели выше головы, отлипала
    /// от стены. Здесь точка остаётся в плоскости стены: сфера досягаемости режет плоскость по кругу,
    /// и цель прижимается к нему. Если сустав дальше от стены, чем длина конечности, остаётся обычное
    /// ограничение — до стены не достать вовсе.
    /// </remarks>
    public static class WallLimbReach
    {
        /// <param name="target">Желаемая точка на стене.</param>
        /// <param name="joint">Плечо или таз.</param>
        /// <param name="toWall">Единичный вектор к стене: нормаль её плоскости, обращённая от тела.</param>
        public static float3 OnWallWithinReach(float3 target, float3 joint, float reach, float3 toWall)
        {
            float3 offset = target - joint;

            if (math.lengthsq(offset) <= reach * reach)
                return target;

            float depth = math.dot(offset, toWall);

            // Сустав дальше от плоскости цели, чем длина конечности, — с любой стороны: так бывает, когда
            // тело при подтягивании ушло вперёд за кисти на краю. Корень ниже был бы из отрицательного числа.
            if (math.abs(depth) >= reach)
                return FootStepper.WithinJointReach(target, joint, reach);

            float3 alongWall = offset - toWall * depth;
            float alongLength = math.length(alongWall);
            float allowed = math.sqrt(reach * reach - depth * depth);

            if (alongLength <= math.EPSILON)
                return target;

            return joint + toWall * depth + alongWall * (allowed / alongLength);
        }
    }
}
