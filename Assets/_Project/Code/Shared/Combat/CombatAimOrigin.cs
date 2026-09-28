using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Точка, из которой выходит луч прицела: фактическая камера игрока из команды ввода.</summary>
    /// <remarks>
    /// Формулой её не посчитать — на переходе в боевой режим формула даёт конечную позу, а игрок
    /// смотрит через ту, что на экране. Клиенту не доверяют: точка обрезается по расстоянию от глаз.
    /// Пустая точка — «камеры ещё нет» (до первого кадра, выделенный сервер, достроенный тик):
    /// тогда прицел выходит из глаз персонажа.
    /// </remarks>
    public static class CombatAimOrigin
    {
        /// <remarks>
        /// Свободная камера отъезжает на 12 м (<c>CameraSettings.FreeMaxDistance</c>), здесь тот же предел
        /// с запасом. Это граница доверия к клиенту, а не число для подбора, поэтому константа.
        /// </remarks>
        private const float MAX_DISTANCE = 16f;

        private const float MIN_DISTANCE = 0.0001f;

        /// <summary>Откуда смотрит прицел этого игрока в этом тике.</summary>
        public static float3 Of(float3 feet, CombatAimParams aim, InputCommand input)
        {
            float3 eye = EyeOf(feet, input.Yaw, aim);
            bool hasNoCamera = math.lengthsq(input.CameraPosition) <= MIN_DISTANCE;

            if (hasNoCamera)
                return eye;

            float3 offset = input.CameraPosition - eye;
            float distance = math.length(offset);
            bool isCameraInEye = distance <= MIN_DISTANCE;

            if (isCameraInEye)
                return eye;

            bool isWithinTrust = distance <= MAX_DISTANCE;

            return isWithinTrust ? input.CameraPosition : eye + offset / distance * MAX_DISTANCE;
        }

        /// <summary>Глаза персонажа: точка, вокруг которой вращается боевая камера, повёрнутая с курсом взгляда.</summary>
        /// <remarks>Одна точка на всех — прицел без камеры, центр камеры и обзор объёмных способностей.</remarks>
        public static float3 EyeOf(float3 feet, float yaw, CombatAimParams aim)
        {
            float3 offset = aim.PivotOffset;

            return feet + math.mul(quaternion.RotateY(yaw), offset);
        }
    }
}
