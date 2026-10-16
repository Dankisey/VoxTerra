using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    /// <summary>Рисует на всех частях бойца обводку состояния и призрак невидимости.</summary>
    /// <remarks>
    /// Состав меняют сборщики и сообщают событием. Неизменные части и вид не требуют повторной записи свойств.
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

        private readonly CombatantRenderParts _renderParts;
        private readonly Material _outlineMaterial;
        private readonly List<MeshRenderer> _found = new List<MeshRenderer>();
        private readonly Dictionary<MeshRenderer, MeshRenderer> _hullsByPart = new Dictionary<MeshRenderer, MeshRenderer>();
        private readonly HashSet<MeshRenderer> _hulls = new HashSet<MeshRenderer>();
        private readonly List<MeshRenderer> _goneParts = new List<MeshRenderer>();
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        private CombatantBodyLook _appliedLook;
        private bool _hasAppliedLook;
        private bool _hasPartsChanged = true;

        public BodyStatePainter(CombatantRenderParts renderParts, Material outlineMaterial)
        {
            _renderParts = renderParts;
            _renderParts.Changed += OnPartsChanged;
            _outlineMaterial = outlineMaterial;
        }

        public void Paint(in CombatantBodyLook look)
        {
            bool needsPaint = _hasPartsChanged || _hasAppliedLook == false || look.SameAs(_appliedLook) == false;

            if (needsPaint == false)
                return;

            if (_hasPartsChanged)
            {
                _hasPartsChanged = false;
                _renderParts.CollectMeshesInto(_found);
                ForgetGoneParts();
            }

            foreach (MeshRenderer part in _found)
            {
                if (part == null)
                    continue;

                PaintGhost(part, look.Ghost);
                PaintOutline(part, look);
            }

            _appliedLook = look;
            _hasAppliedLook = true;
        }

        public void Destroy()
        {
            _renderParts.Changed -= OnPartsChanged;

            foreach (MeshRenderer hull in _hulls)
                DestroyHull(hull);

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
            _renderParts.Add(hull, RenderPartKind.Outline);

            return true;
        }

        private void OnPartsChanged()
        {
            _hasPartsChanged = true;
        }

        private void DestroyHull(MeshRenderer hull)
        {
            _renderParts.Remove(hull);

            if (hull == null)
                return;

            if (Application.isPlaying)
                Object.Destroy(hull.gameObject);
            else
                Object.DestroyImmediate(hull.gameObject);
        }

        /// <remarks>Удаление из состава опережает отложенный Destroy: оболочка снимается вместе с частью.</remarks>
        private void ForgetGoneParts()
        {
            _goneParts.Clear();

            foreach (KeyValuePair<MeshRenderer, MeshRenderer> pair in _hullsByPart)
            {
                bool hasGone = pair.Key == null || pair.Value == null || _found.Contains(pair.Key) == false;

                if (hasGone)
                    _goneParts.Add(pair.Key);
            }

            foreach (MeshRenderer part in _goneParts)
            {
                MeshRenderer hull = _hullsByPart[part];
                DestroyHull(hull);
                _hulls.Remove(hull);
                _hullsByPart.Remove(part);
            }
        }
    }
}
