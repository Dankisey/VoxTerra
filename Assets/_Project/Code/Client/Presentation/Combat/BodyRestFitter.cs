using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Досаживает застрявший снаряд в настоящую модель зоны: наконечник внутри видимого меша части.</summary>
    /// <remarks>
    /// <see cref="BodyRestPlacer"/> выбирает место и наклон в коробке зоны, но коробка — лишь габарит модели в позе
    /// покоя: у торсов срезаны вертикальные рёбра, мышь округлая, спина волколака за холкой ниже коробки, а кости
    /// в кадре ещё и повёрнуты. Поэтому линия древка проверяется по мешам частей зоны в их нынешней позе: наконечник
    /// встаёт за входом в ближнюю часть на выбранную глубину, но не ближе <see cref="BodyRestLook.TipInset"/> к её
    /// выходу. Линия мимо модели шагами сдвигается к середине коробки, затем через середины частей, сохраняя наклон;
    /// если мимо и они — остаётся постановка по коробке. Снаряд дальше следует той части, в которую вошёл: цельный торс гуманоида
    /// стоит между тазом и верхом груди и поворачивается не так, как кость груди. Считается один раз при застревании.
    /// </remarks>
    public sealed class BodyRestFitter
    {
        private const int PULL_STEPS = 4;
        private const float HALF = 0.5f;

        /// <summary>Запас, метры, чтобы начало линии лежало заведомо снаружи всех частей.</summary>
        private const float START_GAP = 0.1f;

        private readonly MeshLineCaster _caster = new MeshLineCaster();
        private readonly List<float> _crossings = new List<float>();

        /// <param name="placement">Постановка по коробке в осях тела от ступней.</param>
        /// <param name="body">
        /// Тело, в осях которого лежит постановка: точка мира = позиция + поворот × точка, без масштаба, как в
        /// <c>FlyingProjectile.ApplyBodyRest</c>. <c>null</c> оставляет постановку по коробке.
        /// </param>
        /// <param name="meshes">Видимые части зоны (<see cref="BodyZoneMeshes"/>); пустой список оставляет постановку по коробке.</param>
        /// <param name="part">Часть, в которую вошёл наконечник и за которой снаряду следовать; <c>null</c> — модель не найдена.</param>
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

        /// <summary>Пробует линию древка с прежним наклоном, проведённую через <paramref name="target"/>.</summary>
        /// <remarks>
        /// Сдвиг идёт только поперёк древка: наклон и сторона стрелка сохраняются. Цели — сначала шаги от места
        /// по коробке к её середине, затем середины самих частей: у плоской головы волколака середина коробки
        /// может прийтись в пустоту между черепом и челюстью.
        /// </remarks>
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

        /// <summary>Сдвиг поперёк линии, который переносит её через <paramref name="target"/>.</summary>
        private static float3 OffsetToLineThrough(float3 target, float3 linePoint, float3 direction)
        {
            float3 fromLine = target - linePoint;

            return fromLine - direction * math.dot(fromLine, direction);
        }

        /// <remarks>
        /// Каждая часть проверяется отдельно: у замкнутого меша между входом и следующим пересечением — его тело,
        /// даже если части налегают друг на друга. Наконечник уходит за вход на выбранную глубину, но не ближе
        /// <see cref="BodyRestLook.TipInset"/> к выходу. Годится наконечник у коробки зоны (с запасом
        /// <see cref="BodyRestLook.ModelMargin"/>): стрела может войти через ухо в череп, но не сядет в часть далеко
        /// от места попадания, например в перепонку хвоста. Из частей берётся самый ранний вход.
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
            float reach = Vector3.Distance(worldPoint, line.Model.center) + line.Model.extents.magnitude + START_GAP;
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

        /// <summary>Глубина за входом: выбранная, но тонкое тело её укорачивает — наконечник не выходит с другой стороны.</summary>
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

        /// <summary>Что общее у всех проб линии одного снаряда: тело, габарит частей в мире, зона, настройки и глубина.</summary>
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
