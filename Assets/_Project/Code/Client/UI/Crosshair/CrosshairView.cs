using UnityEngine;

namespace _Project.Code.Client.UI.Crosshair
{
    /// <remarks>
    /// Центр экрана и есть точка прицела: луч выходит из камеры вдоль её взгляда, поэтому
    /// крест рисуется без поправок. IMGUI — пока в игре нет настоящего UI.
    /// </remarks>
    public sealed class CrosshairView : MonoBehaviour
    {
        /// <summary>Чётная: нечётная толщина размазывается на чётном экране.</summary>
        private const float THICKNESS = 2f;
        private const float ARM_LENGTH = 8f;
        private const float CENTER_GAP = 5f;
        private const float DOT_SIZE = 2f;

        /// <summary>Тёмная подложка шире линии: иначе белый крест пропадает на снегу.</summary>
        private const float SHADOW_WIDTH = 1f;

        private static readonly Color LineColor = new(1f, 1f, 1f, 0.85f);
        private static readonly Color ShadowColor = new(0f, 0f, 0f, 0.45f);

        private Texture2D _pixel;

        public bool IsVisible { get; set; }

        public static CrosshairView Create(string objectName)
        {
            GameObject instance = new(objectName);

            return instance.AddComponent<CrosshairView>();
        }

        private void OnDestroy()
        {
            if (_pixel != null)
                Destroy(_pixel);
        }

        private void OnGUI()
        {
            bool isCursorCaptured = Cursor.lockState == CursorLockMode.Locked;
            bool isRepaint = Event.current.type == EventType.Repaint;

            if (IsVisible && isCursorCaptured && isRepaint)
                DrawCross();
        }

        private void DrawCross()
        {
            EnsurePixel();

            Vector2 center = new(Screen.width * 0.5f, Screen.height * 0.5f);
            float halfThickness = THICKNESS * 0.5f;
            float armOffset = CENTER_GAP + ARM_LENGTH;
            float halfDot = DOT_SIZE * 0.5f;

            DrawLine(center.x - armOffset, center.y - halfThickness, ARM_LENGTH, THICKNESS);
            DrawLine(center.x + CENTER_GAP, center.y - halfThickness, ARM_LENGTH, THICKNESS);
            DrawLine(center.x - halfThickness, center.y - armOffset, THICKNESS, ARM_LENGTH);
            DrawLine(center.x - halfThickness, center.y + CENTER_GAP, THICKNESS, ARM_LENGTH);
            DrawLine(center.x - halfDot, center.y - halfDot, DOT_SIZE, DOT_SIZE);
        }

        private void DrawLine(float x, float y, float width, float height)
        {
            Rect line = new(x, y, width, height);
            Rect shadow = new(x - SHADOW_WIDTH, y - SHADOW_WIDTH, width + SHADOW_WIDTH * 2f, height + SHADOW_WIDTH * 2f);

            GUI.color = ShadowColor;
            GUI.DrawTexture(shadow, _pixel);
            GUI.color = LineColor;
            GUI.DrawTexture(line, _pixel);
            GUI.color = Color.white;
        }

        private void EnsurePixel()
        {
            if (_pixel != null)
                return;

            _pixel = new Texture2D(1, 1);
            _pixel.SetPixel(0, 0, Color.white);
            _pixel.Apply();
        }
    }
}
