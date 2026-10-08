using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Проверяет вид существа: ссылки на месте, части на существующих костях, у походок столько ног, сколько у арматуры, у крыльев есть взмах.</summary>
    /// <remarks>
    /// Ни одна из этих ошибок не ломает сборку громко: часть на чужой кости просто не появляется,
    /// а лишняя нога в походке выглядит ошибкой шагателя. Зовут его тест на настоящем ассете
    /// и отладочный водитель перед спавном.
    /// </remarks>
    public static class CreatureSpeciesValidator
    {
        private const float NO_PREVIOUS_SPEED = -1f;
        private const float PHASE_START = 0f;
        private const float PHASE_END = 1f;
        private const int BIPED_LEG_COUNT = 2;

        public static bool TryValidate(CreatureSpecies species, List<string> errors)
        {
            if (species == null)
            {
                errors.Add("Вид существа: пустая ссылка");

                return false;
            }

            int errorCountBefore = errors.Count;
            string title = "Вид " + species.SpeciesName;
            bool hasLegSettings = species.Animation != null && species.Animation.Legs != null;

            if (species.Model == null)
                errors.Add(title + ": не задана модель арматуры");

            if (hasLegSettings == false)
                errors.Add(title + ": не заданы настройки ног");

            if (species.Rig == null)
            {
                errors.Add(title + ": не задано описание арматуры");

                return false;
            }

            CreatureRigValidator.TryValidateRig(species.Rig, errors);
            ValidateParts(species, title, errors);
            ValidateGaits(species, title, errors);
            ValidateWings(species, title, errors);

            return errors.Count == errorCountBefore;
        }

        private static void ValidateParts(CreatureSpecies species, string title, List<string> errors)
        {
            int fittedTorsos = 0;

            foreach (CreaturePart part in species.Parts)
            {
                string partTitle = title + ", часть " + part.Name;

                if (part.Mesh == null)
                    errors.Add(partTitle + ": не задан меш");

                if (species.Rig.HasSlot(part.Bone) == false)
                    errors.Add(partTitle + ": кости " + part.Bone + " у арматуры нет");

                if (part.Binding == CreaturePartBinding.FittedHumanoidTorso)
                {
                    fittedTorsos++;
                    bool hasTorsoBones = part.Bone == CreatureBone.Hips && species.Rig.HasSlot(CreatureBone.UpperChest);

                    if (hasTorsoBones == false)
                        errors.Add(partTitle + ": цельному гуманоидному торсу нужны Hips и UpperChest");

                    bool hasBoneOffset = part.Offset != UnityEngine.Vector3.zero || part.Rotation != UnityEngine.Vector3.zero;

                    if (hasBoneOffset)
                        errors.Add(partTitle + ": цельный торс задаётся от Hips без смещения и поворота кости");
                }
                else if (part.Binding != CreaturePartBinding.Bone)
                    errors.Add(partTitle + ": неизвестное крепление части");
            }

            if (fittedTorsos > 1)
                errors.Add(title + ": цельный гуманоидный торс должен быть один");
        }

        /// <remarks>Крылья без настроек взмаха просто висят расправленными, а настройки без крыльев не делают ничего.</remarks>
        private static void ValidateWings(CreatureSpecies species, string title, List<string> errors)
        {
            bool hasWingLimbs = CreatureAssembler.WingsOf(species.Rig).Count > 0;
            bool hasWingSettings = species.Wings != null;

            if (hasWingLimbs && hasWingSettings == false)
                errors.Add(title + ": у арматуры есть крылья, а настроек взмаха нет");

            if (hasWingSettings && hasWingLimbs == false)
                errors.Add(title + ": заданы настройки взмаха, а крыльев у арматуры нет");
        }

        private static void ValidateGaits(CreatureSpecies species, string title, List<string> errors)
        {
            int legCount = CreatureLegLayout.LegsOf(species.Rig).Count;
            bool hasGaits = species.Gaits != null && species.Gaits.Count > 0;

            if (hasGaits == false)
            {
                errors.Add(title + ": нет ни одной походки");

                return;
            }

            float previousSpeed = NO_PREVIOUS_SPEED;

            for (int index = 0; index < species.Gaits.Count; index++)
            {
                Gait gait = species.Gaits[index];

                ValidateGait(gait, legCount, previousSpeed, title + ", походка " + gait.Name, errors);
                previousSpeed = gait.MinSpeed;
            }
        }

        private static void ValidateGait(Gait gait, int legCount, float previousSpeed, string gaitTitle, List<string> errors)
        {
            int phaseCount = gait.Phases.Count;
            bool areAllLegsInAir = gait.MaxLegsInAir >= legCount && legCount > BIPED_LEG_COUNT;

            if (phaseCount != legCount)
                errors.Add(gaitTitle + ": фаз " + phaseCount + ", а ног " + legCount);

            if (areAllLegsInAir)
                errors.Add(gaitTitle + ": в воздухе разрешены все ноги разом");

            if (gait.MinSpeed <= previousSpeed)
                errors.Add(gaitTitle + ": пороги скорости обязаны расти от медленной к быстрой");

            for (int leg = 0; leg < phaseCount; leg++)
            {
                float phase = gait.Phases[leg];
                bool isOutsideCycle = phase < PHASE_START || phase >= PHASE_END;

                if (isOutsideCycle)
                    errors.Add(gaitTitle + ": фаза ноги " + leg + " вне отрезка [0, 1)");
            }
        }
    }
}
