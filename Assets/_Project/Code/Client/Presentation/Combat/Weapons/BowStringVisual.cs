using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    /// <summary>Тетива следует за кистью при натяжении и сама возвращается после отпускания; стрела следует ноку.</summary>
    /// <remarks>Тетива не запечена в меш лука: натянутой её строят здесь, из двух вытянутых кубов.</remarks>
    public sealed class BowStringVisual
    {
        private const float STRING_THICKNESS = CharacterCatalogLimits.ART_VOXEL_SIZE * 0.5f;
        private const float MIN_SEGMENT_LENGTH = 1e-4f;
        private const float HALF = 0.5f;

        private readonly CombatantRenderParts _renderParts;
        private readonly MeshRenderer _upperRenderer;
        private readonly MeshRenderer _lowerRenderer;
        private readonly Transform _bow;
        private readonly Transform _nock;
        private readonly Transform _upperString;
        private readonly Transform _lowerString;
        private readonly Vector3 _upperTip;
        private readonly Vector3 _lowerTip;
        private readonly Vector3 _relaxedNock;

        private Vector3 _drawnNock;

        private BowStringVisual(Transform bow, Transform nock, Material material, Bounds bowBounds, CombatantRenderParts renderParts)
        {
            _bow = bow;
            _renderParts = renderParts;
            _nock = nock;

            float inset = STRING_THICKNESS * HALF;
            float x = bowBounds.center.x;
            float z = bowBounds.min.z + inset;

            _upperTip = new Vector3(x, bowBounds.max.y - inset, z);
            _lowerTip = new Vector3(x, bowBounds.min.y + inset, z);
            _relaxedNock = new Vector3(x, bowBounds.center.y, z);
            _upperString = CreateSegment("Upper String", bow, material);
            _lowerString = CreateSegment("Lower String", bow, material);

            _upperRenderer = _upperString.GetComponent<MeshRenderer>();
            _lowerRenderer = _lowerString.GetComponent<MeshRenderer>();
            _renderParts?.Add(_upperRenderer, RenderPartKind.Weapon);
            _renderParts?.Add(_lowerRenderer, RenderPartKind.Weapon);

            Reset();
        }

        /// <summary>Возвращает <c>null</c>, если у оружия нет лука со стрелой: тетива нужна только луку.</summary>
        public static BowStringVisual Create(IReadOnlyList<WeaponPieceObject> pieces, Material material, CombatantRenderParts renderParts = null)
        {
            Transform bow = null;
            Transform nock = null;

            foreach (WeaponPieceObject piece in pieces)
            {
                if (piece.Instance == null)
                    continue;

                if (piece.Piece.IsPosed)
                    bow = piece.Instance.transform;

                if (piece.Piece.IsOnBowString)
                    nock = piece.Instance.transform;
            }

            if (bow == null || nock == null || material == null)
                return null;

            MeshFilter bowFilter = bow.GetComponent<MeshFilter>();

            if (bowFilter == null || bowFilter.sharedMesh == null)
                return null;

            return new BowStringVisual(bow, nock, material, bowFilter.sharedMesh.bounds, renderParts);
        }

        public void ChangeBone(CreatureBone bone)
        {
            _renderParts?.ChangeBone(_upperRenderer, bone);
            _renderParts?.ChangeBone(_lowerRenderer, bone);
        }

        public void RemoveParts()
        {
            _renderParts?.Remove(_upperRenderer);
            _renderParts?.Remove(_lowerRenderer);
        }

        public void Reset()
        {
            _drawnNock = _relaxedNock;
            PlaceSegment(_upperString, _upperTip, _relaxedNock);
            PlaceSegment(_lowerString, _lowerTip, _relaxedNock);
        }

        /// <summary>Возвращает обе половины из последней точки натяжения; кисть после выпуска их больше не ведёт.</summary>
        public void Release(float share)
        {
            Vector3 nock = Vector3.Lerp(_drawnNock, _relaxedNock, Mathf.Clamp01(share));
            PlaceSegment(_upperString, _upperTip, nock);
            PlaceSegment(_lowerString, _lowerTip, nock);
        }

        public void Apply(Vector3 stringHandPosition, Vector3 aimDirection)
        {
            if (_bow.gameObject.activeInHierarchy == false)
                return;

            Vector3 localNock = _bow.InverseTransformPoint(stringHandPosition);
            _drawnNock = localNock;

            PlaceSegment(_upperString, _upperTip, localNock);
            PlaceSegment(_lowerString, _lowerTip, localNock);

            if (_nock.gameObject.activeInHierarchy == false)
                return;

            bool hasAim = aimDirection.sqrMagnitude >= MIN_SEGMENT_LENGTH * MIN_SEGMENT_LENGTH;
            Vector3 direction = hasAim ? aimDirection.normalized : _bow.forward;

            _nock.SetPositionAndRotation(stringHandPosition, Quaternion.FromToRotation(Vector3.up, direction));
        }

        private static Transform CreateSegment(string name, Transform parent, Material material)
        {
            GameObject segment = new GameObject(name);
            MeshFilter filter = segment.AddComponent<MeshFilter>();
            MeshRenderer renderer = segment.AddComponent<MeshRenderer>();

            filter.sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            renderer.sharedMaterial = material;
            segment.transform.SetParent(parent, false);

            return segment.transform;
        }

        private static void PlaceSegment(Transform segment, Vector3 from, Vector3 to)
        {
            Vector3 direction = to - from;
            float length = direction.magnitude;

            if (length < MIN_SEGMENT_LENGTH)
                return;

            segment.localPosition = (from + to) * HALF;
            segment.localRotation = Quaternion.FromToRotation(Vector3.up, direction / length);
            segment.localScale = new Vector3(STRING_THICKNESS, length, STRING_THICKNESS);
        }
    }
}
