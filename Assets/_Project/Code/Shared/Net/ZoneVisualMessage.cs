using FishNet.Broadcast;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>Авторитетное появление зоны — только для того, чтобы её было видно.</summary>
    /// <remarks>
    /// Это не состояние симуляции: сущность зоны уже создана и живёт на сервере, а её эффекты
    /// считают <c>EmitZoneEnterEffectsSystem</c> и <c>EmitZoneStayEffectsSystem</c>. Пакет нужен затем, что зона — единственное, что
    /// бой ставит в мир и **не** привязывает ни к одному сетевому объекту: у неё нет ни
    /// <c>NetworkTransform</c>, ни владельца-префаба, и без сообщения клиент про неё не узнаёт
    /// вообще ничего. Ровно поэтому ловушка до сих пор проверялась только по цифрам урона.
    ///
    /// Устройство повторяет <see cref="ProjectileVisualMessage"/>: разовое событие с ключом
    /// и сроком жизни, а не поток состояния. Зона не движется, поэтому обновлять её нечем —
    /// клиенту хватает места, размеров и того, сколько ей стоять.
    ///
    /// <b>Размеры едут числами, хотя клиент и мог бы взять их из каталога.</b> Так отображению
    /// не нужно знать ни одного правила боя, а зона, выпущенная контентом, которого у клиента
    /// почему-то нет, всё равно нарисуется. Номер определения при этом тоже едет — по нему
    /// клиентский каталог выбирает, как область выглядит.
    /// </remarks>
    public readonly struct ZoneVisualMessage : IBroadcast
    {
        /// <summary>Номер, которым сервер различает свои зоны. Для отображения это просто ключ.</summary>
        public readonly uint Key;

        /// <summary>Номер определения зоны из боевого каталога.</summary>
        public readonly ushort DefinitionId;

        /// <summary>Точка постановки: низ зоны, как и позиция персонажа — это ступни.</summary>
        public readonly Vector3 Position;

        public readonly float Radius;
        public readonly float Height;
        public readonly float LifetimeSeconds;

        public ZoneVisualMessage(
            uint key,
            ushort definitionId,
            Vector3 position,
            float radius,
            float height,
            float lifetimeSeconds
        )
        {
            Key = key;
            DefinitionId = definitionId;
            Position = position;
            Radius = radius;
            Height = height;
            LifetimeSeconds = lifetimeSeconds;
        }
    }
}
