using System.Collections.Generic;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Проверка описаний арматур: слоты, имена костей, цепочки конечностей и номера.
    /// </summary>
    /// <remarks>
    /// Смысл проверки — поймать опечатку до запуска игры. Слот, указывающий на несуществующую
    /// кость, ничего не ломает громко: часть тела просто не появляется, а нога молча перестаёт
    /// шагать, и выглядит это как ошибка в шагателе.
    ///
    /// Функции чистые и ничего не логируют: одну и ту же проверку зовёт и тест на настоящем
    /// ассете, и тест на выдуманных данных.
    /// </remarks>
    public static class CreatureRigValidation
    {
        /// <summary>Проверяет одно описание. Все найденные ошибки складываются в <paramref name="errors"/>.</summary>
        public static bool TryValidateRig(CreatureRigDefinition rig, List<string> errors)
        {
            int countBefore = errors.Count;

            if (rig == null)
            {
                errors.Add("Арматура: пустая ссылка в каталоге");

                return false;
            }

            string title = "Арматура " + rig.RigName;

            if (rig.Id == 0)
                errors.Add(title + ": ноль зарезервирован под «арматуры нет»");

            ValidateSlots(rig, title, errors);

            if (rig.HasSlot(rig.RootBone) == false)
                errors.Add(title + ": корневой кости " + rig.RootBone + " нет среди слотов");

            ValidateLimbs(rig, title, errors);
            ValidateLegPairs(rig, title, errors);

            return errors.Count == countBefore;
        }

        /// <summary>Проверяет каталог целиком: каждое описание и уникальность номеров.</summary>
        public static bool TryValidateCatalog(IReadOnlyList<CreatureRigDefinition> rigs, List<string> errors)
        {
            int countBefore = errors.Count;
            HashSet<byte> seen = new HashSet<byte>();

            for (int i = 0; i < rigs.Count; i++)
            {
                CreatureRigDefinition rig = rigs[i];

                TryValidateRig(rig, errors);

                if (rig == null)
                    continue;

                if (seen.Add(rig.Id) == false)
                    errors.Add("Арматура " + rig.RigName + ": номер " + rig.Id + " уже занят");
            }

            return errors.Count == countBefore;
        }

        private static void ValidateSlots(CreatureRigDefinition rig, string title, List<string> errors)
        {
            HashSet<CreatureBone> seenSlots = new HashSet<CreatureBone>();
            HashSet<string> seenNames = new HashSet<string>();

            for (int i = 0; i < rig.Slots.Count; i++)
            {
                CreatureRigSlot slot = rig.Slots[i];

                if (slot.Slot == CreatureBone.None)
                    errors.Add(title + ": пустой слот в списке костей");
                else if (seenSlots.Add(slot.Slot) == false)
                    errors.Add(title + ": слот " + slot.Slot + " занят дважды");

                if (string.IsNullOrEmpty(slot.BoneName))
                    errors.Add(title + ": у слота " + slot.Slot + " не задано имя кости");
                else if (seenNames.Add(slot.BoneName) == false)
                    errors.Add(title + ": кость " + slot.BoneName + " стоит в двух слотах");
            }
        }

        /// <remarks>
        /// Шагатель раскладывает ноги парами «левая, правая» от переднего пояса к заднему
        /// и в этом же порядке берёт фазы походки. Нога без пары или пара, записанная
        /// «правая, левая», не ломает ничего громко — просто стопы встают не на свои места.
        /// </remarks>
        private static void ValidateLegPairs(CreatureRigDefinition rig, string title, List<string> errors)
        {
            int legIndex = 0;

            for (int i = 0; i < rig.Limbs.Count; i++)
            {
                CreatureLimb limb = rig.Limbs[i];

                if (limb.Kind != CreatureLimbKind.Leg)
                    continue;

                CreatureBodySide expected = legIndex % 2 == 0 ? CreatureBodySide.Left : CreatureBodySide.Right;

                if (limb.Side != expected)
                    errors.Add(title + ", нога " + limb.Name + ": ноги идут парами «левая, правая», а тут сторона " + limb.Side);

                legIndex++;
            }

            if (legIndex % 2 != 0)
                errors.Add(title + ": ног " + legIndex + ", а шагатель раскладывает их парами");
        }

        private static void ValidateLimbs(CreatureRigDefinition rig, string title, List<string> errors)
        {
            for (int i = 0; i < rig.Limbs.Count; i++)
            {
                CreatureLimb limb = rig.Limbs[i];
                string limbTitle = title + ", конечность " + limb.Name;

                if (limb.Bones == null || limb.Bones.Length == 0)
                {
                    errors.Add(limbTitle + ": нет ни одной кости");

                    continue;
                }

                for (int bone = 0; bone < limb.Bones.Length; bone++)
                {
                    if (rig.HasSlot(limb.Bones[bone]) == false)
                        errors.Add(limbTitle + ": кости " + limb.Bones[bone] + " нет среди слотов");
                }
            }
        }
    }
}
