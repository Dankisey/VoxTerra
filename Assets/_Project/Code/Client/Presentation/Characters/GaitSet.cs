using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Именованные походки одного вида существа и правило, по которому между ними
    /// переключаются по скорости.
    /// </summary>
    /// <remarks>
    /// Скоростей передвижения в игре станет больше одной — патрулирование, погоня, разгон
    /// маунта, — поэтому шаг, рысь и галоп заданы отдельными походками с порогами, а не
    /// одним правилом на все скорости. Это решение пользователя от 2026-09-25.
    ///
    /// <b>Переключение идёт с гистерезисом.</b> Походка включается, когда скорость дошла
    /// до её порога, а выключается, только когда скорость упала ниже порога на запас.
    /// Без запаса существо, бегущее ровно с пороговой скоростью, дёргалось бы между двумя
    /// походками каждый кадр: скорость здесь считается по смещению сглаженного тела и на
    /// последнем знаке гуляет всегда.
    ///
    /// Шагатель про причину смены скорости не знает ничего: ему приходит только видимая
    /// скорость тела. Откуда она — стат <c>MoveSpeed</c>, бег от игрока или отладочный
    /// водитель, — решает симуляция, а не отображение.
    /// </remarks>
    [Serializable]
    public sealed class GaitSet
    {
        [Tooltip("Gaits from the slowest to the fastest. The first one is used from standstill.")]
        [SerializeField] private List<Gait> _gaits = new List<Gait>();

        [Tooltip("How far below its threshold the speed must drop before a gait gives way to the slower one, in m/s.")]
        [Min(0f)]
        [SerializeField] private float _switchMargin = 0.3f;

        public GaitSet()
        {
        }

        public GaitSet(float switchMargin, params Gait[] gaits)
        {
            _switchMargin = switchMargin;
            _gaits = new List<Gait>(gaits);
        }

        public int Count => _gaits.Count;

        /// <summary>Запас по скорости, на который она обязана упасть ниже порога, чтобы походка сменилась обратно.</summary>
        public float SwitchMargin => _switchMargin;

        public Gait this[int index] => _gaits[index];

        /// <summary>
        /// Какая походка идёт при этой скорости, если сейчас идёт <paramref name="current"/>.
        /// </summary>
        /// <remarks>
        /// Вверх — по порогу, вниз — по порогу минус запас. Пропускать походки разом можно
        /// в обе стороны: существо, сорвавшееся с места в галоп, не обязано кадр идти шагом.
        /// </remarks>
        public int Select(int current, float speed)
        {
            if (_gaits.Count == 0)
                return 0;

            int selected = math.clamp(current, 0, _gaits.Count - 1);

            while (selected + 1 < _gaits.Count && speed >= _gaits[selected + 1].MinSpeed)
                selected++;

            while (selected > 0 && speed < _gaits[selected].MinSpeed - _switchMargin)
                selected--;

            return selected;
        }
    }
}
