using UnityEngine;

namespace _Project.Code.Client.UI.DebugOverlay
{
    /// <remarks>
    /// IMGUI, чтобы не тащить канвас, шрифт и префаб; аллокации он делает, только пока включён.
    /// Текст приходит готовым — <c>OnGUI</c> зовётся дважды за кадр, и считать в нём нечего.
    /// </remarks>
    public sealed class DebugOverlayView : MonoBehaviour
    {
        private const int FONT_SIZE = 14;
        private const int PADDING = 8;
        private const int MARGIN = 10;
        private const int LINE_HEIGHT = 18;

        private static readonly Color BackgroundColor = new(0f, 0f, 0f, 0.6f);

        private GUIStyle _style;
        private Texture2D _background;
        private string _text = string.Empty;
        private int _lineCount;
        private int _width;
        private DebugOverlayCorner _corner;

        public bool IsVisible { get; private set; }

        /// <remarks>Размер задаётся числом строк, чтобы не мерить текст дважды за кадр.</remarks>
        public static DebugOverlayView Create(string objectName, int lineCount, int width, DebugOverlayCorner corner)
        {
            GameObject instance = new(objectName);
            DebugOverlayView view = instance.AddComponent<DebugOverlayView>();

            view._lineCount = lineCount;
            view._width = width;
            view._corner = corner;

            return view;
        }

        public void SetText(string text)
        {
            _text = text;
        }

        public void Toggle()
        {
            IsVisible = IsVisible == false;
        }

        private void OnDestroy()
        {
            if (_background != null)
                Destroy(_background);
        }

        private void OnGUI()
        {
            if (IsVisible == false)
                return;

            EnsureStyle();

            float height = LINE_HEIGHT * _lineCount + PADDING * 2;
            bool isRightSide = _corner == DebugOverlayCorner.TopRight;
            bool isBottomSide = _corner == DebugOverlayCorner.BottomLeft;
            float x = isRightSide ? Screen.width - _width - MARGIN : MARGIN;
            float y = isBottomSide ? Screen.height - height - MARGIN : MARGIN;
            Rect panel = new(x, y, _width, height);
            Rect textArea = new(panel.x + PADDING, panel.y + PADDING, panel.width, panel.height);

            GUI.DrawTexture(panel, _background);
            GUI.Label(textArea, _text, _style);
        }

        private void EnsureStyle()
        {
            if (_style != null)
                return;

            _background = new Texture2D(1, 1);
            _background.SetPixel(0, 0, BackgroundColor);
            _background.Apply();

            _style = new GUIStyle(GUI.skin.label)
            {
                fontSize = FONT_SIZE,
                alignment = TextAnchor.UpperLeft,
                richText = false
            };

            _style.normal.textColor = Color.white;
        }
    }
}
