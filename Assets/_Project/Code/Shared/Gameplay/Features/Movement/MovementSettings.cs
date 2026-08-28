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
    /// </remarks>
    [CreateAssetMenu(fileName = "MovementSettings", menuName = "CubePG/Movement Settings")]
    public sealed class MovementSettings : ScriptableObject
    {
        [Header("Падение")]
        [SerializeField] private float _gravity = -25f;
        [SerializeField] private float _terminalFallSpeed = -50f;

        [Header("Разворот")]
        [SerializeField, Min(0f)] private float _turnResponsiveness = 20f;
        [SerializeField, Range(0f, 90f)] private float _turnDeadZoneDegrees = 45f;
        [SerializeField, Range(1f, 90f)] private float _maxTurnDegreesPerTick = 12f;
        [SerializeField, Range(0f, 1f)] private float _turnCatchUpShare = 0.25f;

        [Header("Внешние толчки")]
        [SerializeField, Range(0f, 1f)] private float _impulseDampingPerTick = 0.75f;

        [Header("Столкновения")]
        [SerializeField, Min(0.05f)] private float _maxSubstep = 0.9f;
        [SerializeField, Range(0f, 1f)] private float _overlapShare = 0.5f;

        /// <summary>Ускорение свободного падения. Заметно больше земного — так прыжок ощущается отзывчивее.</summary>
        public float Gravity => _gravity;

        /// <summary>Предел скорости падения: без него после долгого падения персонаж проскакивает сквозь землю за один тик.</summary>
        public float TerminalFallSpeed => _terminalFallSpeed;

        /// <summary>
        /// Доля разницы углов, отрабатываемая за тик при развороте в сторону движения.
        /// Так поворачиваются те, у кого нет взгляда, — мобы.
        /// </summary>
        public float TurnResponsiveness => _turnResponsiveness;

        /// <summary>
        /// Насколько взгляд может уйти в сторону от корпуса, прежде чем корпус начнёт
        /// доворачиваться.
        /// </summary>
        /// <remarks>
        /// Без мёртвой зоны корпус подкручивается от дрожания мыши, и персонаж семенит
        /// на месте: шагателю приходится догонять уезжающие дома стоп.
        /// </remarks>
        public float TurnDeadZoneDegrees => _turnDeadZoneDegrees;

        /// <summary>
        /// Предел доворота корпуса за один тик, в градусах.
        /// </summary>
        /// <remarks>
        /// Градусы за тик, а не за секунду: время в симуляции измеряется тиками, и при
        /// переигрывании предсказания счёт в секундах накапливал бы дрейф.
        /// </remarks>
        public float MaxTurnDegreesPerTick => _maxTurnDegreesPerTick;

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
        public float TurnCatchUpShare => _turnCatchUpShare;

        /// <summary>
        /// Какая доля внешнего толчка доживает до следующего тика.
        /// </summary>
        /// <remarks>
        /// Толчок не может быть однотиковым: обычный ввод каждый тик заново задаёт
        /// горизонтальную скорость, и отброс на один тик — это сдвиг в пару сантиметров,
        /// которого никто не заметит. Доля за тик, а не время в секундах: при переигрывании
        /// предсказания счёт в секундах накапливал бы дрейф.
        /// </remarks>
        public float ImpulseDampingPerTick => _impulseDampingPerTick;

        /// <summary>
        /// Наибольшая длина одного подшага перемещения. Меньше блока: иначе движение
        /// перескакивает через блок целиком, и персонаж, падающий с горы, уходит сквозь пол.
        /// </summary>
        public float MaxSubstep => _maxSubstep;

        /// <summary>
        /// Доля перекрытия, которую отрабатывает каждый из двух персонажей. Половина означает
        /// «поровну»: если двигать только одного, игрок сможет протолкнуть другого сквозь стену.
        /// </summary>
        public float OverlapShare => _overlapShare;
    }
}
