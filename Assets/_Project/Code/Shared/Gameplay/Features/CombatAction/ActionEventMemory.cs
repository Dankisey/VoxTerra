namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Что случилось с исполнителем за один запуск действия и на что его инструкции уже ответили.</summary>
    /// <remarks>
    /// События хранятся битами по номеру <see cref="_Project.Code.Shared.Combat.ActionEvent"/>: список
    /// событий растёт, а память от этого не меняется. «Случилось» и «ответили» разведены, чтобы
    /// инструкция на событие сработала один раз, даже если сервер увидит один заявленный тик дважды.
    /// </remarks>
    public struct ActionEventMemory
    {
        /// <summary>Запуск действия, которому принадлежит память; с другим запуском она читается пустой.</summary>
        public uint ActionInstanceId;

        /// <summary>Был ли исполнитель в воздухе хотя бы один тик этого запуска.</summary>
        public bool HasLeftGround;

        public uint HappenedEvents;

        public uint AnsweredEvents;
    }
}
