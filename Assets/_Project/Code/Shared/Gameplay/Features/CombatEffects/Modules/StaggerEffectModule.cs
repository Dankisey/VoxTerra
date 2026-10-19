using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public sealed class StaggerEffectModule : CombatEffectModule<StaggerCombatEffectData>
    {
        private const byte HASH_TAG = 7;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(StaggerCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            if (effect.DurationTicks <= 0)
                errors.Add(owner + ": длительность stagger " + index + " должна быть положительной");
        }

        protected override void WriteFields(CombatContentHashWriter writer, StaggerCombatEffectData effect)
        {
            writer.AddInt(effect.DurationTicks);
        }

        protected override void EmitRequest(GameContext game, StaggerCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            game.CreateEntity().AddStaggerRequest(targetNetworkId, context.SourceNetworkId, effect.DurationTicks);
        }
    }
}
