using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Net
{
    /// <summary>Кладёт в сущность то, что приехало синхронизируемыми полями моста.</summary>
    /// <remarks>
    /// Серверная сущность всё это уже получила от фабрики, и повторная запись ничего не меняет;
    /// зеркало клиента создаётся раньше, чем приезжают поля, и получает их только отсюда.
    /// </remarks>
    internal static class SyncedFieldWriter
    {
        /// <remarks>
        /// Ноль не ставится никогда: у <c>NetworkId</c> первичный индекс, и второе зеркало
        /// с тем же нулём уронило бы контекст.
        /// </remarks>
        public static void WriteNetworkId(GameEntity entity, uint networkId)
        {
            if (networkId == 0u || IsAlive(entity) == false)
                return;

            if (entity.hasNetworkId == false)
            {
                entity.AddNetworkId(networkId);

                return;
            }

            if (entity.networkId.Value != networkId)
                entity.ReplaceNetworkId(networkId);
        }

        public static void WriteAbilityLoadout(GameEntity entity, AbilityLoadout loadout)
        {
            if (IsAlive(entity) == false)
                return;

            if (entity.hasAbilityLoadout == false)
            {
                entity.AddAbilityLoadout(loadout.FirstId, loadout.SecondId, loadout.ThirdId);

                return;
            }

            entity.ReplaceAbilityLoadout(loadout.FirstId, loadout.SecondId, loadout.ThirdId);
        }

        /// <remarks>
        /// Только в зеркало клиента: у серверной сущности — и у той, что видит хост, — есть сами
        /// статы, и копия рядом с ними была бы вторым источником того же числа.
        /// </remarks>
        public static void WriteDamageMultipliers(GameEntity entity, float dealtMultiplier, float takenMultiplier)
        {
            bool isClientMirror = IsAlive(entity) && entity.isClientMirror;

            if (isClientMirror == false)
                return;

            entity.ReplaceSyncedDamageMultipliers(dealtMultiplier, takenMultiplier);
        }

        /// <remarks>До приезда габаритов высота нулевая, и класть такую коробку в сущность нельзя.</remarks>
        public static void WriteBody(GameEntity entity, MovementBody body)
        {
            bool isBodyMissing = body.Height <= 0f;

            if (IsAlive(entity) == false || isBodyMissing)
                return;

            entity.ReplaceCapsuleShape(body.Radius, body.Height);
            entity.ReplaceJumpSpeed(body.JumpSpeed);
            WriteBaseMoveSpeed(entity, body.Speed);
        }

        /// <remarks>
        /// Скорость ложится в базу статов, а не прямо в движение: владелец числа — статы.
        /// У предсказывающего клиента систем нет и резолвер не отработает, поэтому там
        /// присланная скорость сразу становится текущей — дальше её уточнит снимок.
        /// </remarks>
        private static void WriteBaseMoveSpeed(GameEntity entity, float speed)
        {
            if (entity.hasCombatStats)
            {
                CombatStatBuffer stats = entity.combatStats.Value;
                stats.SetBase(CombatStatKind.MoveSpeed, speed);
                entity.ReplaceCombatStats(stats);
                entity.isCombatStatsDirty = true;
            }

            bool hasNoCurrentSpeed = entity.hasMoveSpeed == false || entity.moveSpeed.Value <= 0f;

            if (hasNoCurrentSpeed)
                entity.ReplaceMoveSpeed(speed);
        }

        private static bool IsAlive(GameEntity entity)
        {
            return entity != null && entity.isEnabled;
        }
    }
}
