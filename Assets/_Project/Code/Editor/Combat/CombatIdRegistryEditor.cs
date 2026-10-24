using UnityEditor;

namespace _Project.Code.Editor.Combat
{
    [CustomEditor(typeof(CombatIdRegistry))]
    public sealed class CombatIdRegistryEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            using (new EditorGUI.DisabledScope(true))
                DrawDefaultInspector();
        }
    }
}
