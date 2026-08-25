using System;
using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Собирает персонажа на каждый появившийся сетевой объект игрока, пересобирает его
    /// при смене внешности и убирает сборку вместе с объектом. Каждый кадр тянет торс
    /// и держит масштаб модели в согласии с высотой формы столкновений.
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
        private readonly Dictionary<int, CharacterView> _views = new Dictionary<int, CharacterView>();

        public CharacterViewRegistry(NetworkManager network, CharacterAssembler assembler)
        {
            _network = network;
            _assembler = assembler;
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
            foreach (KeyValuePair<int, CharacterView> pair in _views)
                pair.Value.Update();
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

            _views.Add(objectId, new CharacterView(rig, bridge, _assembler));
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

        /// <summary>Одна собранная модель: арматура, мост и созданные по его внешности части.</summary>
        private sealed class CharacterView
        {
            private readonly CharacterRigView _rig;
            private readonly PlayerNetworkBridge _bridge;
            private readonly CharacterAssembler _assembler;

            private CharacterAssembly _assembly;
            private AppearanceSet _appliedAppearance;
            private float _appliedHeight;

            public CharacterView(CharacterRigView rig, PlayerNetworkBridge bridge, CharacterAssembler assembler)
            {
                _rig = rig;
                _bridge = bridge;
                _assembler = assembler;
            }

            public void Update()
            {
                if (_rig == null || _bridge == null)
                    return;

                ApplyHeight();
                ApplyAppearance();

                if (_assembly != null)
                    _assembly.FitTorso();
            }

            public void Destroy()
            {
                if (_assembly == null)
                    return;

                _assembly.Destroy();
                _assembly = null;
            }

            /// <remarks>
            /// Пустой набор означает «сервер ещё не прислал внешность», и это обычное
            /// состояние первых кадров после спавна, а не ошибка. Пересборка идёт только
            /// на смену набора: сравнение шести номеров и шести цветов дешевле, чем создание
            /// объектов, и уж точно дешевле, чем мигание персонажа каждый кадр.
            /// </remarks>
            private void ApplyAppearance()
            {
                AppearanceSet appearance = _bridge.Appearance;

                if (appearance.IsFilled() == false)
                    return;

                if (_assembly != null && appearance.SameAs(_appliedAppearance))
                    return;

                Destroy();

                _appliedAppearance = appearance;
                _assembly = _assembler.Assemble(_rig, appearance);
            }

            /// <remarks>
            /// Масштаб выводится из высоты формы, а не проставляется руками в префабе.
            /// Ровно на этом расхождении в вехе M2 уже наступили: меш капсулы радиусом 0.5
            /// разъехался с формой радиусом 0.4, и увидеть это можно было только глазами
            /// у стены.
            /// </remarks>
            private void ApplyHeight()
            {
                MovementBody body = _bridge == null ? default : _bridge.Body;

                if (body.Height <= 0f || Mathf.Approximately(body.Height, _appliedHeight))
                    return;

                _appliedHeight = body.Height;
                _rig.transform.localScale = Vector3.one * (body.Height / CharacterRigConstants.RIG_HEIGHT);
            }
        }
    }
}
