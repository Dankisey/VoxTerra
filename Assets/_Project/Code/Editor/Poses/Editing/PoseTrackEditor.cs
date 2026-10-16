using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Editor.Poses.Preview;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Editing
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
