using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Mob.Systems
{
    /// <summary>Переводит отложенные self-запросы поведения существа в обычные запросы статусов и лечения.</summary>
    /// <remarks>
    /// Поведение решает после статусов и здоровья, и обычный запрос, оставленный им, сняла бы очистка того же тика
    /// до обработки. Поэтому оно оставляет self-запрос, а здесь, в начале следующего тика, он становится обычным
    /// запросом — его обработают статусы и здоровье этого тика. Источник — само существо: свой статус союзен,
    /// очистка врага его не снимает.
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
                _game.CreateEntity().AddHealRequest(networkId, networkId, missing);
        }
    }
}
