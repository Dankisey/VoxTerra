using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor
{
    [InitializeOnLoad]
    public sealed class EntitasInspectorStyleAliases
    {
        private readonly (string Missing, string Existing)[] _aliases =
        {
            ("ToolbarSeachTextField", "ToolbarSearchTextField"),
            ("ToolbarSeachCancelButton", "ToolbarSearchCancelButton"),
            ("ToolbarSeachCancelButtonEmpty", "ToolbarSearchCancelButtonEmpty")
        };

        private readonly EditorSkin[] _skinKinds = { EditorSkin.Inspector, EditorSkin.Scene };

        static EntitasInspectorStyleAliases()
        {
            new EntitasInspectorStyleAliases().Apply();
        }

        private void Apply()
        {
            foreach (EditorSkin skinKind in _skinKinds)
                AddAliasesTo(EditorGUIUtility.GetBuiltinSkin(skinKind));
        }

        private void AddAliasesTo(GUISkin skin)
        {
            if (skin == null)
                return;

            List<GUIStyle> styles = new(skin.customStyles);
            bool hasNewStyles = false;

            foreach ((string missing, string existing) in _aliases)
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
