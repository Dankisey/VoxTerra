using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Созданный объект одного куска оружия и запись каталога, по которой он сделан.</summary>
    public readonly struct WeaponPieceObject
    {
        public readonly GameObject Instance;
        public readonly WeaponVisualPiece Piece;

        public WeaponPieceObject(GameObject instance, WeaponVisualPiece piece)
        {
            Instance = instance;
            Piece = piece;
        }

        public bool IsShown => Instance != null && Instance.activeSelf;
    }
}
