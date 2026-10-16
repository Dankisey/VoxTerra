using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    public enum CombatEffectRequestKind : byte
    {
        Target,
        Batch,
        ChargedShot
    }

    /// <summary>Поддержка данных эффекта: каталог, сверка содержимого и выпуск ECS-запроса.</summary>
    /// <remarks>Модуль не меняет состояние цели. Запрос исполняет система соответствующей механики.</remarks>
    public abstract class CombatEffectModule
    {
        public abstract Type DataType { get; }
        public abstract byte HashTag { get; }
        public virtual CombatEffectRequestKind RequestKind => CombatEffectRequestKind.Target;
        public virtual bool UsesDamageFilters => false;

        public abstract void Validate(CombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction);
        public abstract void WriteFields(CombatContentHashWriter writer, CombatEffectData effect);
        public abstract void EmitRequest(GameContext game, CombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId);
        /// <remarks>Запуск занимает номер даже тогда, когда его цель не позволяет предсказать вылет.</remarks>
        public virtual bool TryGetProjectile(CombatEffectData effect, out ProjectileDefinition projectile)
        {
            projectile = null;

            return false;
        }

        public virtual bool TryPredictLaunch(CombatEffectData effect, in ProjectilePredictionContext context, out ProjectileLaunch launch)
        {
            launch = default(ProjectileLaunch);

            return false;
        }
    }

    public abstract class CombatEffectModule<T> : CombatEffectModule where T : CombatEffectData
    {
        public sealed override Type DataType => typeof(T);

        public sealed override void Validate(CombatEffectData effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction)
        {
            Validate((T)effect, index, owner, knownIds, errors, isChargedAction);
        }

        public sealed override void WriteFields(CombatContentHashWriter writer, CombatEffectData effect)
        {
            WriteFields(writer, (T)effect);
        }

        public sealed override void EmitRequest(GameContext game, CombatEffectData effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            EmitRequest(game, (T)effect, context, effectId, targetNetworkId);
        }

        public sealed override bool TryGetProjectile(CombatEffectData effect, out ProjectileDefinition projectile)
        {
            return TryGetProjectile((T)effect, out projectile);
        }

        public sealed override bool TryPredictLaunch(CombatEffectData effect, in ProjectilePredictionContext context, out ProjectileLaunch launch)
        {
            return TryPredictLaunch((T)effect, context, out launch);
        }

        protected abstract void Validate(T effect, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors, bool isChargedAction);
        protected abstract void WriteFields(CombatContentHashWriter writer, T effect);
        protected abstract void EmitRequest(GameContext game, T effect, in CombatEffectContext context, ushort effectId, uint targetNetworkId);

        protected virtual bool TryGetProjectile(T effect, out ProjectileDefinition projectile)
        {
            projectile = null;

            return false;
        }

        protected virtual bool TryPredictLaunch(T effect, in ProjectilePredictionContext context, out ProjectileLaunch launch)
        {
            launch = default(ProjectileLaunch);

            return false;
        }
    }
}
