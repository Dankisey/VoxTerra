using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>
    /// Проверка вида существа: все ссылки на месте, части висят на существующих костях,
    /// а походки знают ровно столько ног, сколько их у арматуры.
    /// </summary>
    /// <remarks>
    /// Ни одна из этих ошибок не ломает сборку громко. Часть на несуществующей кости просто
    /// не появляется, а походка с лишней ногой ставит стопу на чужое место — и выглядит это
    /// как ошибка шагателя. Поэтому проверка зовётся и тестом на настоящем ассете,
    /// и отладочным водителем перед спавном.
    /// </remarks>
    public static class CreatureSpeciesValidation
    {
        public static bool TryValidate(CreatureSpecies species, List<string> errors)
        {
            int countBefore = errors.Count;

            if (species == null)
            {
                errors.Add("Вид существа: пустая ссылка");

                return false;
            }

            string title = "Вид " + species.SpeciesName;

            if (species.Model == null)
                errors.Add(title + ": не задана модель арматуры");

            if (species.Animation == null || species.Animation.Legs == null)
                errors.Add(title + ": не заданы настройки ног");

            if (species.Rig == null)
            {
                errors.Add(title + ": не задано описание арматуры");

                return false;
            }

            CreatureRigValidation.TryValidateRig(species.Rig, errors);
            ValidateParts(species, title, errors);
            ValidateGaits(species, title, errors);

            return errors.Count == countBefore;
        }

        /// <summary>Сколько ног у арматуры: столько фаз обязана знать каждая походка.</summary>
        public static int LegCountOf(CreatureRigDefinition rig)
        {
            int count = 0;

            for (int i = 0; i < rig.Limbs.Count; i++)
            {
                if (rig.Limbs[i].Kind == CreatureLimbKind.Leg)
                    count++;
            }

            return count;
        }

        private static void ValidateParts(CreatureSpecies species, string title, List<string> errors)
        {
            for (int i = 0; i < species.Parts.Count; i++)
            {
                CreaturePart part = species.Parts[i];

                if (part.Mesh == null)
                    errors.Add(title + ", часть " + part.Name + ": не задан меш");

                if (species.Rig.HasSlot(part.Bone) == false)
                    errors.Add(title + ", часть " + part.Name + ": кости " + part.Bone + " у арматуры нет");
            }
        }

        private static void ValidateGaits(CreatureSpecies species, string title, List<string> errors)
        {
            int legCount = LegCountOf(species.Rig);

            if (species.Gaits == null || species.Gaits.Count == 0)
            {
                errors.Add(title + ": нет ни одной походки");

                return;
            }

            float previousSpeed = -1f;

            for (int i = 0; i < species.Gaits.Count; i++)
            {
                Gait gait = species.Gaits[i];

                if (gait.Phases.Count != legCount)
                    errors.Add(title + ", походка " + gait.Name + ": фаз " + gait.Phases.Count + ", а ног " + legCount);

                if (gait.MaxLegsInAir >= legCount && legCount > 2)
                    errors.Add(title + ", походка " + gait.Name + ": в воздухе разрешены все ноги разом");

                if (gait.MinSpeed <= previousSpeed)
                    errors.Add(title + ", походка " + gait.Name + ": пороги скорости обязаны расти от медленной к быстрой");

                for (int leg = 0; leg < gait.Phases.Count; leg++)
                {
                    if (gait.Phases[leg] < 0f || gait.Phases[leg] >= 1f)
                        errors.Add(title + ", походка " + gait.Name + ": фаза ноги " + leg + " вне отрезка [0, 1)");
                }

                previousSpeed = gait.MinSpeed;
            }
        }
    }
}
