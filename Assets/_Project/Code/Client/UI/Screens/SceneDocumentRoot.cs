using UnityEngine.UIElements;

namespace _Project.Code.Client.UI.Screens
{
    public sealed class SceneDocumentRoot : IMenuRoot
    {
        private readonly UIDocument _document;

        public SceneDocumentRoot(UIDocument document)
        {
            _document = document;
        }

        public VisualElement Root => _document.rootVisualElement;
    }
}
