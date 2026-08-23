using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation
{
    /// <summary>
    /// Отображение одной сущности: хранит два последних состояния симуляции
    /// и рисует промежуточное между ними.
    /// </summary>
    /// <remarks>
    /// Интерполяция здесь не украшение. Симуляция идёт 30 Гц, кадров — 60 и больше;
    /// если ставить позицию из компонента напрямую, движение выглядит дёрганым, и это
    /// легко принять за просадку производительности. Оптимизировать в таком случае нечего,
    /// нужно именно интерполировать.
    ///
    /// Обратной ссылки на сущность у вью нет: соответствие держит EntityViewRegistry.
    /// Из-за этого симуляция остаётся вычислимой без Unity — на headless-сервере
    /// отображения не существует вовсе.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class EntityView : MonoBehaviour
    {
        private float3 _previousPosition;
        private float3 _currentPosition;
        private quaternion _previousRotation;
        private quaternion _currentRotation;

        /// <summary>
        /// Ставит оба состояния в одно значение. Нужно при появлении вью, иначе первый
        /// кадр интерполирует от нуля координат к месту спавна.
        /// </summary>
        public void Snap(float3 position, quaternion rotation)
        {
            _previousPosition = position;
            _currentPosition = position;
            _previousRotation = rotation;
            _currentRotation = rotation;

            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>Принимает состояние очередного тика симуляции.</summary>
        public void SetSimulationState(float3 position, quaternion rotation)
        {
            _previousPosition = _currentPosition;
            _previousRotation = _currentRotation;
            _currentPosition = position;
            _currentRotation = rotation;
        }

        /// <summary>Рисует состояние между двумя последними тиками.</summary>
        public void Render(float alpha)
        {
            transform.SetPositionAndRotation(
                math.lerp(_previousPosition, _currentPosition, alpha),
                math.slerp(_previousRotation, _currentRotation, alpha));
        }
    }
}
