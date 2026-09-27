using System.Collections.Generic;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Проверяет описания арматур: слоты, имена костей, цепочки конечностей и номера.
    /// Функции чистые и ничего не логируют.
    /// </summary>
    /// <remarks>
    /// Слот с опечаткой в имени кости громко не ломает ничего: часть тела просто не появляется,
    /// нога молча перестаёт шагать, и выглядит это как ошибка в шагателе.
    /// </remarks>
    public static class CreatureRigValidator
    {
        private const byte NO_RIG = 0;
        private const int LEGS_PER_PAIR = 2;

        public static bool TryValidateRig(CreatureRigDefinition rig, List<string> errors)
        {
            int countBefore = errors.Count;

            if (rig == null)
            {
                errors.Add("Арматура: пустая ссылка в каталоге");

                return false;
            }

            string title = "Арматура " + rig.RigName;

            if (rig.Id == NO_RIG)
                errors.Add(title + ": ноль зарезервирован под «арматуры нет»");

            ValidateSlots(rig, title, errors);

            if (rig.HasSlot(rig.RootBone) == false)
                errors.Add(title + ": корневой кости " + rig.RootBone + " нет среди слотов");

            ValidateLimbBones(rig, title, errors);
            ValidateLegPairs(rig, title, errors);

            return errors.Count == countBefore;
        }

        /// <summary>Каждое описание плюс уникальность номеров.</summary>
        public static bool TryValidateCatalog(IReadOnlyList<CreatureRigDefinition> rigs, List<string> errors)
        {
            int countBefore = errors.Count;
            HashSet<byte> seenIds = new HashSet<byte>();

            for (int index = 0; index < rigs.Count; index++)
            {
                CreatureRigDefinition rig = rigs[index];

                TryValidateRig(rig, errors);

                if (rig == null)
                    continue;

                if (seenIds.Add(rig.Id) == false)
                    errors.Add("Арматура " + rig.RigName + ": номер " + rig.Id + " уже занят");
            }

            return errors.Count == countBefore;
        }

        private static void ValidateSlots(CreatureRigDefinition rig, string title, List<string> errors)
        {
            HashSet<CreatureBone> seenSlots = new HashSet<CreatureBone>();
            HashSet<string> seenBoneNames = new HashSet<string>();

            for (int index = 0; index < rig.Slots.Count; index++)
            {
                CreatureRigSlot slot = rig.Slots[index];

                if (slot.Slot == CreatureBone.None)
                    errors.Add(title + ": пустой слот в списке костей");
                else if (seenSlots.Add(slot.Slot) == false)
                    errors.Add(title + ": слот " + slot.Slot + " занят дважды");

                if (string.IsNullOrEmpty(slot.BoneName))
                    errors.Add(title + ": у слота " + slot.Slot + " не задано имя кости");
                else if (seenBoneNames.Add(slot.BoneName) == false)
                    errors.Add(title + ": кость " + slot.BoneName + " стоит в двух слотах");
            }
        }

        private static void ValidateLimbBones(CreatureRigDefinition rig, string title, List<string> errors)
        {
            for (int index = 0; index < rig.Limbs.Count; index++)
            {
                CreatureLimb limb = rig.Limbs[index];
                string limbTitle = title + ", конечность " + limb.Name;
                bool hasBones = limb.Bones != null && limb.Bones.Length > 0;

                if (hasBones == false)
                {
                    errors.Add(limbTitle + ": нет ни одной кости");

                    continue;
                }

                foreach (CreatureBone bone in limb.Bones)
                {
                    if (rig.HasSlot(bone) == false)
                        errors.Add(limbTitle + ": кости " + bone + " нет среди слотов");
                }
            }
        }

        /// <remarks>
        /// Шагатель раскладывает ноги парами «левая, правая» от переднего пояса к заднему
        /// и в том же порядке берёт фазы походки. Нарушение ничего не роняет — стопы просто
        /// встают не на свои места.
        /// </remarks>
        private static void ValidateLegPairs(CreatureRigDefinition rig, string title, List<string> errors)
        {
            int legCount = 0;

            for (int index = 0; index < rig.Limbs.Count; index++)
            {
                CreatureLimb limb = rig.Limbs[index];

                if (limb.Kind != CreatureLimbKind.Leg)
                    continue;

                bool isFirstOfPair = legCount % LEGS_PER_PAIR == 0;
                CreatureBodySide expectedSide = isFirstOfPair ? CreatureBodySide.Left : CreatureBodySide.Right;

                if (limb.Side != expectedSide)
                    errors.Add(title + ", нога " + limb.Name + ": ноги идут парами «левая, правая», а тут сторона " + limb.Side);

                legCount++;
            }

            bool hasUnpairedLeg = legCount % LEGS_PER_PAIR != 0;

            if (hasUnpairedLeg)
                errors.Add(title + ": ног " + legCount + ", а шагатель раскладывает их парами");
        }
    }
}
