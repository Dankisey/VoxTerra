using FishNet.Object;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Мост между сетевым объектом игрока и его сущностью в Entitas.
    /// </summary>
    /// <remarks>
    /// Делает ровно две вещи: на клиенте-владельце отправляет намерение игрока серверу,
    /// на сервере кладёт полученное намерение в компоненты сущности. Игровой логики здесь
    /// нет и быть не должно — движение, прыжок и столкновения считают системы (инвариант 5
    /// в <c>CLAUDE.md</c>: сеть и Entitas встречаются только в слое синхронизации).
    ///
    /// Игровое состояние мост тоже не хранит: ссылка на сущность — это связь объекта сцены
    /// с состоянием, а само состояние живёт в компонентах.
    ///
    /// Зависимостей через Zenject у моста нет намеренно: объекты, созданные FishNet,
    /// контейнер не обрабатывает, и <c>[Inject]</c> в них молча не срабатывает. Всё, что мосту
    /// нужно, ему передаёт сервер при спавне через <see cref="LinkEntity"/>.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class PlayerNetworkBridge : NetworkBehaviour
    {
        private GameEntity _entity;

        /// <summary>
        /// Связывает сетевой объект с сущностью. Вызывается только на сервере, при спавне.
        /// </summary>
        public void LinkEntity(GameEntity entity)
        {
            _entity = entity;
        }

        /// <summary>
        /// Отправляет намерение игрока на сервер. Вызывается на клиенте-владельце каждый тик.
        /// </summary>
        public void SendInput(InputCommand command)
        {
            if (IsOwner == false)
                return;

            SendInputToServer(command);
        }

        // Канал доставки надёжный — это упрощение вехи M2. Правильнее слать ненадёжно,
        // дублируя несколько последних команд, но это имеет смысл делать вместе
        // с предсказанием в вехе M5, когда появится переигрывание пропущенных тиков.
        [ServerRpc]
        private void SendInputToServer(InputCommand command)
        {
            if (_entity == null || _entity.isEnabled == false)
                return;

            _entity.ReplaceInput(command);
        }
    }
}
