namespace _Project.Code.Shared.World
{
    /// <summary>
    /// Тип блока. Значение — это индекс в таблицах <see cref="BlockProperties"/>, поэтому
    /// значения идут подряд с нуля и уже существующим менять номер нельзя: он попадает
    /// в палитру чанка и в сохранённые дельты.
    /// </summary>
    public enum BlockType : byte
    {
        Air = 0,
        Stone = 1,
        Dirt = 2,
        Grass = 3,
        Sand = 4,
        Water = 5,

        /// <summary>Восходящий поток: невидимый нетвёрдый воздух, который поднимает раскрытый планер.</summary>
        Updraft = 6
    }
}
