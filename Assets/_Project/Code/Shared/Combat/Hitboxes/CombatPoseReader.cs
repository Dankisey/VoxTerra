using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Hitboxes
{
    /// <summary>Читает тело из компонентов или записи истории, не выбирая допустимость цели.</summary>
    /// <remarks>Преобразования без собственного состояния общие для сервера и предсказания владельца.</remarks>
    public static class CombatPoseReader
    {
        public static CombatHistoryPose ReadPresentPose(GameEntity target, CombatCatalogData definitions, uint tick)
        {
            CombatHistoryPose pose = ReadBodyAt(target, target.position.Value);
            pose.IsAlive = LivingEntityFinder.IsLiving(target);
            pose.IsInvulnerable = CombatInvulnerability.IsInvulnerable(target, definitions, tick);

            return pose;
        }

        /// <remarks>Косметика владельца читает положение отображаемой цели, а форму и курс — из её зеркала.</remarks>
        public static CombatHistoryPose ReadBodyAt(GameEntity target, float3 feet)
        {
            return new CombatHistoryPose
            {
                NetworkId = target.networkId.Value,
                Position = feet,
                Rotation = BodyHitboxFinder.RotationOf(target),
                Hitbox = BodyHitboxFinder.Of(target),
                IsAlive = LivingEntityFinder.IsLiving(target)
            };
        }

        /// <remarks>Отсутствие истории не меняет время проверки. Защиту нынешнего тела читает потребитель эффекта.</remarks>
        public static bool TryReadPose(GameEntity target, in CombatPoseTime time, out CombatHistoryPose pose)
        {
            if (time.IsPresent)
            {
                pose = ReadBodyAt(target, target.position.Value);

                return true;
            }

            pose = default;
            bool canReadPast = time.History != null && time.History.CanRewindTo(time.ServerTick, time.Tick);

            return canReadPast && time.History.TryGetPose(time.Tick, target.networkId.Value, out pose);
        }
    }
}
