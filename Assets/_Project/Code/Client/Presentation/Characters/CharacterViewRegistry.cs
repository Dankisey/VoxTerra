using System;
using System.Collections.Generic;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Object;
using Zenject;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <remarks>
    /// В отличие от зеркала сущностей, работает и на хосте: персонажа надо собрать везде, где есть экран.
    /// </remarks>
    public sealed class CharacterViewRegistry : IInitializable, IDisposable, ILateTickable
    {
        /// <summary>Приходит перед уничтожением вью: держащееся за тело ещё можно убрать.</summary>
        public event Action<CharacterView> Removed;

        private readonly NetworkManager _network;
        private readonly CharacterAssembler _assembler;
        private readonly WeaponAssembler _weaponAssembler;
        private readonly GliderWingAssembler _gliderAssembler;
        private readonly CharacterAnimationSettings _settings;
        private readonly CombatCatalog _combatCatalog;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly IWorld _world;
        private readonly GameContext _game;
        private readonly SpawnedObjectTracker<CharacterView> _views;

        public CharacterViewRegistry(
            NetworkManager network,
            CharacterAssembler assembler,
            WeaponAssembler weaponAssembler,
            GliderWingAssembler gliderAssembler,
            CharacterAnimationSettings settings,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            IWorld world,
            Contexts contexts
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
            _game = contexts.game;
            _views = new SpawnedObjectTracker<CharacterView>(network, TryCreate, Destroy);
        }

        public Dictionary<int, CharacterView>.ValueCollection Views => _views.Items;

        public bool TryGetByNetworkId(uint networkId, out CharacterView view)
        {
            foreach (CharacterView candidate in _views.Items)
            {
                if (candidate.NetworkId != networkId)
                    continue;

                view = candidate;

                return true;
            }

            view = null;

            return false;
        }

        public void Initialize()
        {
            _views.Start();
        }

        public void Dispose()
        {
            _views.Stop();
        }

        public void LateTick()
        {
            uint tick = _network.TimeManager.Tick;

            foreach (CharacterView view in _views.Items)
                view.Update(tick);
        }

        /// <remarks>Тестам: подкладывает собранную вью без сети.</remarks>
        internal void Add(int objectId, CharacterView view)
        {
            _views.Add(objectId, view);
        }

        private bool TryCreate(NetworkObject networkObject, out CharacterView view)
        {
            view = null;

            if (networkObject.TryGetComponent(out PlayerNetworkBridge bridge) == false)
                return false;

            CreatureRigView rig = networkObject.GetComponentInChildren<CreatureRigView>(true);

            if (rig == null)
                return false;

            _assembler.BindRig(rig);
            view = new CharacterView(
                rig,
                bridge,
                _assembler,
                _weaponAssembler,
                _gliderAssembler,
                _combatCatalog,
                _presentationCatalog,
                _settings
            );

            AttachGizmos(rig, view);

            return true;
        }

        /// <summary>Вешает на арматуру отладочные гизмо — только в редакторе.</summary>
        /// <remarks>Компонентом, потому что <c>OnDrawGizmos</c> есть только у <c>MonoBehaviour</c>; в рантайме, чтобы не ехать в билд.</remarks>
        private void AttachGizmos(CreatureRigView rig, CharacterView view)
        {
#if UNITY_EDITOR
            if (rig.TryGetComponent(out CharacterGizmos motion) == false)
                motion = rig.gameObject.AddComponent<CharacterGizmos>();

            motion.Bind(view, _settings, _combatCatalog, _world);

            if (rig.TryGetComponent(out CombatantGizmos shapes) == false)
                shapes = rig.gameObject.AddComponent<CombatantGizmos>();

            shapes.Bind(view, _game);
#endif
        }

        private void Destroy(CharacterView view)
        {
            Removed?.Invoke(view);
            view.Destroy();
        }
    }
}
