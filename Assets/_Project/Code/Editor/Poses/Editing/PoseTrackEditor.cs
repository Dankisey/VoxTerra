using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Editor.Poses.Preview;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Editing
{
    [CustomEditor(typeof(PoseTrack))]
    public sealed class PoseTrackEditor : UnityEditor.Editor
    {
        private readonly PoseTrackPreviewWindowOpener _poseTrackPreviewWindowOpener = new PoseTrackPreviewWindowOpener();
        public override void OnInspectorGUI()
        {
            if (GUILayout.Button("Open Preview"))
                _poseTrackPreviewWindowOpener.Open((PoseTrack)target);

            EditorGUILayout.Space();
            DrawDefaultInspector();
        }
    }
}
