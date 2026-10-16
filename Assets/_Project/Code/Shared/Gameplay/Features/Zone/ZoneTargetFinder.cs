using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.World;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    /// <summary>Кто сейчас стоит в зоне: одна выборка и на вход, и на пребывание.</summary>
    /// <remarks>
    /// Вход и пребывание обязаны видеть одних и тех же: разойдись у них правила, вошедший
    /// получал бы урон пребывания, так и не войдя. Буферы свои, поэтому система создаёт
    /// искателя один раз.
    /// </remarks>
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

        public ZoneTargetFinder(GameContext game, IWorld world)
        {
            _game = game;
            _picker = new CombatTargetPicker(world);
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

        /// <remarks>
        /// Капсула от пола вверх, а не сфера: зона обязана доставать до головы стоящего в ней,
        /// не расширяясь вбок на его рост. Точка постановки — низ, как ступни у персонажа.
        /// </remarks>
        private static CombatHitShape VolumeOf(ZoneDefinition definition, float3 position)
        {
            return CombatHitShape.Capsule(
                position,
                definition.Radius,
                definition.Height,
                WHOLE_VOLUME_INDEX,
                NEUTRAL_DAMAGE_MULTIPLIER
            );
        }
    }
}
