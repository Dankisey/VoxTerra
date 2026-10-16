using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;

namespace _Project.Code.Shared.Combat.Validation
{
    /// <summary>Проверяет список атомарных эффектов и ссылки из них на другие определения.</summary>
    public static class CombatEffectsValidator
    {
        public static void ValidateRequired(
            IReadOnlyList<CombatEffectData> effects,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            if (effects.Count == 0)
                errors.Add(owner + ": список эффектов пуст");

            Validate(effects, owner, knownIds, errors);
        }

        public static void Validate(
            IReadOnlyList<CombatEffectData> effects,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            for (int i = 0; i < effects.Count; i++)
            {
                CombatEffectData effect = effects[i];

                if (effect == null)
                {
                    errors.Add(owner + ": эффект " + i + " потерян или не задан");

                    continue;
                }

                ValidateEffect(effect, i, owner, knownIds, errors);
            }
        }

        /// <summary>
        /// Проверяет ссылку на другое определение: она заполнена и это определение
        /// перечислено в каталоге. Вид пишется в винительном падеже: «ссылка на зону».
        /// </summary>
        /// <remarks>
        /// Ассет вне списков каталога существует в редакторе, но не для сети: по номеру его не найдут.
        /// Снаружи это способность, которая просто ничего не делает.
        /// </remarks>
        public static void ValidateReference(
            CombatDefinition definition,
            string kind,
            string owner,
            Dictionary<ushort, CombatDefinition> knownIds,
            List<string> errors
        )
        {
            if (definition == null)
            {
                errors.Add(owner + ": не задана ссылка на " + kind);

                return;
            }

            if (knownIds.TryGetValue(definition.Id, out CombatDefinition known) == false)
                errors.Add(owner + ": ссылка на " + kind + " " + definition.Id + " не перечислена в каталоге");
            else if (known != definition)
                errors.Add(owner + ": ссылка на " + kind + " " + definition.Id + " ведёт на другой экземпляр вне каталога");
        }

        private static void ValidateEffect(
            CombatEffectData effect,
            int index,
            string owner,
            CombatCatalogKnownIds knownIds,
            List<string> errors
        )
        {
            if (CombatEffectModules.Default.TryGet(effect.GetType(), out CombatEffectModule module) == false)
            {
                errors.Add(owner + ": эффект " + index + " неизвестного типа");

                return;
            }

            module.Validate(effect, index, owner, knownIds, errors, isChargedAction: false);
        }

        public static void ValidateChargedShot(ChargedShotCombatEffectData shot, int index, string owner, CombatCatalogKnownIds knownIds, List<string> errors)
        {
            CombatEffectModules.Default.TryGet(typeof(ChargedShotCombatEffectData), out CombatEffectModule module);
            module.Validate(shot, index, owner, knownIds, errors, isChargedAction: true);
        }
    }
}
