using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Инспектор дорожки: обычные поля и кнопка окна предпросмотра.</summary>
    [CustomEditor(typeof(PoseTrack))]
    public sealed class PoseTrackEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            if (GUILayout.Button("Open Preview"))
                PoseTrackPreviewWindow.Open((PoseTrack)target);

            EditorGUILayout.Space();
            DrawDefaultInspector();
        }
    }
}
