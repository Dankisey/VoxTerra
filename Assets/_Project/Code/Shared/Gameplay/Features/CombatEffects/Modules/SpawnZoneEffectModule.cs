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

        public override byte HashTag => HASH_TAG;
        public override CombatEffectRequestKind RequestKind => CombatEffectRequestKind.Batch;

        protected override void Validate(SpawnZoneCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            CombatEffectsValidator.ValidateReference(effect.Zone, "зону", owner, knownIds.Zones, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, SpawnZoneCombatEffectData effect)
        {
            writer.AddDefinition(effect.Zone);
        }

        protected override void EmitRequest(GameContext game, SpawnZoneCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            ushort zoneId = CombatDefinition.IdOf(effect.Zone);
            game.CreateEntity().AddZoneSpawnRequest(zoneId, context.SourceNetworkId, context.Origin, context.Potency, context.Tick);
        }
    }
}
