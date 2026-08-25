using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Числа процедурной анимации персонажа: постановка стоп, перенос, воздух.
    /// </summary>
    /// <remarks>
    /// Всё здесь подбирается глазами и только глазами: «нога дёргается на границе шага»
    /// или «персонаж семенит» — это не ошибка в коде, а несогласованные числа. Поэтому они
    /// в ассете, а не в константах.
    ///
    /// Настройки клиентские: анимация не входит в симуляцию, по сети не едет и на сервере
    /// не читается. Длительности заданы в тиках, потому что тик — единица времени проекта,
    /// но сам шагатель идёт по кадрам: он рисует, а не считает игру.
    /// </remarks>
    [CreateAssetMenu(fileName = "CharacterAnimationSettings", menuName = "CubePG/Character Animation Settings")]
    public sealed class CharacterAnimationSettings : ScriptableObject
    {
        [Header("Стойка")]
        [SerializeField, Min(0.05f)] private float _stanceHalfWidth = 0.2f;

        [Header("Шаг")]
        [SerializeField, Min(0.05f)] private float _stepThreshold = 0.35f;
        [SerializeField, Range(1, 30)] private int _swingTicks = 6;
        [SerializeField, Min(0f)] private float _swingArcHeight = 0.15f;
        [SerializeField, Range(0f, 2f)] private float _stepLeadShare = 1f;

        [Header("Поиск опоры")]
        [SerializeField, Min(0.1f)] private float _groundProbeUp = 1.2f;
        [SerializeField, Min(0.1f)] private float _groundProbeDown = 1.2f;

        [Header("Воздух и сброс")]
        [SerializeField, Min(0f)] private float _airTuck = 0.12f;
        [SerializeField, Min(0.1f)] private float _teleportThreshold = 1f;

        /// <summary>
        ///Половина ширины стойки: насколько стопы разведены в стороны от центра тела.
        /// </summary>
        /// <remarks>
        /// Число независимое, а не взятое из арматуры, и связано с порогом шага: поворот
        /// на месте обязан вызывать перешаг, а он сдвигает дом стопы ровно на две полуширины.
        /// Значит <c>2 × полуширина</c> должно быть больше порога, иначе после разворота
        /// на месте персонаж останется с перекрещенными ногами.
        /// </remarks>
        public float StanceHalfWidth => _stanceHalfWidth;

        /// <summary>
        /// Насколько стопа должна отойти от своего «дома», чтобы начался перенос.
        /// </summary>
        /// <remarks>
        /// Единственный триггер шага на все случаи: ходьбу вперёд, ходьбу боком, поворот
        /// на месте и скачок после коррекции предсказания. Слишком маленький порог — нога
        /// уходит в перенос сразу после постановки и дёргается; слишком большой — персонаж
        /// уезжает от собственных стоп.
        /// </remarks>
        public float StepThreshold => _stepThreshold;

        /// <summary>Длительность переноса стопы в тиках.</summary>
        public int SwingTicks => _swingTicks;

        /// <summary>Высота дуги, по которой стопа переносится.</summary>
        public float SwingArcHeight => _swingArcHeight;

        /// <summary>
        /// Насколько далеко вперёд по скорости ставится цель переноса, в долях пути,
        /// который тело пройдёт за перенос.
        /// </summary>
        /// <remarks>
        /// Единица означает «ставим стопу туда, где дом окажется к концу переноса» — при
        /// ней стопа приземляется ровно под тело и не подтягивается после постановки.
        /// Меньше единицы даёт семенящий шаг, больше — размашистый.
        /// </remarks>
        public float StepLeadShare => _stepLeadShare;

        /// <summary>Насколько выше точки поиска смотрит щуп опоры.</summary>
        public float GroundProbeUp => _groundProbeUp;

        /// <summary>Насколько ниже точки поиска смотрит щуп опоры.</summary>
        public float GroundProbeDown => _groundProbeDown;

        /// <summary>На сколько стопы поджимаются к телу, когда опоры под ними нет.</summary>
        public float AirTuck => _airTuck;

        /// <summary>
        /// Смещение корня за кадр, после которого постановка сбрасывается целиком.
        /// </summary>
        /// <remarks>
        /// Телепорт, респавн и коррекция предсказания выглядят для отображения одинаково:
        /// тело оказалось не там, где было. Без сброса стопы останутся стоять в старой точке
        /// и растянутся за телом.
        /// </remarks>
        public float TeleportThreshold => _teleportThreshold;
    }
}
