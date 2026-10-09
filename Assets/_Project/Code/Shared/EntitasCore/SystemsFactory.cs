using System;
using Entitas;
using Zenject;

namespace _Project.Code.Shared.EntitasCore
{
    /// <remarks>Системы создаются только здесь: система через <c>new</c> молча останется без зависимостей.</remarks>
    public sealed class SystemsFactory
    {
        private readonly DiContainer _container;

        public SystemsFactory(DiContainer container)
        {
            _container = container;
        }

        public TSystem Get<TSystem>() where TSystem : ISystem
        {
            return _container.Instantiate<TSystem>();
        }

        /// <summary>Тот же способ создания для порядка, записанного таблицей типов.</summary>
        public ISystem Get(Type systemType)
        {
            return (ISystem)_container.Instantiate(systemType);
        }
    }
}
