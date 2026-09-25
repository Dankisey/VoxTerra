using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Точка, из которой выходит луч прицела.</summary>
    /// <remarks>
    /// <b>Это фактическое положение камеры игрока, присланное в команде ввода.</b> Считать
    /// его по формуле боевой камеры нельзя: пока камера летит от свободной позы к заплечной,
    /// формула даёт конечную позу, а игрок смотрит через ту камеру, что на экране, — и всё,
    /// что летит «в перекрестие», уходит мимо него. Решение пользователя от 2026-09-25.
    ///
    /// <b>Клиенту при этом не доверяют.</b> Присланная точка обрезается по расстоянию до
    /// персонажа: камера, отправленная за угол или на другой конец карты, стреляла бы из-за
    /// стены. Предел взят с запасом на самую дальнюю законную камеру — свободную, отъехавшую
    /// колесом, — поэтому выигрыш от вранья не больше того, что даёт честный отъезд.
    ///
    /// Пустая точка означает «камеры ещё нет»: так приходит команда до первого кадра камеры,
    /// команда выделенного сервера и достроенная команда пропущенного тика. Тогда прицел
    /// выходит из глаз персонажа — это хуже, но честнее, чем стрелять из начала координат мира.
    /// </remarks>
    public static class CombatAimOrigin
    {
        /// <summary>
        /// Дальше этого камера от точки вращения быть не может.
        /// </summary>
        /// <remarks>
        /// Свободная камера отъезжает на двенадцать метров (<c>CameraSettings.FreeMaxDistance</c>),
        /// и число здесь — тот же предел с запасом. Оно живёт константой, а не настройкой:
        /// это граница доверия к клиенту, а не то, что подбирают глазами.
        /// </remarks>
        private const float MAX_DISTANCE = 16f;

        private const float MIN_DISTANCE = 0.0001f;

        /// <summary>Откуда смотрит прицел этого игрока в этом тике.</summary>
        public static float3 Of(float3 feet, CombatAimParams aim, InputCommand input)
        {
            float3 eye = feet + math.mul(quaternion.RotateY(input.Yaw), (float3)aim.PivotOffset);

            if (math.lengthsq(input.CameraPosition) <= MIN_DISTANCE)
                return eye;

            float3 offset = input.CameraPosition - eye;
            float distance = math.length(offset);

            if (distance <= MIN_DISTANCE)
                return eye;

            return distance <= MAX_DISTANCE ? input.CameraPosition : eye + offset / distance * MAX_DISTANCE;
        }
    }
}
