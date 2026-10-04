using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Переход из одной области в другую: каким ходом, на сколько блоков и какое тело в нём помещается.</summary>
    public struct PathGraphLink
    {
        public int3 To;

        public PathGraphMove Move;

        /// <summary>Глубина схода, высота подъёма или длина прыжка, в блоках; у шага ноль.</summary>
        public byte Blocks;

        /// <summary>Самое широкое тело, которое проходит переход, в блоках.</summary>
        public byte MaxWidth;

        /// <summary>Самое высокое тело, которое проходит переход, в блоках.</summary>
        public byte MaxHeight;

        /// <summary>Расстояние между серединами областей.</summary>
        public float Cost;

        /// <remarks>
        /// Ширина и высота проверены на переходе, а не внутри области: внутри неё узкое место может
        /// не пустить широкое тело. Тогда граф скажет «путь есть», и подробный поиск это опровергнет —
        /// ошибка в эту сторону стоит времени, а не правильности.
        /// </remarks>
        public bool CanBeUsedBy(PathAgent agent, int heightBlocks)
        {
            bool fitsBody = agent.Width <= MaxWidth && heightBlocks <= MaxHeight;

            if (fitsBody == false)
                return false;

            switch (Move)
            {
                case PathGraphMove.Walk:
                    return true;

                case PathGraphMove.Fall:
                    return Blocks <= agent.FallBlocks;

                case PathGraphMove.Rise:
                    return Blocks <= math.max(agent.StepBlocks, agent.CanClimb ? agent.ClimbBlocks : 0);

                default:
                    return agent.CanJump && Blocks <= agent.JumpBlocks;
            }
        }
    }

    /// <summary>Чем переход требует от тела.</summary>
    public enum PathGraphMove : byte
    {
        /// <summary>Шаг, ступень или сход на блок — их умеет любой вид.</summary>
        Walk = 0,

        Fall = 1,

        /// <summary>Ступень выше блока или вскарабкивание.</summary>
        Rise = 2,

        Jump = 3
    }
}
