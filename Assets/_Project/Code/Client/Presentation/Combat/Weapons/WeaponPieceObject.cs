using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    public readonly struct WeaponPieceObject
    {
        public readonly GameObject Instance;
        public readonly WeaponVisualPiece Piece;
        public readonly MeshRenderer Renderer;

        public WeaponPieceObject(GameObject instance, WeaponVisualPiece piece)
        {
            Instance = instance;
            Piece = piece;
            Renderer = instance != null ? instance.GetComponent<MeshRenderer>() : null;
        }

        public bool IsShown => Instance != null && Instance.activeSelf;
    }
}
