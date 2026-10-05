namespace _Project.Code.Shared.AI
{
    /// <summary>Что решение говорит о ходьбе.</summary>
    public enum MobMoveOrder : byte
    {
        /// <summary>Ничего не менять: идти, куда шло, или стоять.</summary>
        Keep = 0,

        /// <summary>Остановиться и забыть точку.</summary>
        Stop = 1,

        /// <summary>Идти к новой точке.</summary>
        GoTo = 2
    }
}
