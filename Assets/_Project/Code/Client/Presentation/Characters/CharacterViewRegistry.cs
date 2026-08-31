using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Object;
using Zenject;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Ведёт список персонажей на экране: собирает на каждый появившийся сетевой объект
    /// игрока, пересобирает при смене внешности и убирает вместе с объектом.
    /// </summary>
    /// <remarks>
    /// Подписка — на список заспавненных объектов клиента, как у зеркала сущностей.
    /// <b>Но, в отличие от зеркала, на хосте эта работа нужна.</b> Зеркало пропускает хост
    /// потому, что серверные сущности там уже есть; персонажа же надо собрать в любом
    /// процессе, где есть экран.
    ///
    /// Масштаб и внешность пересчитываются каждый кадр, а не один раз при появлении: и то,
    /// и другое приезжает от сервера синхронизируемым полем, и в момент спавна у клиента
    /// их ещё может не быть. Сравнение с прошлым значением делает обе проверки почти
    /// бесплатными, а пересборка при смене внешности достаётся тем же кодом даром.
    /// </remarks>
    public sealed class CharacterViewRegistry : IInitializable, IDisposable, ILateTickable
    {
        private readonly NetworkManager _network;
        private readonly CharacterAssembler _assembler;
        private readonly WeaponAssembler _weaponAssembler;
        private readonly CharacterAnimationSettings _settings;
        private readonly CombatCatalog _combatCatalog;
        private readonly CombatPresentationCatalog _presentationCatalog;
        private readonly IWorld _world;
        private readonly Dictionary<int, CharacterView> _views = new Dictionary<int, CharacterView>();

        public CharacterViewRegistry(
            NetworkManager network,
            CharacterAssembler assembler,
            WeaponAssembler weaponAssembler,
            CharacterAnimationSettings settings,
            CombatCatalog combatCatalog,
            CombatPresentationCatalog presentationCatalog,
            IWorld world)
        {
            _network = network;
            _assembler = assembler;
            _weaponAssembler = weaponAssembler;
            _settings = settings;
            _combatCatalog = combatCatalog;
            _presentationCatalog = presentationCatalog;
            _world = world;
        }

        /// <summary>Персонажи на экране. По этому списку идёт шагатель.</summary>
        public Dictionary<int, CharacterView>.ValueCollection Views => _views.Values;

        /// <summary>Находит отображение по стабильному идентификатору сущности.</summary>
        public bool TryGetByNetworkId(uint networkId, out CharacterView view)
        {
            foreach (KeyValuePair<int, CharacterView> pair in _views)
            {
                if (pair.Value.NetworkId != networkId)
                    continue;

                view = pair.Value;

                return true;
            }

            view = null;

            return false;
        }

        public void Initialize()
        {
            _network.ClientManager.Objects.OnSpawnedAdd += OnSpawnedAdd;
            _network.ClientManager.Objects.OnSpawnedRemove += OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear += OnSpawnedClear;
        }

        public void Dispose()
        {
            _network.ClientManager.Objects.OnSpawnedAdd -= OnSpawnedAdd;
            _network.ClientManager.Objects.OnSpawnedRemove -= OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear -= OnSpawnedClear;

            DestroyAll();
        }

        public void LateTick()
        {
            uint tick = _network.TimeManager.Tick;

            foreach (KeyValuePair<int, CharacterView> pair in _views)
                pair.Value.Update(tick);
        }

        private void OnSpawnedAdd(int objectId, NetworkObject networkObject)
        {
            if (networkObject == null || _views.ContainsKey(objectId))
                return;

            if (networkObject.TryGetComponent(out PlayerNetworkBridge bridge) == false)
                return;

            CharacterRigView rig = networkObject.GetComponentInChildren<CharacterRigView>(true);

            if (rig == null)
                return;

            CharacterView view = new CharacterView(
                rig,
                bridge,
                _assembler,
                _weaponAssembler,
                _combatCatalog,
                _presentationCatalog,
                _settings);

            _views.Add(objectId, view);

            AttachGizmos(rig, view);
        }

        /// <summary>
        /// Вешает на арматуру отладочные гизмо. Только в редакторе.
        /// </summary>
        /// <remarks>
        /// Компонентом, а не сервисом: <c>OnDrawGizmos</c> зовётся только у
        /// <c>MonoBehaviour</c>. Добавляется в рантайме, а не лежит в префабе, чтобы отладка
        /// не ездила в билд и не занимала строку в ассете, который правит человек.
        /// </remarks>
        private void AttachGizmos(CharacterRigView rig, CharacterView view)
        {
#if UNITY_EDITOR
            rig.gameObject.AddComponent<CharacterGizmos>().Bind(view, _settings, _combatCatalog, _world);
#endif
        }

        private void OnSpawnedRemove(int objectId, NetworkObject networkObject)
        {
            if (_views.TryGetValue(objectId, out CharacterView view) == false)
                return;

            view.Destroy();
            _views.Remove(objectId);
        }

        private void OnSpawnedClear()
        {
            DestroyAll();
        }

        private void DestroyAll()
        {
            foreach (KeyValuePair<int, CharacterView> pair in _views)
                pair.Value.Destroy();

            _views.Clear();
        }
    }
}
