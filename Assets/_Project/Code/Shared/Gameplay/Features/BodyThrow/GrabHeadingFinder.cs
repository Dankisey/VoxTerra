using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.BodyThrow
{
    public sealed class GrabHeadingFinder
    {
        private readonly GameContext _game;
        private readonly CombatCatalogData _definitions;
        private readonly MovementStep _movementStep;
        private readonly GrabActionFinder _grabActionFinder;

        public GrabHeadingFinder(GameContext game, CombatCatalogData definitions,
            MovementStep movementStepDependency,
            GrabActionFinder grabActionFinderDependency
        )
        {
            _grabActionFinder = grabActionFinderDependency;
            _movementStep = movementStepDependency;
            _game = game;
            _definitions = definitions;
        }

        public bool TryGetHeading(GameEntity holder, out float3 heading)
        {
            heading = float3.zero;

            if (holder.hasHoldingBody == false || holder.hasCombatActionState == false || holder.hasPosition == false)
                return false;

            uint tick = (uint)_game.simulationTick.Value;
            GameEntity body = _game.GetEntityWithNetworkId(holder.holdingBody.BodyNetworkId);
            bool isWaitingForHand = body != null
                && body.hasHeldBody
                && body.hasPosition
                && body.heldBody.HolderNetworkId == holder.networkId.Value
                && (int)(body.heldBody.GrabbedAtTick - tick) > 0;

            if (isWaitingForHand == false)
                return false;

            CombatActionDefinition action = _definitions.ActionById(holder.combatActionState.Value.DefinitionId);

            if (_grabActionFinder.TryGetGrab(action, out GrabPackMemberCombatEffectData grab) == false)
                return false;

            float3 toBody = body.position.Value - holder.position.Value;
            toBody.y = 0f;
            float3 toHand = new float3(grab.HandPoint.x, 0f, grab.HandPoint.z);

            if (_movementStep.HasMoveDirection(toBody) == false || _movementStep.HasMoveDirection(toHand) == false)
                return false;

            quaternion facingBody = quaternion.LookRotationSafe(toBody, math.up());
            quaternion handFromForward = quaternion.LookRotationSafe(toHand, math.up());
            quaternion bodyUnderHand = math.mul(facingBody, math.inverse(handFromForward));
            heading = math.mul(bodyUnderHand, math.forward());

            return true;
        }
    }
}
