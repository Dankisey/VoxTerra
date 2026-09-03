using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>
    /// Числа движения, которые подбирают руками: тяжесть падения, отзывчивость разворота,
    /// длина подшага и доля расталкивания.
    /// </summary>
    /// <remarks>
    /// Здесь лежит только то, что имеет смысл крутить, глядя на игру. Эпсилоны и служебные
    /// пороги остались константами в <c>MovementConstants</c>: это детали алгоритма, менять
    /// их из инспектора не нужно и опасно.
    ///
    /// Настройки одни на всех персонажей. То, что различается между ними — скорость бега,
    /// сила прыжка, габариты, — лежит в компонентах сущности, а не здесь.
    ///
    /// Ассет читают и сервер, и клиент, и они обязаны читать одинаковые числа: с приходом
    /// предсказания клиент пересчитывает те же тики, что и сервер, и разные настройки дадут
    /// постоянную коррекцию. На результат генерации мира эти числа не влияют, поэтому по сети
    /// они не едут — в отличие от параметров рельефа.
    ///
    /// <b>Разворотов здесь два, и это не дубль.</b> Один поворачивает того, у кого нет
    /// взгляда, в сторону движения — так ходят мобы. Второй доворачивает корпус игрока
    /// к его взгляду и работает только пока игрок стоит: в движении корпус встаёт по взгляду
    /// мгновенно.
    /// </remarks>
    [CreateAssetMenu(fileName = "MovementSettings", menuName = "CubePG/Movement Settings")]
    public sealed class MovementSettings : ScriptableObject
    {
        [Header("Falling")]
        [Tooltip("Downward acceleration in meters per second squared. Much stronger than real gravity on purpose: a heavy fall makes the jump feel responsive.")]
        [SerializeField] private float _gravity = -25f;

        [Tooltip("Fastest the character may fall, in meters per second. Negative. Without a limit a long fall moves the character more than one block per tick and it drops through the ground.")]
        [SerializeField] private float _maxFallSpeed = -50f;

        [Header("Turning toward movement (monsters)")]
        [Tooltip("How much of the remaining angle is turned away per second by anything that has no look direction and simply faces where it moves. A rate, not degrees: higher turns faster.")]
        [SerializeField, Min(0f)] private float _turnToMovementRate = 20f;

        [Header("Turning toward the look (players standing still)")]
        [Tooltip("How far the look may drift away from the body, in degrees, before the body starts following it. Without a dead zone the body twitches with the mouse and the character shuffles in place.")]
        [SerializeField, Range(0f, 90f)] private float _standingTurnDeadZoneDegrees = 45f;

        [Tooltip("Largest angle the body may turn in one tick, in degrees. Per tick and not per second, because simulation time is counted in ticks.")]
        [SerializeField, Range(1f, 90f)] private float _standingMaxTurnDegreesPerTick = 12f;

        [Tooltip("Once the body falls more than half a turn behind the look, it closes this share of the gap per tick instead of using the limit above. Without it a three turn mouse flick would take three seconds to catch up.")]
        [SerializeField, Range(0f, 1f)] private float _standingTurnCatchUpShare = 0.25f;

        [Header("Knockback")]
        [Tooltip("Share of an external push that survives into the next tick. Ordinary input rewrites horizontal speed every tick, so a push that lasts a single tick moves nobody.")]
        [SerializeField, Range(0f, 1f)] private float _knockbackKeptPerTick = 0.75f;

        [Header("Collisions")]
        [Tooltip("Longest single step of movement, in meters. Must stay below one block, otherwise fast movement skips a whole block and the character falls through the floor.")]
        [SerializeField, Min(0.05f)] private float _maxSubstepDistance = 0.9f;

        [Tooltip("Share of an overlap each of the two characters resolves. Half means an even split: move only one and a player can push the other through a wall.")]
        [SerializeField, Range(0f, 1f)] private float _overlapPushShare = 0.5f;

        /// <summary>Ускорение свободного падения. Заметно больше земного — так прыжок ощущается отзывчивее.</summary>
        public float Gravity => _gravity;

        /// <summary>Предел скорости падения: без него после долгого падения персонаж проскакивает сквозь землю за один тик.</summary>
        public float MaxFallSpeed => _maxFallSpeed;

        /// <summary>
        /// Доля разницы углов, отрабатываемая за секунду при развороте в сторону движения.
        /// Так поворачиваются те, у кого нет взгляда, — мобы.
        /// </summary>
        public float TurnToMovementRate => _turnToMovementRate;

        /// <summary>
        /// Насколько взгляд может уйти в сторону от корпуса, прежде чем корпус начнёт
        /// доворачиваться. Работает только пока персонаж стоит.
        /// </summary>
        /// <remarks>
        /// Без мёртвой зоны корпус подкручивается от дрожания мыши, и персонаж семенит
        /// на месте: шагателю приходится догонять уезжающие дома стоп.
        /// </remarks>
        public float StandingTurnDeadZoneDegrees => _standingTurnDeadZoneDegrees;

        /// <summary>
        /// Предел доворота корпуса за один тик, в градусах.
        /// </summary>
        /// <remarks>
        /// Градусы за тик, а не за секунду: время в симуляции измеряется тиками, и при
        /// переигрывании предсказания счёт в секундах накапливал бы дрейф.
        /// </remarks>
        public float StandingMaxTurnDegreesPerTick => _standingMaxTurnDegreesPerTick;

        /// <summary>
        /// Какую долю отставания корпус отрабатывает за тик, когда отстал больше полуоборота.
        /// </summary>
        /// <remarks>
        /// Нужно затем, что мышь можно крутить быстрее, чем корпус успевает поворачиваться,
        /// и отставание накапливается. Без догона рывок на три оборота заставил бы корпус
        /// доворачиваться три секунды после того, как игрок остановился. Доля, а не число
        /// тиков: доля не требует помнить, сколько тиков уже прошло, а состояния у разворота
        /// нет намеренно. Обычный предел за тик при этом не отменяется — догон включается
        /// только за полуоборотом и только пока он быстрее предела.
        /// </remarks>
        public float StandingTurnCatchUpShare => _standingTurnCatchUpShare;

        /// <summary>
        /// Какая доля внешнего толчка доживает до следующего тика.
        /// </summary>
        /// <remarks>
        /// Толчок не может быть однотиковым: обычный ввод каждый тик заново задаёт
        /// горизонтальную скорость, и отброс на один тик — это сдвиг в пару сантиметров,
        /// которого никто не заметит. Доля за тик, а не время в секундах: при переигрывании
        /// предсказания счёт в секундах накапливал бы дрейф.
        /// </remarks>
        public float KnockbackKeptPerTick => _knockbackKeptPerTick;

        /// <summary>
        /// Наибольшая длина одного подшага перемещения. Меньше блока: иначе движение
        /// перескакивает через блок целиком, и персонаж, падающий с горы, уходит сквозь пол.
        /// </summary>
        public float MaxSubstepDistance => _maxSubstepDistance;

        /// <summary>
        /// Доля перекрытия, которую отрабатывает каждый из двух персонажей. Половина означает
        /// «поровну»: если двигать только одного, игрок сможет протолкнуть другого сквозь стену.
        /// </summary>
        public float OverlapPushShare => _overlapPushShare;
    }
}
