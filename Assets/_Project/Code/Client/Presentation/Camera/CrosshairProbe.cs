using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Camera
{
    // Use command axes so camera recoil cannot change the server-validated aim ray.
    public sealed class CrosshairProbe
    {
        private const int INITIAL_CAPACITY = 16;
        private const float MIN_DISTANCE = 0.0001f;

        private readonly List<VisibleCharacter> _characters = new(INITIAL_CAPACITY);
        private readonly List<ICombatantView> _combatants = new(INITIAL_CAPACITY);
        private readonly CrosshairTargetFinder _targets = new();
        private readonly Comparison<VisibleCharacter> _byNetworkId = (left, right) => left.NetworkId.CompareTo(right.NetworkId);
        private readonly IWorld _world;
        private readonly CombatantViews _views;
        private readonly GameContext _game;

        public CrosshairProbe(IWorld world, CombatantViews views, GameContext game)
        {
            _world = world;
            _views = views;
            _game = game;
        }

        public CrosshairAim Probe(float3 cameraPosition, float yaw, float pitch)
        {
            bool hasCamera = math.lengthsq(cameraPosition) > MIN_DISTANCE;

            if (hasCamera == false)
                return CrosshairAim.None;

            CombatAimRay ray = new CombatAimRay(cameraPosition, LookDirection.Of(yaw, pitch));
            CollectVisibleCharacters();

            return _targets.Find(_world, ray, ClaimedAimPoint.MAX_PROBE_DISTANCE, _characters);
        }

        private void CollectVisibleCharacters()
        {
            _characters.Clear();
            _views.CollectInto(_combatants);

            foreach (ICombatantView view in _combatants)
            {
                if (IsOtherLivingCharacter(view) == false)
                    continue;

                GameEntity entity = _game.GetEntityWithNetworkId(view.NetworkId);
                float3 feet = view.VisibleFeetPosition;
                BodyHitbox hitbox = HitboxOf(entity, view.Shape);
                _characters.Add(new VisibleCharacter(view.NetworkId, hitbox, feet, BodyHitboxFinder.RotationOf(entity)));
            }

            _characters.Sort(_byNetworkId);
        }

        private static BodyHitbox HitboxOf(GameEntity entity, MovementBody shape)
        {
            return entity != null && entity.hasBodyHitbox ? entity.bodyHitbox.Value : BodyHitbox.Standing(shape.Radius, shape.Height);
        }

        private bool IsOtherLivingCharacter(ICombatantView view)
        {
            bool isShown = view.ExistsInScene && view.IsOwner == false && LivingEntityFinder.Find(_game, view.NetworkId) != null;
            bool hasIdentity = view.NetworkId != CrosshairAim.NO_TARGET;
            bool hasShape = view.Shape.Height > MIN_DISTANCE;

            return isShown && hasIdentity && hasShape;
        }
    }
}
