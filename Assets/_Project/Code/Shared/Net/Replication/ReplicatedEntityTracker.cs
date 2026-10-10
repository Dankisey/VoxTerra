using System;
using Entitas;

namespace _Project.Code.Shared.Net.Replication
{
    /// <summary>Помнит, что зрители уже знают о серверной сущности, и собирает в пакет только отличия.</summary>
    /// <remarks>
    /// Изменения ловятся событиями самой сущности: системы ничего не сообщают и о репликации не знают.
    /// Помеченный изменённым компонент сериализуется и сравнивается побайтно с тем, что ушло прошлый
    /// раз, — повторная запись того же значения в пакет не попадает. Полный набор для нового зрителя —
    /// это последнее разосланное, а не нынешнее состояние: следующие отличия считаются от него, и
    /// новичок сходится с остальными зрителями без отдельного случая.
    /// </remarks>
    public sealed class ReplicatedEntityTracker
    {
        private readonly ReplicatedComponentCatalog _catalog;
        private readonly ReplicationWriter _scratch = new ReplicationWriter();
        private readonly byte[][] _sentValues;
        private readonly int[] _sentLengths;
        private readonly bool[] _isDirty;

        private GameEntity _entity;
        private int _creationIndex;

        public ReplicatedEntityTracker(ReplicatedComponentCatalog catalog)
        {
            _catalog = catalog;
            _sentValues = new byte[catalog.ComponentCount][];
            _sentLengths = new int[catalog.ComponentCount];
            _isDirty = new bool[catalog.ComponentCount];
        }

        /// <remarks>Сущности Entitas переиспользуются из пула: уничтоженная может вернуться чужой, с другим номером создания.</remarks>
        private bool IsTracking => _entity != null && _entity.isEnabled && _entity.creationIndex == _creationIndex;

        /// <summary>Начинает следить за сущностью. Её нынешнее состояние становится тем, что знают зрители.</summary>
        public void Track(GameEntity entity)
        {
            Stop();

            _entity = entity;
            _creationIndex = entity.creationIndex;
            _entity.OnComponentAdded += OnComponentChanged;
            _entity.OnComponentRemoved += OnComponentChanged;
            _entity.OnComponentReplaced += OnComponentReplaced;

            for (int position = 0; position < _catalog.Indices.Count; position++)
            {
                int index = _catalog.Indices[position];
                _isDirty[index] = false;
                _sentValues[index] = null;
                RememberIfPresent(index);
            }
        }

        public void Stop()
        {
            if (_entity == null)
                return;

            _entity.OnComponentAdded -= OnComponentChanged;
            _entity.OnComponentRemoved -= OnComponentChanged;
            _entity.OnComponentReplaced -= OnComponentReplaced;
            _entity = null;
        }

        /// <summary>Дописывает в пакет компоненты, изменившиеся с прошлого раза. <c>false</c> — менять нечего.</summary>
        /// <remarks>Перебор по номеру, а не foreach: перечислитель интерфейса выделял бы память каждый тик у каждой сущности.</remarks>
        public bool TryWriteChanges(ReplicationWriter packet)
        {
            int lengthBefore = packet.Length;

            if (IsTracking == false)
                return false;

            for (int position = 0; position < _catalog.Indices.Count; position++)
            {
                int index = _catalog.Indices[position];

                if (_isDirty[index] == false)
                    continue;

                _isDirty[index] = false;
                WriteChange(index, packet);
            }

            return packet.Length > lengthBefore;
        }

        /// <summary>Дописывает в пакет всё, что знают зрители, — для того, кто увидел сущность впервые.</summary>
        public void WriteEverything(ReplicationWriter packet)
        {
            for (int position = 0; position < _catalog.Indices.Count; position++)
            {
                int index = _catalog.Indices[position];
                byte[] sent = _sentValues[index];

                if (sent == null)
                    continue;

                WriteSet(index, new ArraySegment<byte>(sent, 0, _sentLengths[index]), packet);
            }
        }

        private void WriteChange(int index, ReplicationWriter packet)
        {
            bool wasSent = _sentValues[index] != null;

            if (_entity.HasComponent(index) == false)
            {
                if (wasSent == false)
                    return;

                _sentValues[index] = null;
                packet.WriteUInt16((ushort)index);
                packet.WriteByte((byte)ReplicationOperation.Removed);

                return;
            }

            ArraySegment<byte> value = Serialize(index);

            if (wasSent && IsSameAsSent(index, value))
                return;

            Remember(index, value);
            WriteSet(index, value, packet);
        }

        private void RememberIfPresent(int index)
        {
            if (_entity.HasComponent(index))
                Remember(index, Serialize(index));
        }

        /// <remarks>Результат живёт в общем черновике до следующей сериализации.</remarks>
        private ArraySegment<byte> Serialize(int index)
        {
            _scratch.Clear();
            _catalog.CodecOf(index).Write(_scratch, _entity.GetComponent(index));

            return _scratch.Written;
        }

        private bool IsSameAsSent(int index, ArraySegment<byte> value)
        {
            byte[] sent = _sentValues[index];

            if (_sentLengths[index] != value.Count)
                return false;

            for (int offset = 0; offset < value.Count; offset++)
            {
                if (sent[offset] != value.Array[value.Offset + offset])
                    return false;
            }

            return true;
        }

        private void Remember(int index, ArraySegment<byte> value)
        {
            byte[] sent = _sentValues[index];

            if (sent == null || sent.Length < value.Count)
                sent = new byte[value.Count];

            Buffer.BlockCopy(value.Array, value.Offset, sent, 0, value.Count);
            _sentValues[index] = sent;
            _sentLengths[index] = value.Count;
        }

        private static void WriteSet(int index, ArraySegment<byte> value, ReplicationWriter packet)
        {
            packet.WriteUInt16((ushort)index);
            packet.WriteByte((byte)ReplicationOperation.Set);
            packet.WriteBytes(value);
        }

        private void OnComponentChanged(IEntity entity, int index, IComponent component)
        {
            MarkDirty(index);
        }

        private void OnComponentReplaced(IEntity entity, int index, IComponent previousComponent, IComponent newComponent)
        {
            MarkDirty(index);
        }

        private void MarkDirty(int index)
        {
            if (_catalog.IsReplicated(index))
                _isDirty[index] = true;
        }
    }
}
