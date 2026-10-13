using System.Collections.Generic;
using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class SpawnProjectileEffectModule : CombatEffectModule<SpawnProjectileCombatEffectData>
    {
        private const byte HASH_TAG = 5;

        public override byte HashTag => HASH_TAG;
        public override CombatEffectRequestKind RequestKind => CombatEffectRequestKind.Batch;

        protected override void Validate(SpawnProjectileCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            CombatEffectsValidator.ValidateReference(effect.Projectile, "снаряд", owner, knownIds.Projectiles, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, SpawnProjectileCombatEffectData effect)
        {
            writer.AddDefinition(effect.Projectile);
        }

        protected override void EmitRequest(GameContext game, SpawnProjectileCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            ushort projectileId = CombatDefinition.IdOf(effect.Projectile);
            game.CreateEntity().AddProjectileSpawnRequest(projectileId, context.SourceNetworkId, context.Origin, context.Direction, context.Potency, context.Tick);
        }
    }
}
