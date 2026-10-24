using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Combatants;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    public sealed class WeaponAssembler
    {
        private const ushort NO_WEAPON = 0;

        private readonly WeaponVisualCatalog _catalog;
        private readonly Material _material;
        private readonly MissingVisualLog _missingVisuals = new MissingVisualLog("Weapon");
        private readonly BonePlacement _bonePlacement;
        private readonly BowStringVisualFactory _bowStringVisualFactory;

        public WeaponAssembler(WeaponVisualCatalog catalog, Material material,
            BonePlacement bonePlacementDependency,
            BowStringVisualFactory bowStringVisualFactoryDependency
        )
        {
            _bonePlacement = bonePlacementDependency;
            _bowStringVisualFactory = bowStringVisualFactoryDependency;
            _catalog = catalog;
            _material = material;
        }

        public WeaponAssembly Assemble(CreatureRigView view, ushort weaponId, CombatantRenderParts renderParts = null)
        {
            if (view == null || _catalog == null)
                return null;

            if (_catalog.TryGetWeapon(weaponId, out WeaponVisual weapon) == false)
            {
                bool hasWeapon = weaponId != NO_WEAPON;

                if (hasWeapon)
                    _missingVisuals.Report(weaponId);

                return null;
            }

            List<WeaponPieceObject> pieces = new List<WeaponPieceObject>();

            foreach (WeaponVisualPiece piece in weapon.Pieces)
            {
                if (piece.Mesh == null)
                    continue;

                GameObject pieceObject = CreatePieceObject(piece);
                pieces.Add(new WeaponPieceObject(pieceObject, piece));
            }

            return new WeaponAssembly(view: view, pieces: pieces,
                material: _material,
                stowsInGuard: weapon.IsStowedInGuard, renderParts: renderParts,
                bonePlacementDependency: _bonePlacement,
                bowStringVisualFactoryDependency: _bowStringVisualFactory
            )
                .WithGuard(weapon.IsTwoHandedInGuard, weapon.GuardStanceDegrees);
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
