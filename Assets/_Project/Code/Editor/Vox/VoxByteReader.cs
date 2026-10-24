namespace _Project.Code.Editor.Vox
{
    public sealed class VoxByteReader
    {
        public const int INT_SIZE = 4;

        public string ReadId(byte[] bytes, int offset)
        {
            char[] id = new char[INT_SIZE];

            for (int i = 0; i < INT_SIZE; i++)
                id[i] = (char)bytes[offset + i];

            return new string(id);
        }

        public int ReadInt(byte[] bytes, int offset)
        {
            return bytes[offset]
                | bytes[offset + 1] << 8
                | bytes[offset + 2] << 16
                | bytes[offset + 3] << 24;
        }
    }
}
