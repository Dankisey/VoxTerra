using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Собранный персонаж: объекты частей, растяжение торса и видимые состояния — вспышка, призрак, обводка.</summary>
    /// <remarks>
    /// Торс не висит на кости, а стоит на отрезке <c>Hips</c>→<c>UpperChest</c> и тянется по нему:
    /// иначе на стыке с головой при наклоне открывалась бы щель. Считается в осях арматуры —
    /// в мировых масштаб корня вошёл бы дважды.
    /// </remarks>
    public sealed class CharacterAssembly
    {
        private const float HALF = 0.5f;
        private const float UNSTRETCHED = 1f;

        private static readonly int DamageFlashId = Shader.PropertyToID("_DamageFlash");
        private static readonly int DamageFlashColorId = Shader.PropertyToID("_DamageFlashColor");
        private static readonly int GhostId = Shader.PropertyToID("_Ghost");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineCenterId = Shader.PropertyToID("_OutlineCenter");

        private readonly CreatureRigView _view;
        private readonly List<GameObject> _objects;
        private readonly List<MeshRenderer> _renderers;
        private readonly List<MeshRenderer> _outlines = new List<MeshRenderer>();
        private readonly Material _outlineMaterial;
        private readonly Transform _torso;
        private readonly Transform _hips;
        private readonly Transform _upperChest;
        private readonly float _torsoRestLength;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        public CharacterAssembly(
            CreatureRigView view,
            List<GameObject> objects,
            List<MeshRenderer> renderers,
            Transform torso,
            Material outlineMaterial = null
        )
        {
            _view = view;
            _objects = objects;
            _renderers = renderers;
            _torso = torso;
            _outlineMaterial = outlineMaterial;
            _hips = view.BoneOf(CreatureBone.Hips);
            _upperChest = view.BoneOf(CreatureBone.UpperChest);
            _torsoRestLength = HumanRestSizes.Of(view).TorsoLength;
        }

        public CreatureRigView View => _view;

        /// <summary>Ставит торс на отрезок между тазом и верхом груди и тянет его по длине отрезка.</summary>
        public void FitTorso()
        {
            bool canFit = _torso != null && _hips != null && _upperChest != null && _torsoRestLength > 0f;

            if (canFit == false)
                return;

            Transform rig = _view.transform;
            Vector3 from = rig.InverseTransformPoint(_hips.position);
            Vector3 to = rig.InverseTransformPoint(_upperChest.position);
            Vector3 delta = to - from;
            float length = delta.magnitude;

            if (length <= Mathf.Epsilon)
                return;

            Vector3 up = delta / length;
            Quaternion rigInverse = Quaternion.Inverse(rig.rotation);
            Quaternion average = Quaternion.Slerp(rigInverse * _hips.rotation, rigInverse * _upperChest.rotation, HALF);
            Vector3 forward = Vector3.ProjectOnPlane(average * Vector3.forward, up);

            // Корпус наклонён вдоль оси растяжения — «вперёд» вырождается, берём любое перпендикулярное.
            if (forward.sqrMagnitude <= Mathf.Epsilon)
                forward = Vector3.ProjectOnPlane(Vector3.forward, up);

            _torso.localPosition = from;
            _torso.localRotation = Quaternion.LookRotation(forward.normalized, up);
            _torso.localScale = new Vector3(UNSTRETCHED, length / _torsoRestLength, UNSTRETCHED);
        }

        /// <summary>Добавляет к тонировке краткую вспышку, не создавая материалов.</summary>
        public void SetDamageFlash(Color color, float weight)
        {
            float value = Mathf.Clamp01(weight);

            foreach (MeshRenderer renderer in _renderers)
            {
                if (renderer == null)
                    continue;

                renderer.GetPropertyBlock(_properties);
                _properties.SetColor(DamageFlashColorId, color);
                _properties.SetFloat(DamageFlashId, value);
                renderer.SetPropertyBlock(_properties);
            }
        }

        /// <summary>Делает персонажа призраком: серым и дырявым. Одно число на оба — вместе они и читаются призраком.</summary>
        public void SetGhost(float weight)
        {
            float value = Mathf.Clamp01(weight);

            foreach (MeshRenderer renderer in _renderers)
            {
                if (renderer == null)
                    continue;

                renderer.GetPropertyBlock(_properties);
                _properties.SetFloat(GhostId, value);
                renderer.SetPropertyBlock(_properties);
            }
        }

        /// <summary>Зажигает вокруг частей обводку заданного цвета. Нулевая ширина — нет обводки.</summary>
        /// <remarks>
        /// Обводка — отдельные объекты в прозрачной очереди: проход основного шейдера рисуется до соседних
        /// кусков, и следующий кусок затирал обводку предыдущего. Создаются один раз, дальше только включаются.
        /// </remarks>
        public void SetOutline(float width, Color color)
        {
            float value = Mathf.Max(0f, width);

            if (value <= 0f)
            {
                HideOutline();

                return;
            }

            EnsureOutline();

            foreach (MeshRenderer outline in _outlines)
            {
                if (outline == null)
                    continue;

                outline.enabled = true;
                outline.GetPropertyBlock(_properties);
                _properties.SetFloat(OutlineWidthId, value);
                _properties.SetColor(OutlineColorId, color);
                outline.SetPropertyBlock(_properties);
            }
        }

        /// <summary>Убирает все созданные объекты: при смене внешности и уходе персонажа.</summary>
        public void Destroy()
        {
            foreach (GameObject partObject in _objects)
            {
                if (partObject != null)
                    Object.Destroy(partObject);
            }

            _objects.Clear();
            _renderers.Clear();
            _outlines.Clear();
        }

        private void EnsureOutline()
        {
            bool isCreated = _outlines.Count > 0;

            if (isCreated || _outlineMaterial == null)
                return;

            foreach (MeshRenderer renderer in _renderers)
            {
                if (renderer == null || renderer.TryGetComponent(out MeshFilter filter) == false)
                    continue;

                MeshRenderer hull = CreateHull(renderer, filter.sharedMesh);
                _objects.Add(hull.gameObject);
                _outlines.Add(hull);
            }
        }

        /// <remarks>
        /// Оболочка раздувается от центра меша, а не по нормалям — воксельный куб разошёлся бы по граням.
        /// Центр кладётся отсюда: в шейдере его взять неоткуда.
        /// </remarks>
        private MeshRenderer CreateHull(MeshRenderer part, Mesh mesh)
        {
            GameObject hull = new GameObject("Outline");
            hull.transform.SetParent(part.transform, false);
            hull.AddComponent<MeshFilter>().sharedMesh = mesh;

            MeshRenderer hullRenderer = hull.AddComponent<MeshRenderer>();
            hullRenderer.sharedMaterial = _outlineMaterial;
            hullRenderer.shadowCastingMode = ShadowCastingMode.Off;
            hullRenderer.receiveShadows = false;

            Vector3 center = part.localBounds.center;
            hullRenderer.GetPropertyBlock(_properties);
            _properties.SetVector(OutlineCenterId, new Vector4(center.x, center.y, center.z, 0f));
            hullRenderer.SetPropertyBlock(_properties);

            return hullRenderer;
        }

        private void HideOutline()
        {
            foreach (MeshRenderer outline in _outlines)
            {
                if (outline != null)
                    outline.enabled = false;
            }
        }
    }
}
