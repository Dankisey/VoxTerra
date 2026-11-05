namespace _Project.Code.Shared.Characters
{
    public static class CharacterCatalogLimits
    {
        public const int MAIN_SLOT_COUNT = 6;

        public const int MAX_ATTACHMENTS = 8;

        public const float ART_VOXEL_SIZE = 0.0625f;

        public const int MAX_PART_WIDTH_VOXELS = 18;

        public const int MAX_PART_DEPTH_VOXELS = 12;

        public const int MAX_HEAD_DEPTH_VOXELS = 16;

        public const float MAX_PART_WIDTH = MAX_PART_WIDTH_VOXELS * ART_VOXEL_SIZE;

        public const float MAX_PART_DEPTH = MAX_PART_DEPTH_VOXELS * ART_VOXEL_SIZE;

        public const float MAX_HEAD_DEPTH = MAX_HEAD_DEPTH_VOXELS * ART_VOXEL_SIZE;
    }
}
