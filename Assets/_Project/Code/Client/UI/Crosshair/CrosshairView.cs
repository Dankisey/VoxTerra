using UnityEngine;

namespace _Project.Code.Client.UI.Crosshair
{
    /// <summary>Рисует прицел в середине экрана.</summary>
    /// <remarks>
    /// <b>Середина экрана — это и есть точка прицеливания, а не приблизительно она.</b>
    /// Луч прицела выходит из камеры вдоль её взгляда (<c>CombatCameraMath.AimRayOf</c>),
    /// а камера смотрит ровно в центр кадра — поэтому крест рисуется по центру без единой
    /// поправки, и стрела летит туда, куда он показывает.
    ///
    /// Рисование через IMGUI, как у отладочных оверлеев: канваса, шрифта и префаба игре пока
    /// негде взять, а четыре прямоугольника их и не требуют. Придёт настоящий UI — прицел
    /// переедет в него первым, и это будет замена вью, а не логики: считать здесь нечего.
    ///
    /// Показывается он только в боевом режиме и только при захваченном курсоре: в свободном
    /// режиме камера висит за спиной, и центр экрана не означает ничего, а отпущенный курсор
    /// означает меню или потерянный фокус. Решает это сервис, вью только рисует.
    /// </remarks>
    public sealed class CrosshairView : MonoBehaviour
    {
        /// <summary>Толщина линии в пикселях. Нечётная читалась бы размазанной на чётном экране.</summary>
        private const float THICKNESS = 2f;

        /// <summary>Длина одного луча креста в пикселях.</summary>
        private const float ARM = 8f;

        /// <summary>Пустое место в середине: без него крест закрывает саму цель.</summary>
        private const float GAP = 5f;

        /// <summary>Точка в центре — она и есть попадание, лучи только ведут к ней глаз.</summary>
        private const float DOT = 2f;

        /// <summary>Тёмная подложка на пиксель шире: белый крест на снегу иначе пропадает.</summary>
        private const float SHADOW = 1f;

        private static readonly Color LineColor = new Color(1f, 1f, 1f, 0.85f);
        private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.45f);

        private Texture2D _pixel;

        /// <summary>Показывать ли прицел. Ставит сервис по боевому режиму владельца.</summary>
        public bool IsVisible { get; set; }

        public static CrosshairView Create(string objectName)
        {
            GameObject instance = new GameObject(objectName);

            return instance.AddComponent<CrosshairView>();
        }

        private void OnDestroy()
        {
            if (_pixel != null)
                Destroy(_pixel);
        }

        private void OnGUI()
        {
            if (IsVisible == false || Cursor.lockState != CursorLockMode.Locked)
                return;

            if (Event.current.type != EventType.Repaint)
                return;

            EnsurePixel();

            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.5f;
            float half = THICKNESS * 0.5f;

            DrawLine(centerX - GAP - ARM, centerY - half, ARM, THICKNESS);
            DrawLine(centerX + GAP, centerY - half, ARM, THICKNESS);
            DrawLine(centerX - half, centerY - GAP - ARM, THICKNESS, ARM);
            DrawLine(centerX - half, centerY + GAP, THICKNESS, ARM);
            DrawLine(centerX - DOT * 0.5f, centerY - DOT * 0.5f, DOT, DOT);
        }

        private void DrawLine(float x, float y, float width, float height)
        {
            GUI.color = ShadowColor;
            GUI.DrawTexture(new Rect(x - SHADOW, y - SHADOW, width + SHADOW * 2f, height + SHADOW * 2f), _pixel);
            GUI.color = LineColor;
            GUI.DrawTexture(new Rect(x, y, width, height), _pixel);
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
