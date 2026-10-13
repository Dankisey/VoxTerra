using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.Health;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Mob.Systems
{
    /// <remarks>
    /// Поведение решает после статусов и здоровья, и его обычный запрос сняла бы очистка того же тика.
    /// Источник — само существо: свой статус союзен, очистка врага его не снимает.
    /// </remarks>
    public sealed class RequestMobStatusesAndHealsSystem : IteratingSystem
    {
        private const float FULL_POTENCY = 1f;
        private const ushort NO_STATUS = 0;

        private readonly GameContext _game;

        public RequestMobStatusesAndHealsSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.NetworkId)
                .AnyOf(GameMatcher.MobStatusSelfRequest, GameMatcher.MobFullHealSelfRequest)
            )
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity mob)
        {
            uint networkId = mob.networkId.Value;

            if (mob.hasMobStatusSelfRequest)
            {
                RequestStatuses(networkId, mob.mobStatusSelfRequest);
                mob.RemoveMobStatusSelfRequest();
            }

            if (mob.isMobFullHealSelfRequest)
            {
                RequestFullHeal(mob, networkId);
                mob.isMobFullHealSelfRequest = false;
            }
        }

        private void RequestStatuses(uint networkId, MobStatusSelfRequestComponent request)
        {
            uint tick = (uint)_game.simulationTick.Value;

            if (request.DispelStatusId != NO_STATUS)
                _game.CreateEntity().AddStatusDispelRequest(networkId, request.DispelStatusId);

            if (request.ApplyStatusId != NO_STATUS)
                _game.CreateEntity().AddStatusApplyRequest(networkId, networkId, request.ApplyStatusId, FULL_POTENCY, tick);
        }

        private void RequestFullHeal(GameEntity mob, uint networkId)
        {
            if (mob.hasHealth == false)
            {
                Debug.LogError($"У моба {networkId} нет здоровья, лечить нечего");

                return;
            }

            float missing = mob.health.Max - mob.health.Current;

            if (missing > 0f)
                _game.CreateEntity().AddHealRequest(networkId, networkId, missing, HealAmountKind.Absolute);
        }
    }
}
