using UnityEditor;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Показывает реестр без ручного изменения или освобождения выданных номеров.</summary>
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
