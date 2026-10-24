using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Validation;

namespace _Project.Code.Shared.Combat.LastingEffects
{
    public sealed class LastingEffectModules
    {
        private readonly Dictionary<Type, LastingEffectModule> _modules = new();
        private readonly CombatReferenceValidator _combatReferenceValidator;
        [Zenject.Inject]
        public LastingEffectModules(CombatReferenceValidator combatReferenceValidatorDependency) : this(
            new ModifyStatLastingEffectModule(combatReferenceValidatorDependency: combatReferenceValidatorDependency),
            new InvulnerabilityLastingEffectModule(),
            new InvisibilityLastingEffectModule(),
            new ParryWindowLastingEffectModule(combatReferenceValidatorDependency: combatReferenceValidatorDependency),
            new LifestealLastingEffectModule()
        )
        {
            _combatReferenceValidator = combatReferenceValidatorDependency;
        }

        public LastingEffectModules(params LastingEffectModule[] modules)
        {
            if (modules == null)
                throw new ArgumentNullException(nameof(modules));

            HashSet<byte> tags = new();

            foreach (LastingEffectModule module in modules)
            {
                if (module == null)
                    throw new ArgumentException("A lasting effect module is missing.", nameof(modules));

                if (_modules.TryAdd(module.DataType, module) == false)
                    throw new ArgumentException($"Duplicate lasting effect module: {module.DataType.Name}", nameof(modules));

                bool hasValidTag = module.HashTag != 0 && tags.Add(module.HashTag);

                if (hasValidTag == false)
                    throw new ArgumentException($"Invalid or duplicate lasting effect hash tag: {module.HashTag}", nameof(modules));
            }
        }

        public bool TryGet(Type dataType, out LastingEffectModule module)
        {
            return _modules.TryGetValue(dataType, out module);
        }
    }
}
