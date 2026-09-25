using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Собирает персонажа из частей каталога: вешает меши на кости и красит их тонировкой.
    /// </summary>
    /// <remarks>
    /// Это отображение, а не логика: сборщик читает набор внешности и строит по нему объекты,
    /// и больше не делает ничего. Решение, какая внешность у персонажа, принимает сервер.
    ///
    /// <b>Смещения в каталоге заданы в осях персонажа</b> — Y вверх, Z вперёд, — а кости
    /// живут в своих осях: у кости предплечья «вверх» смотрит вдоль руки. Перевод считается
    /// по позе покоя, которую вью снимает в <c>Awake</c>. Без перевода каталог пришлось бы
    /// набирать в системе координат каждой кости отдельно, а это не набирается руками.
    ///
    /// Цвет ставится через <see cref="MaterialPropertyBlock"/>, а не отдельным материалом
    /// на часть: свойство тонировки объявлено instanced, поэтому шесть частей с разными
    /// цветами уходят одним инстансовым вызовом.
    /// </remarks>
    public sealed class CharacterAssembler
    {
        private readonly CharacterPartCatalog _catalog;
        private readonly Material _material;
        private readonly Material _outlineMaterial;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        private static readonly int TintId = Shader.PropertyToID("_Tint");

        public CharacterAssembler(CharacterPartCatalog catalog, Material material, Material outlineMaterial)
        {
            _catalog = catalog;
            _material = material;
            _outlineMaterial = outlineMaterial;
        }

        /// <summary>Строит персонажа по набору внешности. Возвращает сборку, которую надо уничтожить при смене.</summary>
        /// <remarks>
        /// Часть, номера которой в каталоге нет, молча пропускается. Это не потеря ошибки:
        /// набор пришёл от сервера, а сервер его уже проверил по тому же каталогу. Дойти сюда
        /// незнакомый номер может только при расхождении версий, и падать из-за него —
        /// значит остаться без персонажа целиком вместо одной недостающей части.
        /// </remarks>
        public CharacterAssembly Assemble(CharacterRigView view, AppearanceSet appearance)
        {
            List<GameObject> objects = new List<GameObject>();
            List<MeshRenderer> renderers = new List<MeshRenderer>();
            Transform torso = null;

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
            {
                if (_catalog.TryGetPart(appearance.MainPart(slot), out CharacterPart part) == false)
                    continue;

                Color tint = appearance.MainTint(slot);

                if (part.Slot == CharacterSlot.Torso)
                {
                    torso = CreateTorso(view, part, tint, objects, renderers);

                    continue;
                }

                CreateOnBone(view, part, tint, objects, renderers);
            }

            for (int i = 0; i < appearance.AttachmentCount; i++)
            {
                if (_catalog.TryGetPart(appearance.Attachment(i), out CharacterPart part) == false)
                    continue;

                CreateOnBone(view, part, Color.white, objects, renderers);
            }

            CharacterAssembly assembly = new CharacterAssembly(view, objects, renderers, torso, _outlineMaterial);

            assembly.FitTorso();

            return assembly;
        }

        private void CreateOnBone(
            CharacterRigView view,
            CharacterPart part,
            Color tint,
            List<GameObject> objects,
            List<MeshRenderer> renderers)
        {
            Transform bone = view.BoneOf(part.Bone);

            if (bone == null)
                return;

            GameObject partObject = CreatePartObject(part, tint, objects, renderers);
            Transform partTransform = partObject.transform;

            partTransform.SetParent(bone, false);

            Quaternion boneRest = view.RestRotationOf(part.Bone);
            Quaternion inverseRest = Quaternion.Inverse(boneRest);

            partTransform.localRotation = inverseRest * Quaternion.Euler(part.Rotation);
            partTransform.localPosition = inverseRest * part.Offset;
        }

        /// <remarks>
        /// Торс — ребёнок объекта арматуры, а не кости: его положение и растяжение
        /// пересчитываются каждый кадр по отрезку между тазом и верхом груди.
        /// </remarks>
        private Transform CreateTorso(
            CharacterRigView view,
            CharacterPart part,
            Color tint,
            List<GameObject> objects,
            List<MeshRenderer> renderers)
        {
            GameObject partObject = CreatePartObject(part, tint, objects, renderers);
            Transform partTransform = partObject.transform;

            partTransform.SetParent(view.transform, false);

            return partTransform;
        }

        private GameObject CreatePartObject(
            CharacterPart part,
            Color tint,
            List<GameObject> objects,
            List<MeshRenderer> renderers)
        {
            GameObject partObject = new GameObject(part.Name);
            MeshRenderer renderer = partObject.AddComponent<MeshRenderer>();

            partObject.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            renderer.sharedMaterial = _material;

            _properties.Clear();
            _properties.SetColor(TintId, tint);
            renderer.SetPropertyBlock(_properties);

            objects.Add(partObject);
            renderers.Add(renderer);

            return partObject;
        }
    }
}
