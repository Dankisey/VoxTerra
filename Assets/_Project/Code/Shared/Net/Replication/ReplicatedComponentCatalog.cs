using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Net.Replication
{
    /// <summary>Какие компоненты помечены <c>[Replicated]</c> и как каждый из них едет по сети.</summary>
    /// <remarks>
    /// Кодеки пишет генератор исходников при компиляции Shared, поэтому ошибка в помеченном компоненте —
    /// неподдерживаемый тип поля или единственный на контекст компонент — валит сборку, а не всплывает
    /// посреди боя пустым полем у зрителя.
    ///
    /// Каталог игрового контекста общий на процесс: это описание типов, а не игровое состояние, и
    /// у сервера и клиента он одинаков, пока они собраны из одного кода. Номер компонента в пакете —
    /// его номер в <c>GameComponentsLookup</c>.
    /// </remarks>
    public sealed class ReplicatedComponentCatalog
    {
        private static readonly Lazy<ReplicatedComponentCatalog> _game =
            new Lazy<ReplicatedComponentCatalog>(() => new ReplicatedComponentCatalog(GeneratedReplicationCodecs.CreateByComponentIndex()));

        private readonly ReplicatedComponentCodec[] _codecs;
        private readonly int[] _indices;

        /// <param name="codecs">Кодек по номеру компонента; у нереплицируемых — null.</param>
        private ReplicatedComponentCatalog(ReplicatedComponentCodec[] codecs)
        {
            _codecs = codecs;
            List<int> indices = new List<int>();

            for (int index = 0; index < codecs.Length; index++)
            {
                if (codecs[index] != null)
                    indices.Add(index);
            }

            _indices = indices.ToArray();
        }

        public static ReplicatedComponentCatalog Game => _game.Value;

        /// <summary>Сколько всего компонентов в контексте, реплицируемых и нет.</summary>
        public int ComponentCount => _codecs.Length;

        /// <summary>Номера реплицируемых компонентов по возрастанию.</summary>
        public IReadOnlyList<int> Indices => _indices;

        public bool IsReplicated(int index)
        {
            bool isInRange = index >= 0 && index < _codecs.Length;

            return isInRange && _codecs[index] != null;
        }

        internal ReplicatedComponentCodec CodecOf(int index)
        {
            if (IsReplicated(index) == false)
                throw new InvalidOperationException($"В пакете репликации компонент №{index}, который не помечен [Replicated]: сервер и клиент собраны из разного кода?");

            return _codecs[index];
        }
    }
}
