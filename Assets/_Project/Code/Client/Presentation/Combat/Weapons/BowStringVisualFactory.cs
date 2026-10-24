using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    public sealed class BowStringVisualFactory
    {
        public BowStringVisual Create(IReadOnlyList<WeaponPieceObject> pieces, Material material, CombatantRenderParts renderParts = null)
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
    }
}
