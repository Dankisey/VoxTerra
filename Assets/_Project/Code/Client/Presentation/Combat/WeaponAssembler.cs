using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Создаёт объекты кусков оружия по каталогу и вешает их на кости персонажа.</summary>
    /// <remarks>
    /// Устроен как <see cref="CharacterAssembler"/> и по той же причине: это отображение,
    /// а не логика. Решение «какое оружие надето» принимает сервер, сборщик только строит
    /// по номеру объекты.
    ///
    /// Материал общий с частями тела: цвет у оружия свой, вершинный, и тонировка ему не нужна.
    /// Поэтому <c>MaterialPropertyBlock</c> здесь не ставится вовсе — блок по умолчанию
    /// оставляет белую тонировку, то есть вершинный цвет как есть.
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

        /// <summary>
        /// Строит оружие по его номеру. Возвращает <c>null</c>, если номера в каталоге нет.
        /// </summary>
        /// <remarks>
        /// Незнакомый номер молча пропускается ровно по той же причине, что и незнакомая
        /// часть тела: он приехал от сервера, сервер его уже проверил, и дойти сюда номер
        /// может только при расхождении версий. Падать из-за него — значит остаться
        /// без персонажа целиком вместо одной недостающей модели.
        /// </remarks>
        public WeaponAssembly Assemble(CharacterRigView view, ushort weaponId)
        {
            if (view == null || _catalog == null || _catalog.TryGetWeapon(weaponId, out WeaponVisual weapon) == false)
                return null;

            List<WeaponPieceObject> pieces = new List<WeaponPieceObject>();

            for (int index = 0; index < weapon.Pieces.Count; index++)
            {
                WeaponVisualPiece piece = weapon.Pieces[index];

                if (piece.Mesh == null)
                    continue;

                pieces.Add(new WeaponPieceObject(CreatePieceObject(piece), piece));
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
