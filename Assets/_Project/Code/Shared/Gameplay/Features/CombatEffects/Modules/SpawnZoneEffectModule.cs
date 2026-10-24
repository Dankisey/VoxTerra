using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class SpawnZoneEffectModule : CombatEffectModule<SpawnZoneCombatEffectData>
    {
        private const byte HASH_TAG = 11;
        private readonly CombatReferenceValidator _combatReferenceValidator;

        public SpawnZoneEffectModule(CombatReferenceValidator combatReferenceValidatorDependency)
        {
            _combatReferenceValidator = combatReferenceValidatorDependency;
        }

        public override byte HashTag => HASH_TAG;
        public override CombatEffectRequestKind RequestKind => CombatEffectRequestKind.Batch;

        protected override void Validate(SpawnZoneCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            _combatReferenceValidator.ValidateReference(effect.Zone, "zone", owner, knownIds.Zones, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, SpawnZoneCombatEffectData effect)
        {
            writer.AddDefinition(effect.Zone);
        }

        protected override void EmitRequest(GameContext game, SpawnZoneCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            ushort zoneId = default(CombatDefinitionIdReader).IdOf(effect.Zone);
            game.CreateEntity().AddZoneSpawnRequest(zoneId, context.SourceNetworkId, context.Origin, context.Potency, context.Tick);
        }
    }
}
