#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    /// <summary>Одна геометрия форм ECS для окна сцены и игрового отображения.</summary>
    public sealed class CombatantShapeLines
    {
        public readonly struct Line
        {
            public readonly Vector3 Start;
            public readonly Vector3 End;
            public readonly Color Color;

            public Line(Vector3 start, Vector3 end, Color color)
            {
                Start = start;
                End = end;
                Color = color;
            }
        }

        private const int LINE_CAPACITY = 128;
        private const int ZONE_CAPACITY = 2;
        private const int CIRCLE_SEGMENTS = 32;
        private const int BOX_CORNERS = 8;
        private const int AXES = 3;
        private const int X_BIT = 1;
        private const int Y_BIT = 2;
        private const int Z_BIT = 4;
        private const float HALF = 0.5f;
        private const float FULL_TURN = 360f;
        private const float ANY_DAMAGE = 1f;
        private const byte FIRST_ZONE = 0;

        private static readonly Color _voxelColor = new Color(1f, 0.85f, 0.2f, 1f);
        private static readonly Color _separationColor = Color.cyan;
        private static readonly Color _torsoColor = new Color(1f, 0.55f, 0.15f, 1f);
        private static readonly Color _headColor = new Color(1f, 0.2f, 0.3f, 1f);

        private readonly List<Line> _lines = new List<Line>(LINE_CAPACITY);
        private readonly List<CombatHitShape> _zones = new List<CombatHitShape>(ZONE_CAPACITY);
        private readonly Vector3[] _corners = new Vector3[BOX_CORNERS];

        public IReadOnlyList<Line> Lines => _lines;

        public void Clear()
        {
            _lines.Clear();
        }

        public void AddBody(GameEntity body, CombatantShapeMode mode, Transform displayedBody)
        {
            Vector3 feet = displayedBody != null ? displayedBody.position : (Vector3)body.position.Value;
            Quaternion rotation = displayedBody != null ? displayedBody.rotation : (Quaternion)BodyHitboxFinder.RotationOf(body);
            bool showsCollision = mode == CombatantShapeMode.Collision || mode == CombatantShapeMode.All;
            bool showsHitboxes = mode == CombatantShapeMode.Hitboxes || mode == CombatantShapeMode.All;

            if (showsCollision)
                AddVoxelCollision(body, feet);

            if (mode == CombatantShapeMode.All)
                AddSeparation(body, feet);

            if (showsHitboxes)
                AddHitboxes(body, feet, rotation);
        }

        public void AddVoxelCollision(GameEntity body, Vector3 feet)
        {
            if (body.hasCapsuleShape == false)
                return;

            float radius = body.capsuleShape.Radius;
            float halfHeight = body.capsuleShape.Height * HALF;
            Vector3 center = feet + Vector3.up * halfHeight;
            AddBox(center, new Vector3(radius, halfHeight, radius), Quaternion.identity, _voxelColor);
        }

        public void AddSeparation(GameEntity body, Vector3 feet)
        {
            if (body.hasCapsuleShape == false)
                return;

            float radius = body.capsuleShape.Radius;
            Vector3 top = feet + Vector3.up * body.capsuleShape.Height;
            AddCircle(feet, radius);
            AddCircle(top, radius);
            AddLine(feet + Vector3.right * radius, top + Vector3.right * radius, _separationColor);
            AddLine(feet - Vector3.right * radius, top - Vector3.right * radius, _separationColor);
            AddLine(feet + Vector3.forward * radius, top + Vector3.forward * radius, _separationColor);
            AddLine(feet - Vector3.forward * radius, top - Vector3.forward * radius, _separationColor);
        }

        public void AddHitboxes(GameEntity body, Vector3 feet, Quaternion rotation)
        {
            _zones.Clear();
            BodyHitboxFinder.Of(body).AddZonesTo(_zones, feet, rotation, FIRST_ZONE, ANY_DAMAGE);

            foreach (CombatHitShape zone in _zones)
            {
                Quaternion zoneRotation = Quaternion.Euler(0f, zone.Yaw * Mathf.Rad2Deg, 0f);
                Color color = zone.ZoneIndex == BodyHitbox.HEAD_ZONE ? _headColor : _torsoColor;
                AddBox(zone.Position, zone.HalfSize, zoneRotation, color);
            }
        }

        private void AddBox(Vector3 center, Vector3 halfSize, Quaternion rotation, Color color)
        {
            for (int corner = 0; corner < BOX_CORNERS; corner++)
            {
                Vector3 offset = new Vector3(
                    (corner & X_BIT) == 0 ? -halfSize.x : halfSize.x,
                    (corner & Y_BIT) == 0 ? -halfSize.y : halfSize.y,
                    (corner & Z_BIT) == 0 ? -halfSize.z : halfSize.z
                );
                _corners[corner] = center + rotation * offset;
            }

            for (int corner = 0; corner < BOX_CORNERS; corner++)
            {
                for (int axis = 0; axis < AXES; axis++)
                {
                    int bit = X_BIT << axis;

                    if ((corner & bit) == 0)
                        AddLine(_corners[corner], _corners[corner | bit], color);
                }
            }
        }

        private void AddCircle(Vector3 center, float radius)
        {
            Vector3 previous = center + Vector3.right * radius;

            for (int segment = 1; segment <= CIRCLE_SEGMENTS; segment++)
            {
                float angle = FULL_TURN * segment / CIRCLE_SEGMENTS;
                Vector3 current = center + Quaternion.Euler(0f, angle, 0f) * Vector3.right * radius;
                AddLine(previous, current, _separationColor);
                previous = current;
            }
        }

        private void AddLine(Vector3 start, Vector3 end, Color color)
        {
            _lines.Add(new Line(start, end, color));
        }
    }
}
#endif
