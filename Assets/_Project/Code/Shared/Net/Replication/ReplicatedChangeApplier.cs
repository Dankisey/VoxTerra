using System;
using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Net.Replication
{
    /// <summary>Кладёт пакет репликации в компоненты зеркала.</summary>
    /// <remarks>
    /// После этого зеркало — обычная сущность: отображение и косметика читают его компоненты
    /// теми же функциями, что и сервер свои, и про пакет не знают ничего. Компоненты, которые
    /// у своего персонажа ведёт предсказание, пропускаются: их правит сверка, а свежее серверное
    /// значение поверх предсказанного дёргало бы персонажа.
    /// </remarks>
    public static class ReplicatedChangeApplier
    {
        private static readonly int[] _nothingSkipped = Array.Empty<int>();

        /// <summary>Для зеркала, у которого все реплицируемые компоненты ведёт сервер.</summary>
        public static IReadOnlyCollection<int> NothingSkipped => _nothingSkipped;

        /// <param name="skipped">Номера компонентов, которые у этой сущности ведёт кто-то другой.</param>
        public static void Apply(
            ArraySegment<byte> packet,
            GameEntity entity,
            ReplicatedComponentCatalog catalog,
            IReadOnlyCollection<int> skipped
        )
        {
            ReplicationReader reader = new ReplicationReader(packet);

            while (reader.IsAtEnd == false)
            {
                int index = reader.ReadUInt16();
                ReplicationOperation operation = (ReplicationOperation)reader.ReadByte();
                ReplicatedComponentCodec codec = catalog.CodecOf(index);
                bool isSkipped = Contains(skipped, index);

                if (operation == ReplicationOperation.Removed)
                {
                    Remove(entity, index, isSkipped);

                    continue;
                }

                // Пропущенный компонент всё равно читается целиком: иначе следующий номер прочитался бы из середины значения.
                IComponent component = entity.CreateComponent(index, codec.Type);
                codec.Read(reader, component);

                if (isSkipped == false)
                    entity.ReplaceComponent(index, component);
            }
        }

        private static void Remove(GameEntity entity, int index, bool isSkipped)
        {
            bool canRemove = isSkipped == false && entity.HasComponent(index);

            if (canRemove)
                entity.RemoveComponent(index);
        }

        private static bool Contains(IReadOnlyCollection<int> indices, int index)
        {
            foreach (int candidate in indices)
            {
                if (candidate == index)
                    return true;
            }

            return false;
        }
    }
}
