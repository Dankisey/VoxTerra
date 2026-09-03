using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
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
        private const int SECTOR_SEGMENTS = 16;

        private static readonly Color HipColor = new Color(1f, 0.4f, 1f, 1f);
        private static readonly Color BoxColor = new Color(1f, 0.85f, 0.2f, 1f);
        private static readonly Color HomeColor = new Color(0.3f, 0.8f, 1f, 1f);
        private static readonly Color ProbeColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        private static readonly Color PlantedColor = new Color(0.3f, 1f, 0.4f, 1f);
        private static readonly Color SteppingColor = new Color(1f, 0.4f, 0.3f, 1f);
        private static readonly Color WindupColor = new Color(1f, 0.85f, 0.2f, 1f);
        private static readonly Color ActiveColor = new Color(1f, 0.2f, 0.2f, 1f);
        private static readonly Color RecoveryColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        private static readonly Color VisibilityColor = new Color(0.3f, 1f, 0.7f, 1f);
        private static readonly Color BlockedVisibilityColor = new Color(1f, 0.2f, 0.2f, 1f);
        private static readonly Color ReleasePointColor = new Color(0.4f, 0.8f, 1f, 1f);

        private CharacterView _character;
        private CharacterAnimationSettings _settings;
        private CombatCatalog _combatCatalog;
        private IWorld _world;

        /// <summary>Отдаёт компоненту персонажа, который он рисует. Зовёт реестр при создании.</summary>
        public void Bind(CharacterView character, CharacterAnimationSettings settings, CombatCatalog combatCatalog, IWorld world)
        {
            _character = character;
            _settings = settings;
            _combatCatalog = combatCatalog;
            _world = world;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (_character == null || _character.IsAlive == false || _settings == null)
                return;

            DrawCollisionBox();
            DrawTargetHitbox();
            DrawHip();
            DrawFoot(_character.Feet.LeftHome, _character.Feet.LeftFoot, _character.Feet.IsLeftPlanted);
            DrawFoot(_character.Feet.RightHome, _character.Feet.RightFoot, _character.Feet.IsRightPlanted);
            DrawActiveAttack();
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

        /// <summary>Показывает именно аналитическую капсулу цели, которой пользуется melee query.</summary>
        private void DrawTargetHitbox()
        {
            MovementBody shape = _character.Shape;

            if (shape.Height <= 0f || shape.Radius <= 0f)
                return;

            float segmentHeight = Mathf.Max(0f, shape.Height - shape.Radius * 2f);
            Vector3 bottom = transform.position + Vector3.up * shape.Radius;
            Vector3 top = bottom + Vector3.up * segmentHeight;

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(bottom, shape.Radius);
            Gizmos.DrawWireSphere(top, shape.Radius);
            Gizmos.DrawLine(bottom + Vector3.right * shape.Radius, top + Vector3.right * shape.Radius);
            Gizmos.DrawLine(bottom - Vector3.right * shape.Radius, top - Vector3.right * shape.Radius);
            Gizmos.DrawLine(bottom + Vector3.forward * shape.Radius, top + Vector3.forward * shape.Radius);
            Gizmos.DrawLine(bottom - Vector3.forward * shape.Radius, top - Vector3.forward * shape.Radius);
        }

        /// <summary>Рисует authoring-сектор катаны в текущей фазе и его центральную DDA-линию.</summary>
        private void DrawActiveAttack()
        {
            if (_combatCatalog == null || _character.TryGetCombatAction(out ushort actionId, out byte phaseIndex, out byte comboIndex, out float yaw) == false)
                return;

            if (actionId != (ushort)CombatActionId.Katana)
                return;

            MeleeWeaponDefinition katana = _combatCatalog.Definitions.MeleeWeaponById((ushort)CombatActionId.Katana);

            if (katana == null || comboIndex >= katana.Actions.Count)
                return;

            CombatActionTiming action = katana.Actions[comboIndex];

            if (action.HitShape == null || action.HitShape.Type != CombatHitShapeType.YawSector)
                return;

            CombatHitShape shape = action.HitShape.ToWorld(transform.position, yaw);
            Vector3 origin = new Vector3(
                shape.Position.x,
                shape.Position.y + shape.Height * 0.5f,
                shape.Position.z);
            float halfAngleDegrees = action.HitShape.HalfAngleDegrees;

            Gizmos.color = PhaseColor((CombatActionPhase)phaseIndex);
            DrawSector(origin, yaw, shape.Radius, halfAngleDegrees);
            DrawVisibility(origin, yaw, shape.Radius);
        }

        private void DrawSector(Vector3 origin, float yawRadians, float radius, float halfAngleDegrees)
        {
            Quaternion rotation = Quaternion.Euler(0f, yawRadians * Mathf.Rad2Deg, 0f);
            Vector3 previous = origin + rotation * DirectionAt(-halfAngleDegrees) * radius;

            Gizmos.DrawLine(origin, previous);

            for (int i = 1; i <= SECTOR_SEGMENTS; i++)
            {
                float progress = i / (float)SECTOR_SEGMENTS;
                float angle = Mathf.Lerp(-halfAngleDegrees, halfAngleDegrees, progress);
                Vector3 current = origin + rotation * DirectionAt(angle) * radius;

                Gizmos.DrawLine(previous, current);
                previous = current;
            }

            Gizmos.DrawLine(origin, previous);
        }

        private void DrawVisibility(Vector3 origin, float yawRadians, float radius)
        {
            Vector3 direction = Quaternion.Euler(0f, yawRadians * Mathf.Rad2Deg, 0f) * Vector3.forward;
            float distance = radius;
            float hitDistance = radius;
            bool blocked = _world != null && VoxelRaycast.TryFirstSolid(
                _world,
                new Unity.Mathematics.float3(origin.x, origin.y, origin.z),
                new Unity.Mathematics.float3(direction.x, direction.y, direction.z),
                radius,
                out hitDistance);

            if (blocked)
                distance = hitDistance;

            Vector3 endpoint = origin + direction * distance;

            Gizmos.color = blocked ? BlockedVisibilityColor : VisibilityColor;
            Gizmos.DrawLine(origin, endpoint);
            Gizmos.color = ReleasePointColor;
            Gizmos.DrawWireSphere(endpoint, HOME_MARKER_RADIUS);
        }

        private static Vector3 DirectionAt(float degrees)
        {
            return Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;
        }

        private static Color PhaseColor(CombatActionPhase phase)
        {
            switch (phase)
            {
                case CombatActionPhase.Windup:
                    return WindupColor;

                case CombatActionPhase.Active:
                    return ActiveColor;

                default:
                    return RecoveryColor;
            }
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
            Gizmos.DrawLine(home + Vector3.up * _settings.Legs.GroundProbeUp, home - Vector3.up * _settings.Legs.GroundProbeDown);

            Gizmos.color = isPlanted ? PlantedColor : SteppingColor;
            Gizmos.DrawSphere(foot, FOOT_MARKER_RADIUS);
            Gizmos.DrawLine(home, foot);
        }
#endif
    }
}
