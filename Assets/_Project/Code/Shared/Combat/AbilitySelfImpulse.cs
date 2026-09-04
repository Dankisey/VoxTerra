using System;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Толчок, который способность даёт самому исполнителю.</summary>
    /// <remarks>
    /// <b>Своё движение способности задано полем definition, а не эффектом в списке, и это
    /// сделано ради предсказания.</b> Эффекты выпускает серверный конвейер, и до владельца
    /// толчок доезжает вместе с reconcile — то есть спустя ping. Всё это время клиент стоит
    /// на месте, а потом его переносит: снаружи это читается телепортом, а не прыжком.
    /// Импульс, посчитанный шагом владельца, отрабатывается в тот же тик и на сервере,
    /// и у клиента, и переигрывается при откате сам собой.
    ///
    /// Толчок в чужую сторону остаётся обычным эффектом (<see cref="KnockbackCombatEffectData"/>):
    /// цели предсказывать нечего, у неё авторитет один — сервер.
    /// </remarks>
    [Serializable]
    public sealed class AbilitySelfImpulse
    {
        [Tooltip("Push given to the caster itself, in meters per second. Zero means the ability does not move the caster.")]
        [Min(0f)] [SerializeField] private float _speed;

        [Tooltip("How much of the push goes upward, relative to its horizontal part. A leap needs about half, a back dash much less.")]
        [Range(0f, 2f)] [SerializeField] private float _liftShare;

        [Tooltip("Push the caster away from where they aim instead of towards it. This is what turns a leap into a back dash.")]
        [SerializeField] private bool _awayFromAim;

        public AbilitySelfImpulse()
        {
        }

        public AbilitySelfImpulse(float speed, float liftShare = 0f, bool awayFromAim = false)
        {
            _speed = speed;
            _liftShare = liftShare;
            _awayFromAim = awayFromAim;
        }

        /// <summary>Сила толчка в метрах за секунду. Ноль означает «способность никого не двигает».</summary>
        public float Speed => _speed;

        /// <summary>Доля силы, уходящая вверх.</summary>
        public float LiftShare => _liftShare;

        /// <summary>Толкает ли способность назад от прицела.</summary>
        public bool AwayFromAim => _awayFromAim;

        /// <summary>
        /// Вектор толчка для взгляда с этим курсом и наклоном.
        /// </summary>
        /// <remarks>
        /// Горизонталь берётся из прицела, а вертикаль — из числа: иначе высота прыжка
        /// зависела бы от того, куда смотрит игрок, и отскок с задранной камерой уносил бы
        /// его в потолок.
        /// </remarks>
        public float3 Of(float yaw, float pitch)
        {
            float3 aim = BowMath.AimDirection(yaw, pitch);
            float3 horizontal = new float3(aim.x, 0f, aim.z);
            float length = math.length(horizontal);

            if (length > math.EPSILON)
                horizontal /= length;
            else
                horizontal = new float3(0f, 0f, 1f);

            if (_awayFromAim)
                horizontal = -horizontal;

            return horizontal * _speed + new float3(0f, _speed * _liftShare, 0f);
        }
    }
}
