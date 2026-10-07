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
    /// <summary>Ведёт персонажей на экране: собирает на каждый заспавненный объект игрока и убирает вместе с ним.</summary>
    /// <remarks>
    /// В отличие от зеркала сущностей, работает и на хосте: персонажа надо собрать везде, где есть
    /// экран. Масштаб и внешность пересчитываются каждый кадр — они приезжают полями и в момент
    /// спавна могут ещё не прийти.
    /// </remarks>
    public sealed class CharacterViewRegistry : IInitializable, IDisposable, ILateTickable
    {
        private readonly NetworkManager _network;
        private readonly CharacterAssembler _assembler;
        private readonly WeaponAssembler _weaponAssembler;
        private readonly GliderWingAssembler _gliderAssembler;
        private readonly CharacterAnimationSettings _settings;
        private readonly CombatCatalog _combatCatalog;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly IWorld _world;
        private readonly Dictionary<int, CharacterView> _views = new Dictionary<int, CharacterView>();

        public CharacterViewRegistry(
            NetworkManager network,
            CharacterAssembler assembler,
            WeaponAssembler weaponAssembler,
            GliderWingAssembler gliderAssembler,
            CharacterAnimationSettings settings,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            IWorld world
        )
        {
            _network = network;
            _assembler = assembler;
            _weaponAssembler = weaponAssembler;
            _gliderAssembler = gliderAssembler;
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

            CreatureRigView rig = networkObject.GetComponentInChildren<CreatureRigView>(true);

            if (rig == null)
                return;

            _assembler.BindRig(rig);
            CharacterView view = new CharacterView(
                rig,
                bridge,
                _assembler,
                _weaponAssembler,
                _gliderAssembler,
                _combatCatalog,
                _presentationCatalog,
                _settings
            );

            _views.Add(objectId, view);
            AttachGizmos(rig, view);
        }

        /// <summary>Вешает на арматуру отладочные гизмо — только в редакторе.</summary>
        /// <remarks>Компонентом, потому что <c>OnDrawGizmos</c> есть только у <c>MonoBehaviour</c>; в рантайме, чтобы не ехать в билд.</remarks>
        private void AttachGizmos(CreatureRigView rig, CharacterView view)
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
