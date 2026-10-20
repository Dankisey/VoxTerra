using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules
{
    /// <summary>Явная регистрация поддержки атомарных эффектов без поиска типов в игровом тике.</summary>
    /// <remarks>Default содержит только неизменяемую инфраструктуру типов; состояние боя остаётся в ECS.</remarks>
    public sealed class CombatEffectModules
    {
        private static readonly CombatEffectModules _default = new(
            new DamageEffectModule(),
            new HealEffectModule(),
            new PercentHealEffectModule(),
            new ApplyStatusEffectModule(),
            new SpawnProjectileEffectModule(),
            new SpawnZoneEffectModule(),
            new KnockbackEffectModule(),
            new StaggerEffectModule(),
            new DispelStatusEffectModule(),
            new CleanseEffectModule(),
            new ChargedShotEffectModule(),
            new GrabPackMemberEffectModule(),
            new ThrowHeldBodyEffectModule()
        );

        private readonly Dictionary<Type, CombatEffectModule> _modules = new();

        public CombatEffectModules(params CombatEffectModule[] modules)
        {
            HashSet<byte> hashTags = new();

            foreach (CombatEffectModule module in modules)
            {
                if (module == null)
                    throw new ArgumentException("An effect module is missing.", nameof(modules));

                if (_modules.TryAdd(module.DataType, module) == false)
                    throw new ArgumentException($"Duplicate effect module: {module.DataType.Name}", nameof(modules));

                bool hasValidTag = module.HashTag != 0 && hashTags.Add(module.HashTag);

                if (hasValidTag == false)
                    throw new ArgumentException($"Invalid or duplicate effect hash tag: {module.HashTag}", nameof(modules));
            }
        }

        public static CombatEffectModules Default => _default;

        public bool TryGet(Type dataType, out CombatEffectModule module)
        {
            return _modules.TryGetValue(dataType, out module);
        }
    }
}
