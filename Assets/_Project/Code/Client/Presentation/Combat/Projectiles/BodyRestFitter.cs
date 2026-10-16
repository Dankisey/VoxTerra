using System.Collections.Generic;
using _Project.Code.Shared.Combat.Hitboxes;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Projectiles
{
    /// <summary>Досаживает застрявший снаряд в настоящую модель зоны: наконечник внутри видимого меша части.</summary>
    /// <remarks>
    /// Коробка <see cref="BodyRestPlacer"/> — лишь габарит модели в позе покоя, а кости в кадре ещё и повёрнуты,
    /// поэтому линия древка проверяется по мешам частей зоны в их нынешней позе.
    /// </remarks>
    public sealed class BodyRestFitter
    {
        private const int PULL_STEPS = 4;
        private const float HALF = 0.5f;

        private const float START_GAP_OUTSIDE_PARTS = 0.1f;

        private readonly MeshLineCaster _caster = new MeshLineCaster();
        private readonly List<float> _crossings = new List<float>();

        /// <param name="placement">Постановка по коробке в осях тела от ступней.</param>
        /// <param name="body">Тело, в осях которого лежит постановка, без масштаба, как в <c>FlyingProjectile.ApplyBodyRest</c>.</param>
        /// <param name="part">Часть, в которую вошёл наконечник и за которой снаряду следовать; <c>null</c> — модель не найдена.</param>
        /// <remarks>
        /// Середины частей пробуются после шагов к середине коробки: у плоской головы волколака середина коробки
        /// может прийтись в пустоту между черепом и челюстью.
        /// </remarks>
        public BodyRestPlacement Fit(
            BodyRestPlacement placement,
            BodyBox zone,
            Transform body,
            IReadOnlyList<MeshFilter> meshes,
            BodyRestLook look,
            out Transform part
        )
        {
            part = null;
            bool canFit = body != null && meshes != null && meshes.Count > 0;

            if (canFit == false || TryGetBounds(meshes, out Bounds model) == false)
                return placement;

            BodyRestLine line = new BodyRestLine(body, model, zone, look, placement.Depth);
            float3 middle = zone.Center;

            for (int step = 0; step <= PULL_STEPS; step++)
            {
                float3 target = math.lerp(placement.Entry, middle, (float)step / PULL_STEPS);

                if (TryFitThrough(line, target, placement, meshes, out BodyRestPlacement fitted, out part))
                    return fitted;
            }

            foreach (MeshFilter mesh in meshes)
            {
                if (mesh == null || mesh.TryGetComponent(out MeshRenderer renderer) == false)
                    continue;

                float3 partMiddle = line.ToBody(renderer.bounds.center);

                if (TryFitThrough(line, partMiddle, placement, meshes, out BodyRestPlacement fitted, out part))
                    return fitted;
            }

            return placement;
        }

        /// <remarks>Сдвиг идёт только поперёк древка: наклон и сторона стрелка сохраняются.</remarks>
        private bool TryFitThrough(
            BodyRestLine line,
            float3 target,
            BodyRestPlacement placement,
            IReadOnlyList<MeshFilter> meshes,
            out BodyRestPlacement fitted,
            out Transform part
        )
        {
            fitted = placement;
            float3 direction = placement.Direction;
            float3 point = placement.Entry + OffsetToLineThrough(target, placement.Entry, direction);
            bool isFound = TryFindNearestPart(line, point, direction, meshes, out float3 entry, out float3 tip, out part);

            if (isFound == false)
                return false;

            fitted = new BodyRestPlacement(tip, direction, placement.RollDegrees, entry, placement.Depth);

            return true;
        }

        private static float3 OffsetToLineThrough(float3 target, float3 linePoint, float3 direction)
        {
            float3 fromLine = target - linePoint;

            return fromLine - direction * math.dot(fromLine, direction);
        }

        /// <remarks>
        /// Каждая часть проверяется отдельно: у замкнутого меша между входом и следующим пересечением — его тело,
        /// даже если части налегают. Наконечник у коробки зоны не даёт стреле сесть далеко от места попадания,
        /// например в перепонку хвоста.
        /// </remarks>
        private bool TryFindNearestPart(
            BodyRestLine line,
            float3 point,
            float3 direction,
            IReadOnlyList<MeshFilter> meshes,
            out float3 entry,
            out float3 tip,
            out Transform part
        )
        {
            entry = default;
            tip = default;
            part = null;
            float nearest = float.MaxValue;
            Vector3 worldPoint = line.Body.position + line.Body.rotation * (Vector3)point;
            Vector3 worldDirection = line.Body.rotation * (Vector3)direction;
            float reach = Vector3.Distance(worldPoint, line.Model.center) + line.Model.extents.magnitude + START_GAP_OUTSIDE_PARTS;
            Vector3 start = worldPoint - worldDirection * reach;

            foreach (MeshFilter mesh in meshes)
            {
                _caster.FindCrossings(mesh, start, worldDirection, reach * 2f, _crossings);

                for (int index = 0; index + 1 < _crossings.Count; index += 2)
                {
                    float distance = _crossings[index] - reach;
                    float thickness = _crossings[index + 1] - _crossings[index];
                    float3 candidateEntry = point + direction * distance;
                    float3 candidateTip = candidateEntry + direction * DepthInside(thickness, line);

                    if (IsNearZone(candidateTip, line.Zone, line.Look.ModelMargin) == false)
                        continue;

                    if (distance < nearest)
                    {
                        nearest = distance;
                        entry = candidateEntry;
                        tip = candidateTip;
                        part = mesh.transform;
                    }

                    break;
                }
            }

            return part != null;
        }

        /// <remarks>Тонкое тело укорачивает глубину, чтобы наконечник не вышел с другой стороны.</remarks>
        private static float DepthInside(float thickness, BodyRestLine line)
        {
            float deepest = math.max(thickness - line.Look.TipInset, thickness * HALF);

            return math.min(line.Depth, deepest);
        }

        private static bool IsNearZone(float3 point, BodyBox zone, float margin)
        {
            float3 limit = zone.Size * HALF + margin;

            return math.all(math.abs(point - zone.Center) <= limit);
        }

        private static bool TryGetBounds(IReadOnlyList<MeshFilter> meshes, out Bounds bounds)
        {
            bounds = default;
            bool hasBounds = false;

            foreach (MeshFilter filter in meshes)
            {
                if (filter == null || filter.TryGetComponent(out MeshRenderer renderer) == false)
                    continue;

                if (hasBounds)
                    bounds.Encapsulate(renderer.bounds);
                else
                    bounds = renderer.bounds;

                hasBounds = true;
            }

            return hasBounds;
        }

        private readonly struct BodyRestLine
        {
            public readonly Transform Body;
            public readonly Bounds Model;
            public readonly BodyBox Zone;
            public readonly BodyRestLook Look;
            public readonly float Depth;

            public BodyRestLine(Transform body, Bounds model, BodyBox zone, BodyRestLook look, float depth)
            {
                Body = body;
                Model = model;
                Zone = zone;
                Look = look;
                Depth = depth;
            }

            public float3 ToBody(Vector3 world)
            {
                return Quaternion.Inverse(Body.rotation) * (world - Body.position);
            }
        }
    }
}
