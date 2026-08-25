using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>
    /// Всё, что шаг движения читает и меняет у одной сущности за один тик.
    /// </summary>
    /// <remarks>
    /// Структура нужна затем, что предсказание считает движение <b>одной</b> сущности
    /// за <b>один</b> тик, а не идёт по группе, как системы. Отдельный тип позволяет
    /// передать состояние туда и получить обратно, не заводя ради этого сущность.
    ///
    /// Состав ровно повторяет компоненты, которые движение трогает. Компонентом эта
    /// структура не является и в контексте не лежит: она живёт только внутри вызова.
    /// </remarks>
    public struct MovementState
    {
        /// <summary>Ступни персонажа, а не его центр.</summary>
        public float3 Position;

        public float3 Velocity;

        /// <summary>Желаемое направление движения в плоскости XZ, длина не больше единицы.</summary>
        public float3 Direction;

        public quaternion Rotation;

        /// <summary>
        /// Курс корпуса в радианах, без свёртки в один оборот. Кватернион
        /// <see cref="Rotation"/> считается из него.
        /// </summary>
        public float Yaw;

        public bool IsGrounded;

        /// <summary>Однотиковый запрос прыжка: в конце тика его снимают.</summary>
        public bool IsJumpRequested;
    }
}
