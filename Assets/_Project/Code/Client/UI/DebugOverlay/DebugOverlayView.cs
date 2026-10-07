using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.UI.DebugOverlay
{
    /// <remarks>
    /// IMGUI, чтобы не тащить канвас, шрифт и префаб; аллокации он делает, только пока включён.
    /// Текст приходит готовым; размеры переносов кэшируются, панели рисуются только на Repaint.
    /// </remarks>
    public sealed class DebugOverlayView : MonoBehaviour
    {
        private const int FONT_SIZE = 13;
        private const int PADDING = 6;
        private const int MARGIN = 8;
        private const int LINE_HEIGHT = 16;
        private const float SCREEN_WIDTH_SHARE = 0.45f;

        private static readonly Color _backgroundColor = new(0f, 0f, 0f, 0.6f);

        /// <remarks>Реестр только живых IMGUI-вью: панели одного угла складываются, игрового состояния здесь нет.</remarks>
        private static readonly List<DebugOverlayView> _views = new();

        private GUIStyle _style;
        private Texture2D _background;
        private string _text = string.Empty;
        private int _lineCount;
        private int _width;
        private DebugOverlayCorner _corner;
        private float _verticalOffset;
        private float _measuredWidth;
        private float _measuredHeight;
        private bool _hasChangedText = true;

        public bool IsVisible { get; private set; }

        /// <remarks>Число строк задаёт начальный размер; готовый текст измеряется только после его изменения.</remarks>
        public static DebugOverlayView Create(string objectName, int lineCount, int width, DebugOverlayCorner corner)
        {
            GameObject instance = new(objectName);
            DebugOverlayView view = instance.AddComponent<DebugOverlayView>();

            view._lineCount = lineCount;
            view._width = width;
            view._corner = corner;
            _views.Add(view);

            return view;
        }

        public void SetText(string text)
        {
            if (_text == text)
                return;

            _text = text;
            _hasChangedText = true;
        }

        /// <summary>Оставляет место для обычного HUD у нижнего края.</summary>
        public DebugOverlayView WithVerticalOffset(float verticalOffset)
        {
            _verticalOffset = verticalOffset;

            return this;
        }

        public void Toggle()
        {
            IsVisible = IsVisible == false;
        }

        private void OnDestroy()
        {
            _views.Remove(this);

            if (_background != null)
                Destroy(_background);
        }

        private void OnGUI()
        {
            bool canDraw = IsVisible && Event.current.type == EventType.Repaint;

            if (canDraw == false)
                return;

            EnsureStyle();

            float width = Mathf.Min(_width, Screen.width * SCREEN_WIDTH_SHARE);
            float height = HeightOf(width);
            bool isRightSide = _corner == DebugOverlayCorner.TopRight || _corner == DebugOverlayCorner.BottomRight;
            bool isBottomSide = _corner == DebugOverlayCorner.BottomLeft || _corner == DebugOverlayCorner.BottomRight;
            float x = isRightSide ? Screen.width - width - MARGIN : MARGIN;
            float offset = StackOffset();
            float y = isBottomSide ? Screen.height - height - MARGIN - offset : MARGIN + offset;
            Rect panel = new(x, y, width, height);
            Rect textArea = new(panel.x + PADDING, panel.y + PADDING, panel.width - PADDING * 2, panel.height - PADDING * 2);

            GUI.DrawTexture(panel, _background);
            GUI.Label(textArea, _text, _style);
        }

        private float StackOffset()
        {
            float offset = _verticalOffset;

            foreach (DebugOverlayView view in _views)
            {
                if (view == this)
                    break;

                bool sharesCorner = view != null && view.IsVisible && view._corner == _corner;

                if (sharesCorner == false)
                    continue;

                view.EnsureStyle();
                float width = Mathf.Min(view._width, Screen.width * SCREEN_WIDTH_SHARE);
                offset += view.HeightOf(width) + MARGIN;
            }

            return offset;
        }

        /// <remarks>Высота переносов измеряется только после изменения текста или размера окна.</remarks>
        private float HeightOf(float width)
        {
            bool needsMeasure = _hasChangedText || _measuredWidth != width;

            if (needsMeasure)
            {
                _measuredWidth = width;
                _measuredHeight = _style.CalcHeight(new GUIContent(_text), width - PADDING * 2) + PADDING * 2;
                _hasChangedText = false;
            }

            int initialLines = string.IsNullOrEmpty(_text) ? _lineCount : 1;
            float minimumHeight = initialLines * LINE_HEIGHT + PADDING * 2;

            return Mathf.Max(minimumHeight, _measuredHeight);
        }

        private void EnsureStyle()
        {
            if (_style != null)
                return;

            _background = new Texture2D(1, 1);
            _background.SetPixel(0, 0, _backgroundColor);
            _background.Apply();

            _style = new GUIStyle(GUI.skin.label)
            {
                fontSize = FONT_SIZE,
                alignment = TextAnchor.UpperLeft,
                richText = false,
                wordWrap = true,
                padding = new RectOffset()
            };

            _style.normal.textColor = Color.white;
        }
    }
}
