using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;

namespace _Project.Code.Shared.Combat.LastingEffects
{
    /// <summary>Проверка данных одного длящегося эффекта и запись его полей в хэш контента.</summary>
    /// <remarks>Модуль не хранит состояние боя. Применение эффекта остаётся у системы его механики.</remarks>
    public abstract class LastingEffectModule
    {
        public abstract Type DataType { get; }
        public abstract byte HashTag { get; }

        public abstract void Validate(LastingEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors);
        public abstract void WriteFields(CombatContentHashWriter writer, LastingEffectData effect);
    }

    public abstract class LastingEffectModule<T> : LastingEffectModule where T : LastingEffectData
    {
        public sealed override Type DataType => typeof(T);

        public sealed override void Validate(LastingEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            Validate((T)effect, index, owner, knownIds, errors);
        }

        public sealed override void WriteFields(CombatContentHashWriter writer, LastingEffectData effect)
        {
            WriteFields(writer, (T)effect);
        }

        protected abstract void Validate(T effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors);
        protected abstract void WriteFields(CombatContentHashWriter writer, T effect);
    }
}
