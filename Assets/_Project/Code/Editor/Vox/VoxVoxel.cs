namespace _Project.Code.Editor.Vox
{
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
