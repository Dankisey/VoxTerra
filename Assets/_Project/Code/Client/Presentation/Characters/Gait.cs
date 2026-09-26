using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Одна походка: с какой скорости она включается, как ноги распределены по циклу
    /// и какую часть цикла стопа проводит в воздухе.
    /// </summary>
    /// <remarks>
    /// <b>Фаза ноги — доля периода от нуля до единицы.</b> Ноги с одинаковой фазой
    /// отрываются вместе: у рыси это диагональные пары. Порядок ног — порядок конечностей
    /// в описании арматуры, парами «левая, правая» от передней пары к задней.
    ///
    /// <b>Доля переноса у каждой походки своя</b>, потому что именно она отличает шаг
    /// от рыси по сути: у шага стопа стоит три четверти цикла, и на земле всегда три ноги,
    /// у рыси — половину, и на земле диагональная пара.
    ///
    /// <b>Потолок ног в воздухе — жёсткий.</b> Ни опоздавшая стопа, ни стопа, вышедшая
    /// за длину ноги, его не пробивают: четвероногое, у которого в шаге разом повисли две
    /// ноги, выглядит падающим, и проскальзывание тут меньшее зло.
    /// </remarks>
    [Serializable]
    public sealed class Gait
    {
        [Tooltip("Name for the inspector and for debug output. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Speed from which this gait switches on, in m/s.")]
        [Min(0f)]
        [SerializeField] private float _minSpeed;

        [Tooltip("Share of the cycle a foot spends in the air.")]
        [Range(0.05f, 0.95f)]
        [SerializeField] private float _swingShare = 0.35f;

        [Tooltip("How many feet may be in the air at the same moment.")]
        [Min(1)]
        [SerializeField] private int _maxLegsInAir = 1;

        [Tooltip("Where in the cycle each leg lifts, as a share from 0 to 1. Left and right of the front pair first.")]
        [SerializeField] private float[] _phases = Array.Empty<float>();

        public Gait()
        {
        }

        public Gait(string name, float minSpeed, float swingShare, int maxLegsInAir, params float[] phases)
        {
            _name = name;
            _minSpeed = minSpeed;
            _swingShare = swingShare;
            _maxLegsInAir = maxLegsInAir;
            _phases = phases;
        }

        public string Name => _name;

        public float MinSpeed => _minSpeed;

        public float SwingShare => _swingShare;

        public int MaxLegsInAir => _maxLegsInAir;

        public IReadOnlyList<float> Phases => _phases;
    }
}
