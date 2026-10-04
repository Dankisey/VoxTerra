using UnityEngine;

namespace _Project.Code.Client.UI.Vitals
{
    /// <summary>Своё здоровье полоской и дыхание пузырями в углу экрана.</summary>
    /// <remarks>IMGUI, как прицел, — пока в игре нет настоящего UI. Пузыри видны, только пока запас не полон.</remarks>
    public sealed class PlayerVitalsView : MonoBehaviour
    {
        private const float MARGIN = 24f;
        private const float BAR_WIDTH = 240f;
        private const float BAR_HEIGHT = 14f;
        private const float BORDER = 2f;
        private const int BUBBLE_COUNT = 10;
        private const float BUBBLE_SIZE = 12f;
        private const float BUBBLE_GAP = 4f;
        private const float ROW_GAP = 6f;

        private static readonly Color BackColor = new(0f, 0f, 0f, 0.55f);
        private static readonly Color HealthColor = new(0.85f, 0.18f, 0.16f, 0.95f);
        private static readonly Color BubbleColor = new(0.55f, 0.82f, 1f, 0.95f);
        private static readonly Color SpentBubbleColor = new(0.55f, 0.82f, 1f, 0.15f);

        private Texture2D _pixel;
        private float _healthShare;
        private float _breathShare;
        private bool _isShown;
        private bool _isBreathShown;

        public static PlayerVitalsView Create(string objectName)
        {
            GameObject instance = new(objectName);

            return instance.AddComponent<PlayerVitalsView>();
        }

        public void Show(float healthShare, float breathShare, bool isBreathShown)
        {
            _isShown = true;
            _healthShare = Mathf.Clamp01(healthShare);
            _breathShare = Mathf.Clamp01(breathShare);
            _isBreathShown = isBreathShown;
        }

        public void Hide()
        {
            _isShown = false;
        }

        private void OnDestroy()
        {
            if (_pixel != null)
                Destroy(_pixel);
        }

        private void OnGUI()
        {
            bool isRepaint = Event.current.type == EventType.Repaint;

            if (_isShown == false || isRepaint == false)
                return;

            EnsurePixel();

            float barTop = Screen.height - MARGIN - BAR_HEIGHT;
            DrawHealth(MARGIN, barTop);

            if (_isBreathShown)
                DrawBubbles(MARGIN, barTop - ROW_GAP - BUBBLE_SIZE);

            GUI.color = Color.white;
        }

        private void DrawHealth(float left, float top)
        {
            Rect back = new(left - BORDER, top - BORDER, BAR_WIDTH + BORDER * 2f, BAR_HEIGHT + BORDER * 2f);
            Rect fill = new(left, top, BAR_WIDTH * _healthShare, BAR_HEIGHT);

            Draw(back, BackColor);
            Draw(fill, HealthColor);
        }

        /// <summary>Пузырь гаснет, когда на него уже не хватает запаса: последний — пока остаётся хоть тик.</summary>
        private void DrawBubbles(float left, float top)
        {
            int fullBubbles = Mathf.CeilToInt(_breathShare * BUBBLE_COUNT);

            for (int index = 0; index < BUBBLE_COUNT; index++)
            {
                float x = left + index * (BUBBLE_SIZE + BUBBLE_GAP);
                Rect bubble = new(x, top, BUBBLE_SIZE, BUBBLE_SIZE);
                bool isFull = index < fullBubbles;

                Draw(bubble, isFull ? BubbleColor : SpentBubbleColor);
            }
        }

        private void Draw(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, _pixel);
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
