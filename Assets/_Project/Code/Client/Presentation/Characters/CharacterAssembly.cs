using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Собранный персонаж: созданные объекты частей и всё, что нужно, чтобы тянуть торс.
    /// </summary>
    /// <remarks>
    /// Торс — единственная часть, которую мало один раз повесить на кость. Он не ребёнок
    /// кости вовсе: он стоит на отрезке <c>Hips</c>→<c>UpperChest</c> и растягивается по нему.
    /// Иначе на единственном стыке модели — голова и торс — при любом наклоне корпуса
    /// открывалась бы щель либо голова тонула бы в торсе.
    ///
    /// Растяжение считается в осях объекта арматуры, а не в мировых: масштаб корня выводится
    /// из высоты формы столкновений, и в мировых осях он входил бы в расчёт дважды.
    /// </remarks>
    public sealed class CharacterAssembly
    {
        private readonly CharacterRigView _view;
        private readonly List<GameObject> _objects;
        private readonly List<MeshRenderer> _renderers;
        private readonly List<MeshRenderer> _outlines = new List<MeshRenderer>();
        private readonly Material _outlineMaterial;
        private readonly Transform _torso;
        private readonly Transform _hips;
        private readonly Transform _upperChest;
        private readonly float _torsoRestLength;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        private static readonly int DamageFlashId = Shader.PropertyToID("_DamageFlash");
        private static readonly int DamageFlashColorId = Shader.PropertyToID("_DamageFlashColor");
        private static readonly int GhostId = Shader.PropertyToID("_Ghost");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineCenterId = Shader.PropertyToID("_OutlineCenter");

        public CharacterAssembly(
            CharacterRigView view,
            List<GameObject> objects,
            List<MeshRenderer> renderers,
            Transform torso,
            Material outlineMaterial = null)
        {
            _outlineMaterial = outlineMaterial;
            _view = view;
            _objects = objects;
            _renderers = renderers;
            _torso = torso;
            _hips = view.BoneOf(HumanBodyBones.Hips);
            _upperChest = view.BoneOf(HumanBodyBones.UpperChest);
            _torsoRestLength = view.TorsoRestLength;
        }

        public CharacterRigView View => _view;

        /// <summary>Ставит торс на отрезок между тазом и верхом груди и тянет его по длине отрезка.</summary>
        public void FitTorso()
        {
            if (_torso == null || _hips == null || _upperChest == null || _torsoRestLength <= 0f)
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
            Quaternion average = Quaternion.Slerp(rigInverse * _hips.rotation, rigInverse * _upperChest.rotation, 0.5f);
            Vector3 forward = Vector3.ProjectOnPlane(average * Vector3.forward, up);

            // Корпус наклонён ровно вдоль оси растяжения — направление «вперёд» вырождается.
            // Берём любое перпендикулярное: крен вокруг оси в этот момент всё равно не виден.
            if (forward.sqrMagnitude <= Mathf.Epsilon)
                forward = Vector3.ProjectOnPlane(Vector3.forward, up);

            _torso.localPosition = from;
            _torso.localRotation = Quaternion.LookRotation(forward.normalized, up);
            _torso.localScale = new Vector3(1f, length / _torsoRestLength, 1f);
        }

        /// <summary>Добавляет к исходной тонировке краткую вспышку, не создавая материалов.</summary>
        public void SetDamageFlash(Color color, float weight)
        {
            for (int index = 0; index < _renderers.Count; index++)
            {
                MeshRenderer renderer = _renderers[index];

                if (renderer == null)
                    continue;

                renderer.GetPropertyBlock(_properties);
                _properties.SetColor(DamageFlashColorId, color);
                _properties.SetFloat(DamageFlashId, Mathf.Clamp01(weight));
                renderer.SetPropertyBlock(_properties);
            }
        }

        /// <summary>Делает персонажа призраком: серым и дырявым.</summary>
        /// <remarks>
        /// Одно число на всё состояние: и обесцвечивание, и доля выброшенных пикселей считаются
        /// от него внутри шейдера. Второй параметр означал бы, что «серый» и «прозрачный»
        /// можно развести, а разводить их незачем — вместе они и читаются как призрак.
        /// </remarks>
        public void SetGhost(float weight)
        {
            float value = Mathf.Clamp01(weight);

            for (int index = 0; index < _renderers.Count; index++)
            {
                MeshRenderer renderer = _renderers[index];

                if (renderer == null)
                    continue;

                renderer.GetPropertyBlock(_properties);
                _properties.SetFloat(GhostId, value);
                renderer.SetPropertyBlock(_properties);
            }
        }

        /// <summary>
        /// Зажигает вокруг частей обводку заданного цвета. Нулевая ширина означает «нет».
        /// </summary>
        /// <remarks>
        /// <b>Обводка — это отдельные объекты в прозрачной очереди, а не проход основного
        /// шейдера.</b> Персонаж собран из отдельных кусков, и проход в непрозрачной очереди
        /// рисуется сразу после своего куска — то есть до того, как в глубину попали соседние.
        /// Следующий кусок затирал обводку предыдущего, и снаружи это выглядело как «обводка
        /// появляется через раз и не везде».
        ///
        /// Объекты создаются один раз при первом включении и дальше только включаются
        /// и выключаются: создавать их на каждое попадание в кадр дороже, чем держать
        /// выключенными.
        ///
        /// Каждому куску отдаётся центр его меша: оболочка раздувается от центра, а не
        /// по нормалям, иначе воксельный куб разошёлся бы по граням. Центр приходится класть
        /// отсюда — в шейдере его взять неоткуда.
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

            for (int index = 0; index < _outlines.Count; index++)
            {
                MeshRenderer outline = _outlines[index];

                if (outline == null)
                    continue;

                outline.enabled = true;
                outline.GetPropertyBlock(_properties);
                _properties.SetFloat(OutlineWidthId, value);
                _properties.SetColor(OutlineColorId, color);
                outline.SetPropertyBlock(_properties);
            }
        }

        /// <summary>Создаёт оболочки по одной на каждую часть тела. Только в первый раз.</summary>
        private void EnsureOutline()
        {
            if (_outlines.Count > 0 || _outlineMaterial == null)
                return;

            for (int index = 0; index < _renderers.Count; index++)
            {
                MeshRenderer renderer = _renderers[index];

                if (renderer == null || renderer.TryGetComponent(out MeshFilter filter) == false)
                    continue;

                GameObject hull = new GameObject("Outline");
                hull.transform.SetParent(renderer.transform, false);
                hull.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;

                MeshRenderer hullRenderer = hull.AddComponent<MeshRenderer>();
                hullRenderer.sharedMaterial = _outlineMaterial;
                hullRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                hullRenderer.receiveShadows = false;

                Vector3 center = renderer.localBounds.center;
                hullRenderer.GetPropertyBlock(_properties);
                _properties.SetVector(OutlineCenterId, new Vector4(center.x, center.y, center.z, 0f));
                hullRenderer.SetPropertyBlock(_properties);

                _objects.Add(hull);
                _outlines.Add(hullRenderer);
            }
        }

        private void HideOutline()
        {
            for (int index = 0; index < _outlines.Count; index++)
            {
                if (_outlines[index] != null)
                    _outlines[index].enabled = false;
            }
        }

        /// <summary>Убирает все созданные объекты. Зовётся при смене внешности и при уходе персонажа.</summary>
        public void Destroy()
        {
            for (int i = 0; i < _objects.Count; i++)
            {
                if (_objects[i] != null)
                    Object.Destroy(_objects[i]);
            }

            _objects.Clear();
            _renderers.Clear();
            _outlines.Clear();
        }
    }
}
