namespace _Project.Code.Editor.Vox
{
    public readonly struct VoxChunk
    {
        public const int HEADER_SIZE = 12;

        public readonly string Id;
        public readonly int ContentStart;
        public readonly int ContentSize;
        public readonly int ChildrenSize;

        internal VoxChunk(string id, int contentStart, int contentSize, int childrenSize)
        {
            Id = id;
            ContentStart = contentStart;
            ContentSize = contentSize;
            ChildrenSize = childrenSize;
        }

        public int ChildrenStart => ContentStart + ContentSize;
        public int NextOffset => ChildrenStart + ChildrenSize;

        public bool IsInside(int end)
        {
            bool hasValidSizes = ContentSize >= 0 && ChildrenSize >= 0;
            long chunkEnd = (long)ContentStart + ContentSize + ChildrenSize;

            return hasValidSizes && chunkEnd <= end;
        }
    }
}
