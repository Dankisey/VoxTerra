using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Касание снаряда с телами бойцов там, где они нарисованы, по их реплицированным коробкам попадания.</summary>
    /// <remarks>
    /// Та же математика отрезка, что у серверного судьи (<see cref="CombatHitQuery.TrySweepSphere"/> против
    /// <c>BodyHitbox.AddZonesTo</c>), но тела — видимые: владелец видит цель там же, где по ней судит сервер с
    /// откатом. Стрелок, мёртвые и неуязвимые пропускаются, как у сервера. Это только косметика: стрела
    /// останавливается на теле и ждёт серверного решения, а не создаёт попадание.
    /// </remarks>
    public sealed class VisibleBodyFinder : IProjectileBodyFinder
    {
        private const int INITIAL_CAPACITY = 16;
        private const int ZONES_PER_BODY = 2;
        private const byte FIRST_ZONE = 0;
        private const float ANY_DAMAGE = 1f;
        private const uint NO_BODY = 0u;

        private readonly List<ICombatantView> _views = new List<ICombatantView>(INITIAL_CAPACITY);
        private readonly List<CombatHitShape> _zones = new List<CombatHitShape>(ZONES_PER_BODY);
        private readonly CombatantViews _combatants;
        private readonly GameContext _game;
        private readonly CombatCatalogData _definitions;

        public VisibleBodyFinder(CombatantViews combatants, GameContext game, CombatCatalogData definitions)
        {
            _combatants = combatants;
            _game = game;
            _definitions = definitions;
        }

        public bool TryFindContact(
            float3 start,
            float3 end,
            float radius,
            uint sourceNetworkId,
            uint passedNetworkId,
            uint tick,
            out float3 center,
            out uint bodyNetworkId
        )
        {
            center = end;
            bodyNetworkId = NO_BODY;

            bool canSeeBodies = _combatants != null && _game != null;

            if (canSeeBodies == false)
                return false;

            _combatants.CollectInto(_views);
            bool hasHit = false;
            float earliest = float.MaxValue;

            foreach (ICombatantView view in _views)
            {
                uint networkId = view.IsAlive ? view.NetworkId : NO_BODY;
                bool isSkipped = networkId == NO_BODY || networkId == sourceNetworkId || networkId == passedNetworkId;

                if (isSkipped)
                    continue;

                GameEntity body = LivingEntityFinder.Find(_game, networkId);

                if (IsHittable(body, tick) == false)
                    continue;

                if (TrySweep(start, end, radius, view, body, out CombatSweepHit hit) == false)
                    continue;

                bool isEarlier = hit.Fraction < earliest || (hit.Fraction == earliest && networkId < bodyNetworkId);

                if (isEarlier == false)
                    continue;

                earliest = hit.Fraction;
                bodyNetworkId = networkId;
                hasHit = true;
            }

            if (hasHit)
                center = math.lerp(start, end, earliest);

            return hasHit;
        }

        private bool IsHittable(GameEntity body, uint tick)
        {
            if (body == null)
                return false;

            bool isInvulnerable = _definitions != null && CombatInvulnerability.IsInvulnerable(body, _definitions, tick);

            return isInvulnerable == false;
        }

        private bool TrySweep(float3 start, float3 end, float radius, ICombatantView view, GameEntity body, out CombatSweepHit hit)
        {
            _zones.Clear();
            BodyHitbox hitbox = body.hasBodyHitbox ? body.bodyHitbox.Value : BodyHitbox.Standing(view.Shape.Radius, view.Shape.Height);
            hitbox.AddZonesTo(_zones, view.VisibleFeetPosition, BodyHitboxFinder.RotationOf(body), FIRST_ZONE, ANY_DAMAGE);
            HitboxPose pose = new HitboxPose(view.NetworkId, _zones);

            return CombatHitQuery.TrySweepSphere(start, end, radius, pose, out hit);
        }
    }
}
