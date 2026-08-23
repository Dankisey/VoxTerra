using System.Collections.Generic;

namespace _Project.Code.Client.Presentation
{
    /// <summary>
    /// Соответствие между сетевой сущностью и её отображением.
    /// </summary>
    /// <remarks>
    /// Ссылка на объект Unity живёт здесь, а не в компоненте Entitas, и это не вкусовщина:
    /// компоненты обязаны сниматься снапшотом и восстанавливаться целиком, а ссылка на
    /// сцену этого не переживёт. Кроме того, сборка Shared не имеет права знать про рендер —
    /// иначе headless-сервер перестанет собираться.
    ///
    /// Ключ — NetworkId, а не сущность: он одинаков у сервера и клиента, и в вехе M2
    /// именно по нему снапшот от сервера будет находить нужное отображение.
    /// </remarks>
    public sealed class EntityViewRegistry
    {
        private readonly Dictionary<uint, EntityView> _viewsByNetworkId = new Dictionary<uint, EntityView>();
        private readonly List<EntityView> _views = new List<EntityView>();

        /// <summary>Все зарегистрированные отображения. Список, а не значения словаря: обход идёт каждый кадр и аллоцировать в нём нечего.</summary>
        public IReadOnlyList<EntityView> Views => _views;

        public void Register(uint networkId, EntityView view)
        {
            if (_viewsByNetworkId.ContainsKey(networkId))
                return;

            _viewsByNetworkId.Add(networkId, view);
            _views.Add(view);
        }

        public void Unregister(uint networkId)
        {
            if (_viewsByNetworkId.TryGetValue(networkId, out EntityView view) == false)
                return;

            _viewsByNetworkId.Remove(networkId);
            _views.Remove(view);
        }

        public bool TryGet(uint networkId, out EntityView view)
        {
            return _viewsByNetworkId.TryGetValue(networkId, out view);
        }
    }
}
