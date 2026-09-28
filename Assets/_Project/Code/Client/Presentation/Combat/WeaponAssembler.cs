using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Создаёт объекты кусков оружия по каталогу и вешает их на кости персонажа.</summary>
    /// <remarks>
    /// Материал общий с частями тела, а цвет у оружия вершинный, поэтому тонировка не ставится вовсе.
    /// </remarks>
    public sealed class WeaponAssembler
    {
        private readonly WeaponVisualCatalog _catalog;
        private readonly Material _material;

        public WeaponAssembler(WeaponVisualCatalog catalog, Material material)
        {
            _catalog = catalog;
            _material = material;
        }

        /// <summary>Возвращает <c>null</c>, если номера нет в каталоге.</summary>
        /// <remarks>
        /// Номер пришёл от сервера и уже проверен; незнакомым он бывает только при расхождении версий,
        /// и лучше остаться без модели, чем без персонажа.
        /// </remarks>
        public WeaponAssembly Assemble(CharacterRigView view, ushort weaponId)
        {
            if (view == null || _catalog == null)
                return null;

            if (_catalog.TryGetWeapon(weaponId, out WeaponVisual weapon) == false)
                return null;

            List<WeaponPieceObject> pieces = new List<WeaponPieceObject>();

            foreach (WeaponVisualPiece piece in weapon.Pieces)
            {
                if (piece.Mesh == null)
                    continue;

                GameObject pieceObject = CreatePieceObject(piece);
                pieces.Add(new WeaponPieceObject(pieceObject, piece));
            }

            return new WeaponAssembly(view, pieces, _material, weapon.StowsInGuard);
        }

        private GameObject CreatePieceObject(WeaponVisualPiece piece)
        {
            GameObject pieceObject = new GameObject(piece.Name);

            pieceObject.AddComponent<MeshFilter>().sharedMesh = piece.Mesh;
            pieceObject.AddComponent<MeshRenderer>().sharedMaterial = _material;

            return pieceObject;
        }
    }
}
