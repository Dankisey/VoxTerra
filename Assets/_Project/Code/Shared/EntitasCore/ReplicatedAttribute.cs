using System;

namespace _Project.Code.Shared.EntitasCore
{
    /// <summary>Компонент едет от сервера в зеркала клиентов: достаточно пометить его и повесить <c>EntityReplicator</c> на префаб.</summary>
    /// <remarks>
    /// Метка данных, а не сетевой тип: компонент про сеть не знает ничего (инвариант 5), а системы
    /// и отображение работают с ним так же, как с любым другим. Поля обязаны быть числами, <c>bool</c>,
    /// перечислениями или структурами из них — иначе репликатор откажется собираться на старте.
    /// У своего персонажа компоненты, которые ведёт предсказание, репликатор не трогает.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class ReplicatedAttribute : Attribute
    {
    }
}
