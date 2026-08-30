using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Рисует положение персонажа между тиками там, где его никто не интерполирует.
    /// </summary>
    /// <remarks>
    /// <b>Это единственный собственный интерполятор в проекте, и включается он ровно
    /// в одной дырке.</b> Обычно за плавность отвечает FishNet: свой персонаж сглаживается
    /// смузером предсказания на графическом объекте, чужой на клиенте — интерполяцией
    /// <c>NetworkTransform</c>. Но на хосте чужой персонаж не попадает ни туда, ни туда:
    /// <c>NetworkTransform</c> на сервере ничего не интерполирует (он оттуда читает),
    /// а смузер FishNet для предсказываемого объекта без state forwarding отказывается
    /// работать у всех, кроме его контроллера — <c>TransformTickSmoother.CanSmooth</c>.
    /// В итоге трансформ чужого игрока на хосте менялся ступеньками 30 раз в секунду.
    ///
    /// Отображению этого мало: <see cref="FootPlacement"/> выводит скорость тела из разницы
    /// позиций за кадр, и на ступеньках она скакала между нулём и двадцатью метрами
    /// в секунду — шагатель то останавливал походку, то запускал заново, и ноги дёргались.
    ///
    /// Положение отстаёт ровно на один тик — как и сглаживание владельца у FishNet. Иначе
    /// пришлось бы экстраполировать, а это уже гадание о чужом вводе.
    ///
    /// Класс чистый: ни трансформов, ни сцены. Поэтому проверяется тестами.
    /// </remarks>
    public sealed class RigSmoothing
    {
        /// <summary>Дальше этого скачка положение не интерполируется, а ставится сразу.</summary>
        /// <remarks>
        /// Респавн и телепорт — не движение, и растягивать их на тик значит показать,
        /// как персонаж летит через полкарты. Число то же, что стоит телепортом
        /// в настройках предсказания префаба.
        /// </remarks>
        private const float TELEPORT_DISTANCE = 3f;

        private float3 _previousPosition;
        private quaternion _previousRotation;
        private float3 _currentPosition;
        private quaternion _currentRotation;
        private uint _sampledTick;
        private bool _hasSample;

        /// <summary>Есть ли что рисовать: до первого снимка интерполировать нечего.</summary>
        public bool HasSample => _hasSample;

        /// <summary>Запоминает положение корня на новом тике. В пределах тика ничего не делает.</summary>
        public void Sample(uint tick, float3 position, quaternion rotation)
        {
            if (_hasSample && tick == _sampledTick)
                return;

            _previousPosition = _hasSample ? _currentPosition : position;
            _previousRotation = _hasSample ? _currentRotation : rotation;
            _currentPosition = position;
            _currentRotation = rotation;
            _sampledTick = tick;
            _hasSample = true;

            if (math.distance(_previousPosition, _currentPosition) <= TELEPORT_DISTANCE)
                return;

            _previousPosition = _currentPosition;
            _previousRotation = _currentRotation;
        }

        /// <summary>Положение на долю <paramref name="alpha"/> внутри текущего тика.</summary>
        public float3 PositionAt(float alpha)
        {
            return math.lerp(_previousPosition, _currentPosition, math.saturate(alpha));
        }

        /// <summary>Поворот на ту же долю тика.</summary>
        public quaternion RotationAt(float alpha)
        {
            return math.slerp(_previousRotation, _currentRotation, math.saturate(alpha));
        }

        /// <summary>Забывает историю: следующий снимок начнёт с места, а не от старого.</summary>
        public void Reset()
        {
            _hasSample = false;
        }
    }
}
