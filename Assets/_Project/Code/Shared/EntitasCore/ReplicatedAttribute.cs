using System;

namespace _Project.Code.Shared.EntitasCore
{
    /// <summary>Компонент едет от сервера в зеркала клиентов: достаточно пометить его и повесить <c>EntityReplicator</c> на префаб.</summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class ReplicatedAttribute : Attribute
    {
    }
}
