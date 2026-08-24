using FishNet.Object.Prediction;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Состояние движения персонажа на конкретный тик — то, к чему клиент подтягивается
    /// после сверки с сервером.
    /// </summary>
    /// <remarks>
    /// Сюда входит ровно то, от чего зависит следующий тик движения: позиция, скорость
    /// и флаг опоры. Поворот не входит: он ни на что в движении не влияет и его расхождение
    /// не накапливается, а вот дёрганье модели от каждой коррекции было бы заметно.
    ///
    /// Сервер шлёт этот снимок каждый тик, клиент сравнивает его со своим предсказанным
    /// состоянием того же тика. Совпало — ничего не происходит; разошлось — клиент
    /// откатывается к серверному состоянию и переигрывает все тики после него.
    /// </remarks>
    public struct MovementSnapshot : IReconcileData
    {
        public uint Tick;

        /// <summary>Ступни персонажа, а не его центр.</summary>
        public float3 Position;

        public float3 Velocity;

        public bool IsGrounded;

        public MovementSnapshot(uint tick, float3 position, float3 velocity, bool isGrounded)
        {
            Tick = tick;
            Position = position;
            Velocity = velocity;
            IsGrounded = isGrounded;
        }

        public uint GetTick()
        {
            return Tick;
        }

        public void SetTick(uint value)
        {
            Tick = value;
        }

        /// <summary>Освобождать нечего: внутри только числа.</summary>
        public void Dispose()
        {
        }
    }
}
