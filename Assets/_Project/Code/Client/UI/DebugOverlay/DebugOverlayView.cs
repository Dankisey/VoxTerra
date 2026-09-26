using UnityEngine;

namespace _Project.Code.Client.UI.DebugOverlay
{
    /// <summary>
    /// Рисует текст отладочного оверлея поверх картинки.
    /// </summary>
    /// <remarks>
    /// Рисование идёт через IMGUI, а не через uGUI, и это сознательно: оверлею не нужен
    /// ни канвас на сцене, ни шрифтовой ассет, ни префаб — он создаётся кодом и живёт
    /// ровно столько, сколько сессия. Цена IMGUI — аллокации на каждый кадр отрисовки,
    /// но рисуется он только когда включён, а включают его при замере.
    ///
    /// Текст приходит готовым: считает его сервис, вью только показывает. Иначе логика
    /// сбора чисел расползлась бы по <c>OnGUI</c>, который вызывается по два раза на кадр.
    /// </remarks>
    public sealed class DebugOverlayView : MonoBehaviour
    {
        private const int FONT_SIZE = 14;
        private const int PADDING = 8;
        private const int MARGIN = 10;
        private const int LINE_HEIGHT = 18;

        private static readonly Color BackgroundColor = new Color(0f, 0f, 0f, 0.6f);

        private GUIStyle _style;
        private Texture2D _background;
        private string _text = string.Empty;
        private int _lineCount;
        private int _width;
        private DebugOverlayCorner _corner;

        public bool IsVisible { get; private set; }

        /// <remarks>
        /// Размер панели задаётся числом строк, а не измеряется по тексту: измерение
        /// в <c>OnGUI</c> считало бы раскладку дважды за кадр, а число строк своего
        /// оверлея его автор и так знает.
        /// </remarks>
        public static DebugOverlayView Create(string objectName, int lineCount, int width, DebugOverlayCorner corner)
        {
            GameObject instance = new GameObject(objectName);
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
            float x = _corner == DebugOverlayCorner.TopRight ? Screen.width - _width - MARGIN : MARGIN;
            float y = _corner == DebugOverlayCorner.BottomLeft ? Screen.height - height - MARGIN : MARGIN;
            Rect area = new Rect(x, y, _width, height);

            GUI.DrawTexture(area, _background);
            GUI.Label(new Rect(area.x + PADDING, area.y + PADDING, area.width, area.height), _text, _style);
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
