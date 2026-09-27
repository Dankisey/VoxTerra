namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    /// <remarks>
    /// От порядка зон зависит порядок созданных запросов урона, поэтому он обязан совпадать
    /// на сервере и при переигрывании. Сначала поставленные раньше, равные разводит позиция.
    /// </remarks>
    public static class ZoneFiringOrder
    {
        public static int Compare(GameEntity left, GameEntity right)
        {
            int byExpiry = left.zone.ExpiresAtTick.CompareTo(right.zone.ExpiresAtTick);

            if (byExpiry != 0)
                return byExpiry;

            int byX = left.position.Value.x.CompareTo(right.position.Value.x);

            if (byX != 0)
                return byX;

            int byY = left.position.Value.y.CompareTo(right.position.Value.y);

            if (byY != 0)
                return byY;

            return left.position.Value.z.CompareTo(right.position.Value.z);
        }
    }
}
