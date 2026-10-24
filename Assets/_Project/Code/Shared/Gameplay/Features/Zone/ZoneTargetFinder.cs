using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.World;
using Entitas;
using Unity.Mathematics;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    public sealed class ZoneTargetFinder
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const uint NO_OWNER = 0u;
        private const byte WHOLE_VOLUME_INDEX = 0;
        private const float NEUTRAL_DAMAGE_MULTIPLIER = 1f;

        private readonly GameContext _game;
        private readonly CombatTargetPicker _picker;
        private readonly IGroup<GameEntity> _candidates;
        private readonly List<GameEntity> _candidateBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly TeamRelation _teamRelation;

        public ZoneTargetFinder(GameContext game, IWorld world,
            CombatHitQuery combatHitQueryDependency,
            CombatPoseGeometry combatPoseGeometryDependency,
            CombatPoseReader combatPoseReaderDependency,
            TeamRelation teamRelationDependency
        )
        {
            _combatHitQuery = combatHitQueryDependency;
            _combatPoseGeometry = combatPoseGeometryDependency;
            _combatPoseReader = combatPoseReaderDependency;
            _teamRelation = teamRelationDependency;
            _game = game;
            _picker = new CombatTargetPicker(world,
                combatHitQueryDependency: _combatHitQuery,
                combatPoseGeometryDependency: _combatPoseGeometry,
                combatPoseReaderDependency: _combatPoseReader,
                teamRelationDependency: _teamRelation
            );
            _candidates = game.GetGroup(
                GameMatcher.AllOf(
                    GameMatcher.NetworkId,
                    GameMatcher.Position,
                    GameMatcher.CapsuleShape,
                    GameMatcher.Health
                ).NoneOf(GameMatcher.Dead)
            );
        }

        public AbilityTargetBuffer FindInside(GameEntity zone, ZoneDefinition definition)
        {
            ZoneComponent state = zone.zone;
            float3 position = zone.position.Value;
            GameEntity owner = OwnerOf(state);
            CombatHitShape volume = VolumeOf(definition, position);
            List<GameEntity> candidates = _candidates.GetEntities(_candidateBuffer);

            AbilityTargetBuffer inside = default(AbilityTargetBuffer);
            inside.Point = position;
            inside.Direction = math.up();

            _picker.Pick(
                volume,
                owner,
                state.OwnerNetworkId,
                definition.Side,
                definition.AffectsOwner,
                definition.MaxTargets,
                candidates,
                ref inside
            );

            return inside;
        }

        private GameEntity OwnerOf(ZoneComponent state)
        {
            return state.OwnerNetworkId == NO_OWNER ? null : _game.GetEntityWithNetworkId(state.OwnerNetworkId);
        }

        private CombatHitShape VolumeOf(ZoneDefinition definition, float3 position)
        {
            return new CombatHitShape(
                position,
                definition.Radius,
                definition.Height,
                WHOLE_VOLUME_INDEX,
                NEUTRAL_DAMAGE_MULTIPLIER
            );
        }
    }
}
