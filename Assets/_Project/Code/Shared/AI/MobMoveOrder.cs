namespace _Project.Code.Shared.AI
{
    public enum MobMoveOrder : byte
    {
        /// <summary>Ничего не менять: идти, куда шло, или стоять.</summary>
        Keep = 0,

        /// <summary>Остановиться и забыть точку.</summary>
        Stop = 1,

        GoTo = 2,

        /// <summary>Бежать прямо к точке сразу полной долей: без пути, разгона и торможения.</summary>
        RunStraight = 3
    }
}
