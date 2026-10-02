using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Одна походка: с какой скорости включается, как ноги распределены по циклу и сколько стопа в воздухе.</summary>
    /// <remarks>
    /// Фаза ноги — доля периода; ноги с одной фазой отрываются вместе. Порядок ног — порядок
    /// конечностей арматуры парами «левая, правая» спереди назад. Доля переноса своя у каждой
    /// походки: именно она отличает шаг от рыси. Потолок ног в воздухе пробивает только стопа,
    /// упёршаяся в длину ноги: скольжение пользователь забраковал 2026-09-26, а миг лишней ноги
    /// в воздухе на глаз не читается.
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

        [Tooltip("How far the body rocks front to back once per cycle, in degrees. Zero keeps it level.")]
        [Min(0f)]
        [SerializeField] private float _bodyWaveDegrees;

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

        /// <summary>Размах волны корпуса за цикл, градусы: лапы отталкиваются парами, и корпус качается между ними.</summary>
        public float BodyWaveDegrees => _bodyWaveDegrees;

        /// <summary>Задаёт размах волны корпуса. Только для авторинга нового вида.</summary>
        public Gait WithBodyWaveDegrees(float degrees)
        {
            _bodyWaveDegrees = degrees;

            return this;
        }
    }
}
