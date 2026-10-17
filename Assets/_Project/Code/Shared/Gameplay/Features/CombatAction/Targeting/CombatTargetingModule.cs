using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    /// <summary>Поддержка одного способа выбора: проверка, сверка содержимого и чтение целей.</summary>
    /// <remarks>Модуль не хранит состояние боя; необходимые данные и инфраструктуру передаёт вызывающая система.</remarks>
    public abstract class CombatTargetingModule
    {
        public abstract Type DataType { get; }
        public abstract byte HashTag { get; }
        public virtual bool CanPredictAim => true;

        public abstract void Validate(CombatTargetingData targeting, string owner, List<string> errors);
        public abstract void ValidateInstruction(CombatTargetingData targeting, ActionInstructionData instruction, string owner, CombatCatalogKnownIds knownIds, List<string> errors);
        public abstract void WriteFields(CombatContentHashWriter writer, CombatTargetingData targeting);
        public abstract void Resolve(CombatTargetingData targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets);
        public abstract bool TryGetStrikeVolume(CombatTargetingData targeting, out CombatHitShapeDefinition volume);

        /// <summary>Объём, в котором выбор ищет цели, — у удара и у «целей в объёме»; отладка рисует его как есть.</summary>
        public abstract bool TryGetTargetVolume(CombatTargetingData targeting, out CombatHitShapeDefinition volume);
        public abstract bool TryGetAimReach(CombatTargetingData targeting, out float reach);
    }

    public abstract class CombatTargetingModule<T> : CombatTargetingModule where T : CombatTargetingData
    {
        public sealed override Type DataType => typeof(T);

        public sealed override void Validate(CombatTargetingData targeting, string owner, List<string> errors)
        {
            Validate((T)targeting, owner, errors);
        }

        public sealed override void ValidateInstruction(CombatTargetingData targeting, ActionInstructionData instruction, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            ValidateInstruction((T)targeting, instruction, owner, knownIds, errors);
        }

        public sealed override void WriteFields(CombatContentHashWriter writer, CombatTargetingData targeting)
        {
            WriteFields(writer, (T)targeting);
        }

        public sealed override void Resolve(CombatTargetingData targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
        {
            Resolve((T)targeting, firing, context, candidates, ref targets);
        }

        public sealed override bool TryGetStrikeVolume(CombatTargetingData targeting, out CombatHitShapeDefinition volume)
        {
            return TryGetStrikeVolume((T)targeting, out volume);
        }

        public sealed override bool TryGetAimReach(CombatTargetingData targeting, out float reach)
        {
            return TryGetAimReach((T)targeting, out reach);
        }

        public sealed override bool TryGetTargetVolume(CombatTargetingData targeting, out CombatHitShapeDefinition volume)
        {
            return TryGetTargetVolume((T)targeting, out volume);
        }

        protected abstract void Validate(T targeting, string owner, List<string> errors);
        protected abstract void WriteFields(CombatContentHashWriter writer, T targeting);
        protected abstract void Resolve(T targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets);

        protected virtual void ValidateInstruction(T targeting, ActionInstructionData instruction, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
        }

        protected virtual bool TryGetStrikeVolume(T targeting, out CombatHitShapeDefinition volume)
        {
            volume = null;

            return false;
        }

        /// <remarks>По умолчанию — объём удара: он и есть объём поиска целей.</remarks>
        protected virtual bool TryGetTargetVolume(T targeting, out CombatHitShapeDefinition volume)
        {
            return TryGetStrikeVolume(targeting, out volume);
        }

        protected virtual bool TryGetAimReach(T targeting, out float reach)
        {
            reach = 0f;

            return false;
        }
    }
}
