namespace _Project.Code.Shared.Combat.Hitboxes
{
    public readonly struct WeakSpotJudge
    {
        public bool IsWeakSpot(float zoneDamageMultiplier)
        {
            return zoneDamageMultiplier > 1f;
        }
    }
}
