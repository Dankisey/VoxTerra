using System.Collections.Generic;
using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Проверяет, что каждый вид существа собран и его атака существует в боевом каталоге.</summary>
    /// <remarks>
    /// Атака, которой нет в каталоге, для игры не существует: по номеру из состояния действия её
    /// не найдёт ни сервер, ни клиент, и существо молча не будет бить.
    /// </remarks>
    public static class MobSettingsValidator
    {
        private const ushort NO_ID = 0;

        public static bool TryValidate(MobSettings settings, CombatCatalogData definitions, List<string> errors)
        {
            int errorCountBefore = errors.Count;

            if (settings == null)
            {
                errors.Add("Настройки мобов не заданы");

                return false;
            }

            HashSet<ushort> ids = new HashSet<ushort>();

            foreach (MobSpeciesDefinition species in settings.Species)
                Validate(species, definitions, ids, errors);

            return errors.Count == errorCountBefore;
        }

        private static void Validate(MobSpeciesDefinition species, CombatCatalogData definitions, HashSet<ushort> ids, List<string> errors)
        {
            if (species == null)
            {
                errors.Add("Вид существа потерян или не задан");

                return;
            }

            string owner = "Вид существа " + species.Id;

            if (species.Id == NO_ID)
                errors.Add(owner + ": номер ноль зарезервирован под «вида нет»");
            else if (ids.Add(species.Id) == false)
                errors.Add(owner + ": номер повторяется");

            ValidateFlight(species, owner, errors);

            if (species.PathSettings == null)
                errors.Add(owner + ": настройки пути не заданы — существо не найдёт дорогу");

            if (species.Attack == null)
            {
                errors.Add(owner + ": атака не задана");

                return;
            }

            bool isAttackKnown = definitions != null && definitions.ActionById(species.Attack.Id) == species.Attack;

            if (isAttackKnown == false)
                errors.Add(owner + ": атаки " + species.Attack.Id + " нет в боевом каталоге");
        }

        private static void ValidateFlight(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            bool isKnownLocomotion = species.Locomotion == MobLocomotion.Ground || species.Locomotion == MobLocomotion.Flying;

            if (isKnownLocomotion == false)
                errors.Add(owner + ": неизвестный способ передвижения");

            if (species.IsFlying == false)
                return;

            if (IsPositiveFinite(species.HoverHeight) == false)
                errors.Add(owner + ": высота появления в полёте должна быть положительным конечным числом");

            if (IsPositiveFinite(species.VerticalSpeed) == false)
                errors.Add(owner + ": вертикальная скорость полёта должна быть положительным конечным числом");

            if (IsPositiveFinite(species.VerticalAcceleration) == false)
                errors.Add(owner + ": вертикальное ускорение полёта должно быть положительным конечным числом");
        }

        private static bool IsPositiveFinite(float value)
        {
            return value > 0f && value < float.PositiveInfinity;
        }
    }
}
