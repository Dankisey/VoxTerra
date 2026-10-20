using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    /// <remarks>Хватает исполнитель, цель инструкции не читается: кого схватить, решает досягаемость его руки.</remarks>
    public sealed class GrabPackMemberEffectModule : CombatEffectModule<GrabPackMemberCombatEffectData>
    {
        private const byte HASH_TAG = 18;

        public override byte HashTag => HASH_TAG;

        protected override void Validate(GrabPackMemberCombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            if (effect.Reach <= 0f)
                errors.Add(owner + ": досягаемость захвата " + index + " должна быть положительной");

            if (effect.ReachTicks < 0)
                errors.Add(owner + ": рука захвата " + index + " не может тянуться меньше нуля тиков");

            if (effect.LiftTicks <= 0)
                errors.Add(owner + ": подъём захвата " + index + " должен длиться хотя бы тик");

            CombatEffectsValidator.ValidateReference(effect.EmptyHandAction, "действие пустой руки", owner, knownIds.Actions, errors);
        }

        protected override void WriteFields(CombatContentHashWriter writer, GrabPackMemberCombatEffectData effect)
        {
            writer.AddFloat(effect.Reach);
            writer.AddFloat(effect.HandPoint.x);
            writer.AddFloat(effect.HandPoint.y);
            writer.AddFloat(effect.HandPoint.z);
            writer.AddFloat(effect.HoldPoint.x);
            writer.AddFloat(effect.HoldPoint.y);
            writer.AddFloat(effect.HoldPoint.z);
            writer.AddInt(effect.ReachTicks);
            writer.AddInt(effect.LiftTicks);
            writer.AddDefinition(effect.EmptyHandAction);
        }

        protected override void EmitRequest(GameContext game, GrabPackMemberCombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            game.CreateEntity().AddGrabBodyRequest(
                context.SourceNetworkId,
                effect.Reach,
                effect.HandPoint,
                effect.HoldPoint,
                effect.ReachTicks,
                effect.LiftTicks,
                CombatDefinition.IdOf(effect.EmptyHandAction)
            );
        }
    }
}
