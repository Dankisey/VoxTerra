using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    public readonly struct MobSpawn
    {
        public const uint NO_PACK = 0u;

        public readonly float3 Feet;

        public readonly float Yaw;

        public readonly uint PackId;

        public readonly bool HasHome;

        public readonly bool IsLeader;

        private MobSpawn(float3 feet, float yaw, uint packId, bool hasHome, bool isLeader)
        {
            Feet = feet;
            Yaw = yaw;
            PackId = packId;
            HasHome = hasHome;
            IsLeader = isLeader;
        }

        public static MobSpawn At(float3 feet, float yaw)
        {
            return new MobSpawn(feet, yaw, NO_PACK, false, false);
        }

        public MobSpawn WithPack(uint packId)
        {
            return new MobSpawn(Feet, Yaw, packId, HasHome, IsLeader);
        }

        public MobSpawn WithHome()
        {
            return new MobSpawn(Feet, Yaw, PackId, true, IsLeader);
        }

        public MobSpawn WithLeader()
        {
            return new MobSpawn(Feet, Yaw, PackId, HasHome, true);
        }
    }
}
