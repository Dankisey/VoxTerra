using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Рисует на всех частях бойца обводку состояния и призрак невидимости.</summary>
    /// <remarks>
    /// Части берутся из иерархии сетевого объекта, а не у вью: тела персонажа и существа собираются по-разному.
    /// Иерархия пересобирается (внешность, оружие, позднее тело существа), поэтому части перечитываются каждый кадр.
    ///
    /// Обводка — отдельные оболочки в прозрачной очереди: проход основного шейдера затирал бы обводку соседнего
    /// куска. Оболочка раздувается от центра меша, а не по нормалям — воксельный куб разошёлся бы по граням.
    /// </remarks>
    public sealed class BodyStatePainter
    {
        private const string HULL_NAME = "Outline";
        private const float MIN_GHOST = 0f;
        private const float MAX_GHOST = 1f;

        private static readonly int _ghostId = Shader.PropertyToID("_Ghost");
        private static readonly int _outlineWidthId = Shader.PropertyToID("_OutlineWidth");
        private static readonly int _outlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int _outlineCenterId = Shader.PropertyToID("_OutlineCenter");

        private readonly Transform _root;
        private readonly Material _outlineMaterial;
        private readonly List<MeshRenderer> _found = new List<MeshRenderer>();
        private readonly Dictionary<MeshRenderer, MeshRenderer> _hullsByPart = new Dictionary<MeshRenderer, MeshRenderer>();
        private readonly HashSet<MeshRenderer> _hulls = new HashSet<MeshRenderer>();
        private readonly List<MeshRenderer> _goneParts = new List<MeshRenderer>();
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        public BodyStatePainter(Transform root, Material outlineMaterial)
        {
            _root = root;
            _outlineMaterial = outlineMaterial;
        }

        public void Paint(in CombatantBodyLook look)
        {
            if (_root == null)
                return;

            ForgetGoneParts();
            _root.GetComponentsInChildren(true, _found);

            foreach (MeshRenderer part in _found)
            {
                bool isOwnHull = _hulls.Contains(part);

                if (isOwnHull)
                    continue;

                PaintGhost(part, look.Ghost);
                PaintOutline(part, look);
            }
        }

        public void Destroy()
        {
            foreach (MeshRenderer hull in _hulls)
            {
                if (hull != null)
                    Object.Destroy(hull.gameObject);
            }

            _hulls.Clear();
            _hullsByPart.Clear();
        }

        private void PaintGhost(MeshRenderer part, float ghost)
        {
            part.GetPropertyBlock(_properties);
            _properties.SetFloat(_ghostId, Mathf.Clamp(ghost, MIN_GHOST, MAX_GHOST));
            part.SetPropertyBlock(_properties);
        }

        private void PaintOutline(MeshRenderer part, in CombatantBodyLook look)
        {
            bool hasHull = _hullsByPart.TryGetValue(part, out MeshRenderer hull);

            if (look.HasOutline == false)
            {
                if (hasHull)
                    hull.enabled = false;

                return;
            }

            if (hasHull == false && TryCreateHull(part, out hull) == false)
                return;

            hull.enabled = true;
            hull.GetPropertyBlock(_properties);
            _properties.SetFloat(_outlineWidthId, look.OutlineWidth);
            _properties.SetColor(_outlineColorId, look.OutlineColor);
            hull.SetPropertyBlock(_properties);
        }

        /// <remarks>Центр меша кладётся отсюда: в шейдере его взять неоткуда.</remarks>
        private bool TryCreateHull(MeshRenderer part, out MeshRenderer hull)
        {
            hull = null;

            if (_outlineMaterial == null || part.TryGetComponent(out MeshFilter filter) == false || filter.sharedMesh == null)
                return false;

            GameObject hullObject = new GameObject(HULL_NAME);
            hullObject.transform.SetParent(part.transform, false);
            hullObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;

            hull = hullObject.AddComponent<MeshRenderer>();
            hull.sharedMaterial = _outlineMaterial;
            hull.shadowCastingMode = ShadowCastingMode.Off;
            hull.receiveShadows = false;

            Vector3 center = part.localBounds.center;
            hull.GetPropertyBlock(_properties);
            _properties.SetVector(_outlineCenterId, new Vector4(center.x, center.y, center.z, 0f));
            hull.SetPropertyBlock(_properties);

            _hulls.Add(hull);
            _hullsByPart.Add(part, hull);

            return true;
        }

        /// <remarks>Ушедшая часть уносит свою оболочку с собой — она её ребёнок; здесь только забываем обе.</remarks>
        private void ForgetGoneParts()
        {
            _goneParts.Clear();

            foreach (KeyValuePair<MeshRenderer, MeshRenderer> pair in _hullsByPart)
            {
                if (pair.Key == null || pair.Value == null)
                    _goneParts.Add(pair.Key);
            }

            foreach (MeshRenderer part in _goneParts)
            {
                _hulls.Remove(_hullsByPart[part]);
                _hullsByPart.Remove(part);
            }
        }
    }
}
