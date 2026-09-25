using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Находит кости арматуры по её описанию: обходит иерархию один раз и раскладывает
    /// трансформы по номерам слотов.
    /// </summary>
    /// <remarks>
    /// Таблица индексируется номером слота, поэтому кость в кадре берётся одним обращением
    /// к массиву — обхода иерархии и поиска по имени там нет.
    ///
    /// Живёт отдельно от вью затем, что этим же поиском пользуются тесты: они читают префаб
    /// с диска, где никакой <c>Awake</c> не отрабатывал. Две копии одного поиска однажды
    /// разошлись бы, и тест перестал бы проверять то, что работает в игре.
    /// </remarks>
    public static class CreatureRigBinder
    {
        /// <summary>Сколько ячеек нужно таблице костей, чтобы номер слота был её индексом.</summary>
        public static readonly int SlotCount = CountSlots();

        /// <summary>
        /// Строит таблицу костей для арматуры под <paramref name="root"/>.
        /// </summary>
        /// <remarks>
        /// Имя, встретившееся в иерархии дважды, берётся по первому вхождению: дубли запрещены
        /// валидатором описания, и разбираться с ними в рантайме значит прятать ошибку
        /// авторинга. Слот, которому кость не нашлась, остаётся пустым — так же, как раньше
        /// оставался пустым неразмеченный слот аватара.
        /// </remarks>
        public static Transform[] Bind(Transform root, CreatureRigDefinition rig)
        {
            Transform[] bones = new Transform[SlotCount];

            if (root == null || rig == null)
                return bones;

            Transform[] hierarchy = root.GetComponentsInChildren<Transform>(true);
            Dictionary<string, Transform> byName = new Dictionary<string, Transform>(hierarchy.Length);

            for (int index = 0; index < hierarchy.Length; index++)
            {
                if (byName.ContainsKey(hierarchy[index].name) == false)
                    byName.Add(hierarchy[index].name, hierarchy[index]);
            }

            for (int index = 0; index < rig.Slots.Count; index++)
            {
                CreatureRigSlot slot = rig.Slots[index];
                int position = (int)slot.Slot;

                if (position < 0 || position >= bones.Length)
                    continue;

                if (byName.TryGetValue(slot.BoneName, out Transform bone))
                    bones[position] = bone;
            }

            return bones;
        }

        /// <summary>Кость из таблицы. Возвращает <c>null</c>, если у этого вида слота нет.</summary>
        public static Transform BoneOf(Transform[] bones, CreatureBone bone)
        {
            int index = (int)bone;

            if (bones == null || index < 0 || index >= bones.Length)
                return null;

            return bones[index];
        }

        private static int CountSlots()
        {
            int max = 0;

            foreach (CreatureBone bone in Enum.GetValues(typeof(CreatureBone)))
                max = Mathf.Max(max, (int)bone);

            return max + 1;
        }
    }
}
