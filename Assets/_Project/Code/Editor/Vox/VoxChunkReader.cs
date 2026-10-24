namespace _Project.Code.Editor.Vox
{
    public sealed class VoxChunkReader
    {
        private readonly VoxByteReader _voxByteReader = new VoxByteReader();
        public VoxChunk ReadAt(byte[] bytes, int offset)
        {
            string id = _voxByteReader.ReadId(bytes, offset);
            int contentSize = _voxByteReader.ReadInt(bytes, offset + VoxByteReader.INT_SIZE);
            int childrenSize = _voxByteReader.ReadInt(bytes, offset + VoxByteReader.INT_SIZE * 2);
            return new VoxChunk(id, offset + VoxChunk.HEADER_SIZE, contentSize, childrenSize);
        }
    }
}
