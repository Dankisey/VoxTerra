using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Рисует в сцене то, что иначе видно только по числам: коробку столкновений, дома стоп,
    /// щуп опоры и точки, в которые шагатель поставил стопы.
    /// </summary>
    /// <remarks>
    /// <b>Зачем это существует.</b> Габарит собранной модели и коробка столкновений
    /// не совпадают <b>сознательно</b>: кисти и стопы обязаны выходить за коробку, иначе шаг
    /// не читается. Значит запретить расхождение тестом нельзя — можно только сделать его
    /// видимым, чтобы «стопа встала в стену» и «модель шире проёма» ловились глазами
    /// за секунду, а не по числам в логе.
    ///
    /// Компонент вешает на арматуру реестр персонажей, и только в редакторе: в билд он
    /// не попадает вовсе. Ни своего состояния, ни логики у него нет — он читает то, что уже
    /// посчитали шагатель и мост.
    ///
    /// Гизмо рисуются в <c>OnDrawGizmos</c>, а не по выделению: смотреть на них надо, пока
    /// персонаж бежит, а не пока он выделен в иерархии.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CharacterGizmos : MonoBehaviour
    {
        private const float FOOT_MARKER_RADIUS = 0.03f;
        private const float HOME_MARKER_RADIUS = 0.05f;
        private const float HIP_MARKER_RADIUS = 0.04f;

        private static readonly Color HipColor = new Color(1f, 0.4f, 1f, 1f);
        private static readonly Color BoxColor = new Color(1f, 0.85f, 0.2f, 1f);
        private static readonly Color HomeColor = new Color(0.3f, 0.8f, 1f, 1f);
        private static readonly Color ProbeColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        private static readonly Color PlantedColor = new Color(0.3f, 1f, 0.4f, 1f);
        private static readonly Color SteppingColor = new Color(1f, 0.4f, 0.3f, 1f);

        private CharacterView _character;
        private CharacterAnimationSettings _settings;

        /// <summary>Отдаёт компоненту персонажа, который он рисует. Зовёт реестр при создании.</summary>
        public void Bind(CharacterView character, CharacterAnimationSettings settings)
        {
            _character = character;
            _settings = settings;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (_character == null || _character.IsAlive == false || _settings == null)
                return;

            DrawCollisionBox();
            DrawHip();
            DrawFoot(_character.Feet.LeftHome, _character.Feet.LeftFoot, _character.Feet.IsLeftPlanted);
            DrawFoot(_character.Feet.RightHome, _character.Feet.RightFoot, _character.Feet.IsRightPlanted);
        }

        /// <remarks>
        /// Таз и шар достижимости вокруг него — главные числа новой постановки: оба
        /// ограничения ног считаются от этой точки. Стопа, прижатая к поверхности шара,
        /// означает, что тело едет быстрее, чем ноги успевают переставляться, — и это видно
        /// сразу, без лога.
        /// </remarks>
        private void DrawHip()
        {
            Vector3 hip = _character.Feet.Hip;

            Gizmos.color = HipColor;
            Gizmos.DrawLine(transform.position, hip);
            Gizmos.DrawWireSphere(hip, HIP_MARKER_RADIUS);
            Gizmos.DrawLine(hip, _character.Feet.LeftFoot);
            Gizmos.DrawLine(hip, _character.Feet.RightFoot);
        }

        /// <remarks>
        /// Коробка рисуется от <b>ступней</b>, а не от центра: позиция сущности — это точка
        /// опоры, и на этом стоит вся проверка земли. Нарисовать её от центра значило бы
        /// показывать не то, чем считает симуляция.
        /// </remarks>
        private void DrawCollisionBox()
        {
            MovementBody shape = _character.Shape;

            if (shape.Height <= 0f)
                return;

            Vector3 feet = transform.position;
            Vector3 size = new Vector3(shape.Radius * 2f, shape.Height, shape.Radius * 2f);

            Gizmos.color = BoxColor;
            Gizmos.DrawWireCube(feet + Vector3.up * (shape.Height * 0.5f), size);
        }

        /// <remarks>
        /// Три вещи на одну стопу: дом — куда её тянет тело, щуп — где она искала опору,
        /// и сама точка постановки. Отъехавшая от дома дальше предела стопа видна сразу,
        /// а цвет отвечает на «она стоит или летит».
        /// </remarks>
        private void DrawFoot(Vector3 home, Vector3 foot, bool isPlanted)
        {
            Gizmos.color = HomeColor;
            Gizmos.DrawWireSphere(home, HOME_MARKER_RADIUS);

            Gizmos.color = ProbeColor;
            Gizmos.DrawLine(home + Vector3.up * _settings.GroundProbeUp, home - Vector3.up * _settings.GroundProbeDown);

            Gizmos.color = isPlanted ? PlantedColor : SteppingColor;
            Gizmos.DrawSphere(foot, FOOT_MARKER_RADIUS);
            Gizmos.DrawLine(home, foot);
        }
#endif
    }
}
