using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor
{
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

            // Replacing the array rebuilds the skin lookup; changing its entries does not.
            skin.customStyles = styles.ToArray();
        }
    }
}
