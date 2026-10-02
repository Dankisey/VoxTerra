using System;
using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Shared.EntitasCore;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Net.Replication
{
    /// <summary>Какие компоненты помечены <see cref="ReplicatedAttribute"/> и как каждый из них едет по сети.</summary>
    /// <remarks>
    /// Разбор отражением делается один раз, дальше работают собранные делегаты. Ошибка в помеченном
    /// компоненте — неподдерживаемый тип поля или единственный на контекст компонент — валит сборку
    /// каталога сразу, а не всплывает посреди боя пустым полем у зрителя.
    ///
    /// Каталог игрового контекста общий на процесс: это разбор типов, а не игровое состояние, и
    /// у сервера и клиента он одинаков, пока они собраны из одного кода. Номер компонента в пакете —
    /// его номер в <c>GameComponentsLookup</c>.
    /// </remarks>
    public sealed class ReplicatedComponentCatalog
    {
        private static readonly Lazy<ReplicatedComponentCatalog> _game =
            new Lazy<ReplicatedComponentCatalog>(() => new ReplicatedComponentCatalog(GameComponentsLookup.componentTypes));

        private readonly ReplicatedComponentCodec[] _codecs;
        private readonly int[] _indices;

        public ReplicatedComponentCatalog(IReadOnlyList<Type> componentTypes)
        {
            _codecs = new ReplicatedComponentCodec[componentTypes.Count];
            List<int> indices = new List<int>();

            for (int index = 0; index < componentTypes.Count; index++)
            {
                Type type = componentTypes[index];

                if (type.GetCustomAttribute<ReplicatedAttribute>() == null)
                    continue;

                RequireNotUnique(type);
                _codecs[index] = new ReplicatedComponentCodec(type, ReplicatedCodecBuilder.FieldsOf(type, type.Name));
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

        /// <remarks>Единственный на контекст компонент живёт на контексте, а не на сущности, и зеркалу его некуда положить.</remarks>
        private static void RequireNotUnique(Type type)
        {
            if (type.GetCustomAttribute<UniqueAttribute>() != null)
                throw new InvalidOperationException($"Компонент {type.Name} помечен и [Unique], и [Replicated]: реплицируются только компоненты сущностей.");
        }
    }
}
