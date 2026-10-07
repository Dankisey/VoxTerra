using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Рисует подписи над существами: текст и точку в мире даёт <see cref="MobDebugDisplay"/>.</summary>
    /// <remarks>Только отображение: <c>OnGUI</c> зовётся дважды за кадр, считать в нём нечего.</remarks>
    public sealed class MobDebugLabels : MonoBehaviour
    {
        private const int FONT_SIZE = 13;
        private const float WIDTH = 180f;
        private const float HEIGHT = 24f;

        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<string> _texts = new List<string>();

        private GUIStyle _style;

        public void Clear()
        {
            _points.Clear();
            _texts.Clear();
        }

        public void Add(Vector3 worldPoint, string text)
        {
            _points.Add(worldPoint);
            _texts.Add(text);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            UnityEngine.Camera camera = UnityEngine.Camera.main;

            if (camera == null)
                return;

            _style ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = FONT_SIZE,
                alignment = TextAnchor.LowerCenter,
                normal = { textColor = Color.white }
            };

            for (int index = 0; index < _points.Count; index++)
            {
                Vector3 screen = camera.WorldToScreenPoint(_points[index]);
                bool isInFront = screen.z > 0f;

                if (isInFront == false)
                    continue;

                Rect rect = new Rect(screen.x - WIDTH * 0.5f, Screen.height - screen.y - HEIGHT, WIDTH, HEIGHT);
                GUI.Label(rect, _texts[index], _style);
            }
        }
    }
}
