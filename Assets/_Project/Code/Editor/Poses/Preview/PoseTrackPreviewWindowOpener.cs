using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEditor;

namespace _Project.Code.Editor.Poses.Preview
{
    public sealed class PoseTrackPreviewWindowOpener
    {
        private const string TITLE = "Pose Track";
        public void OpenEmpty()
        {
            EditorWindow.GetWindow<PoseTrackPreviewWindow>(TITLE);
        }

        public void Open(PoseTrack track)
        {
            PoseTrackPreviewWindow window = EditorWindow.GetWindow<PoseTrackPreviewWindow>(TITLE);
            window.ShowTrack(track);
        }
    }
}
