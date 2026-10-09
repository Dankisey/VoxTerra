namespace _Project.Code.Editor.Vox
{
    /// <summary>Заголовок чанка <c>.vox</c>: идентификатор, длина содержимого и длина детей.</summary>
    public readonly struct VoxChunk
    {
        public const int HEADER_SIZE = 12;

        public readonly string Id;
        public readonly int ContentStart;
        public readonly int ContentSize;
        public readonly int ChildrenSize;

        private VoxChunk(string id, int contentStart, int contentSize, int childrenSize)
        {
            Id = id;
            ContentStart = contentStart;
            ContentSize = contentSize;
            ChildrenSize = childrenSize;
        }

        public int ChildrenStart => ContentStart + ContentSize;
        public int NextOffset => ChildrenStart + ChildrenSize;

        public static VoxChunk ReadAt(byte[] bytes, int offset)
        {
            string id = VoxByteReader.ReadId(bytes, offset);
            int contentSize = VoxByteReader.ReadInt(bytes, offset + VoxByteReader.INT_SIZE);
            int childrenSize = VoxByteReader.ReadInt(bytes, offset + VoxByteReader.INT_SIZE * 2);

            return new VoxChunk(id, offset + HEADER_SIZE, contentSize, childrenSize);
        }

        /// <summary>Содержимое и дети чанка целиком лежат до <paramref name="end"/>.</summary>
        /// <remarks>
        /// Сумма считается в long: длины приходят из файла, и огромная длина в int переполнялась
        /// в отрицательное число, которое проходило проверку. После неё <see cref="NextOffset"/> безопасен.
        /// </remarks>
        public bool IsInside(int end)
        {
            bool hasValidSizes = ContentSize >= 0 && ChildrenSize >= 0;
            long chunkEnd = (long)ContentStart + ContentSize + ChildrenSize;

            return hasValidSizes && chunkEnd <= end;
        }
    }
}
