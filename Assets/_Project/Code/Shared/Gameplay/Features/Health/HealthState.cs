namespace _Project.Code.Shared.Gameplay.Features.Health
{
    public struct HealthState
    {
        public float Current;

        public float Max;

        public uint LastDamagedTick;

        public uint DeathTick;

        public uint RespawnAtTick;

        public bool IsDead;
    }
}
