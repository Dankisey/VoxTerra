using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor
{
    /// <summary>Возвращает инспектору Entitas стили поиска, которые Unity 6 переименовала.</summary>
    /// <remarks>
    /// Entitas ищет стили по старому имени с опечаткой (<c>ToolbarSeachTextField</c>), получает
    /// <c>null</c>, и инспектор сущностей пуст, а консоль сыплет исключениями. DLL Entitas
    /// не поправить, поэтому в скин добавляется копия нового стиля под старым именем.
    /// Смена темы редактора алиасы теряет — помогает любая перекомпиляция.
    /// </remarks>
    [InitializeOnLoad]
    public static class EntitasInspectorStyleAliases
    {
        private static readonly (string Missing, string Existing)[] Aliases =
        {
            ("ToolbarSeachTextField", "ToolbarSearchTextField"),
            ("ToolbarSeachCancelButton", "ToolbarSearchCancelButton"),
            ("ToolbarSeachCancelButtonEmpty", "ToolbarSearchCancelButtonEmpty")
        };

        private static readonly EditorSkin[] SkinKinds = { EditorSkin.Inspector, EditorSkin.Scene };

        static EntitasInspectorStyleAliases()
        {
            foreach (EditorSkin skinKind in SkinKinds)
                AddAliasesTo(EditorGUIUtility.GetBuiltinSkin(skinKind));
        }

        private static void AddAliasesTo(GUISkin skin)
        {
            if (skin == null)
                return;

            List<GUIStyle> styles = new(skin.customStyles);
            bool hasNewStyles = false;

            foreach ((string missing, string existing) in Aliases)
            {
                if (skin.FindStyle(missing) != null)
                    continue;

                GUIStyle source = skin.FindStyle(existing);

                if (source == null)
                    continue;

                styles.Add(new GUIStyle(source) { name = missing });
                hasNewStyles = true;
            }

            if (hasNewStyles == false)
                return;

            // Присвоение массива целиком — единственный способ заставить GUISkin пересобрать
            // свой словарь стилей: правка списка на месте в него не попадёт.
            skin.customStyles = styles.ToArray();
        }
    }
}
