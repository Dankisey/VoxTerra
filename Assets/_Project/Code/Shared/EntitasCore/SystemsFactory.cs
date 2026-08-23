using Entitas;
using Zenject;

namespace _Project.Code.Shared.EntitasCore
{
    /// <summary>
    /// Создаёт системы и фичи через контейнер, чтобы им можно было отдавать зависимости
    /// конструктором. Прямой <c>new</c> для систем в проекте не используется: система,
    /// созданная руками, молча останется без зависимостей.
    /// </summary>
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
    }
}
