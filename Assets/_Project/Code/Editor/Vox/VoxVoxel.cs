namespace _Project.Code.Editor.Vox
{
    /// <summary>
    /// Один воксель из чанка <c>XYZI</c>: координаты в осях файла и индекс цвета в палитре.
    /// </summary>
    /// <remarks>
    /// Оси здесь — <b>файловые</b>, то есть вверх смотрит Z, а не Y. Перекладка в оси Unity
    /// живёт в одном месте, в <see cref="VoxMeshBuilder"/>, и больше нигде.
    /// </remarks>
    public readonly struct VoxVoxel
    {
        public readonly byte X;
        public readonly byte Y;
        public readonly byte Z;
        public readonly byte ColorIndex;

        public VoxVoxel(byte x, byte y, byte z, byte colorIndex)
        {
            X = x;
            Y = y;
            Z = z;
            ColorIndex = colorIndex;
        }
    }
}
