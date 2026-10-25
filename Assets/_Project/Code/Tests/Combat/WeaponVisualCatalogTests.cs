using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class WeaponVisualCatalogTests
    {
        private const string CATALOG_PATH = "Assets/_Project/Settings/Combat/WeaponModels/WeaponVisualCatalog.asset";
        private const string COMBAT_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string WEAPON_ART_DIRECTORY = "Assets/_Project/Art/Weapons/";
        private const string CHARACTER_MATERIAL_PATH = "Assets/_Project/Art/Materials/Character.mat";

        private const string PLAYER_PREFAB_PATH = "Assets/_Project/Prefabs/Player.prefab";
        private const string CHARACTER_RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";

        private const float GUARD_ABOVE_GRIP = 0.125f;

        private const float ALLOWED_BODY_PENETRATION = 0.02f;
        private const float POSITION_TOLERANCE = 1e-5f;

        private const int STEPS_ALONG_MODEL_LENGTH = 12;

        private const int SECTION_CORNERS = 4;
        private readonly CombatActionPhases _combatActionPhases = new CombatActionPhases();
        private readonly WeaponVisualCatalogValidator _weaponVisualCatalogValidator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public WeaponVisualCatalogTests()
        {
            _weaponVisualCatalogValidator = _testComposition.Get<WeaponVisualCatalogValidator>();
        }

        [Test]
        public void Catalog_ExistsAndPassesValidation()
        {
            WeaponVisualCatalog catalog = LoadCatalog();
            List<string> errors = new List<string>();

            Assert.That(_weaponVisualCatalogValidator.IsValid(catalog, errors), Is.True, string.Join("; ", errors));
        }

        [Test]
        public void Catalog_CoversEveryWeaponOfCombatCatalog()
        {
            WeaponVisualCatalog catalog = LoadCatalog();
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_CATALOG_PATH);

            Assert.That(combat, Is.Not.Null, COMBAT_CATALOG_PATH);
            Assert.That(combat.Definitions.Weapons, Is.Not.Empty);

            for (int index = 0; index < combat.Definitions.Weapons.Count; index++)
            {
                ushort id = combat.Definitions.Weapons[index].Id;

                Assert.That(catalog.TryGetWeapon(id, out WeaponVisual _), Is.True, "No weapon models " + id);
            }
        }

        [Test]
        public void PhaseMask_CoversEveryPhase()
        {
            foreach (CombatActionPhase phase in System.Enum.GetValues(typeof(CombatActionPhase)))
            {
                Assert.That(
                    _combatActionPhases.Contains(CombatActionPhaseMask.Everything, phase),
                    Is.True,
                    "Phase " + phase + " is not included in CombatActionPhaseMask.Everything"
                );
            }
        }

        [Test]
        public void EmptyPhaseMask_MeansEveryPhase()
        {
            WeaponVisualPiece piece = new WeaponVisualPiece(
                "piece",
                null,
                new WeaponVisualPlacement(true, CreatureBone.RightHand, Vector3.zero, Vector3.zero),
                new WeaponVisualPlacement(true, CreatureBone.Hips, Vector3.zero, Vector3.zero),
                CombatActionPhaseMask.None
            );

            Assert.That(piece.IsVisibleIn(CombatActionPhase.Neutral), Is.True);
            Assert.That(piece.IsVisibleIn(CombatActionPhase.Dead), Is.True);
        }

        [Test]
        public void Bow_HasPieceVisibleOnlyWhileDrawing()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Bow, out WeaponVisual bow), Is.True);

            WeaponVisualPiece nock = null;

            for (int index = 0; index < bow.Pieces.Count; index++)
            {
                if (bow.Pieces[index].IsVisibleIn(CombatActionPhase.Neutral) == false)
                    nock = bow.Pieces[index];
            }

            Assert.That(nock, Is.Not.Null, "Bow has no part visible only while drawn");
            Assert.That(nock.IsVisibleIn(CombatActionPhase.Draw), Is.True);
            Assert.That(nock.IsVisibleIn(CombatActionPhase.Hold), Is.True);
            Assert.That(nock.IsVisibleIn(CombatActionPhase.Release), Is.False);
            Assert.That(nock.IsVisibleIn(CombatActionPhase.Recovery), Is.False);
            Assert.That(nock.IsVisibleIn(CombatActionPhase.Windup), Is.False);
            Assert.That(nock.Held.IsVisible, Is.True, "Arrow must be visible in hand");
            Assert.That(nock.Holstered.IsVisible, Is.False, "Stowed bow has no nocked arrow");
            Assert.That(nock.IsOnBowString, Is.True, "Arrow tail does not follow the drawing hand");
            Assert.That(nock.Mesh.bounds.min.y, Is.EqualTo(0f).Within(POSITION_TOLERANCE),
                "Arrow pivot is not at the tail"
            );
            Assert.That(nock.Mesh.bounds.size.y, Is.GreaterThan(0.8f), "Arrow is still shorter than 0.8 m");
        }

        [Test]
        public void Bow_HolsteredUsesTheHeldModelAndFacesOutward()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Bow, out WeaponVisual bow), Is.True);

            WeaponVisualPiece holstered = null;

            for (int index = 0; index < bow.Pieces.Count; index++)
            {
                if (bow.Pieces[index].IsPosed)
                    holstered = bow.Pieces[index];
            }

            Assert.That(holstered, Is.Not.Null, "Bow has no model driven by the pose");
            Assert.That(holstered.Held.IsVisible, Is.True, "Bow model is not used in hand");
            Assert.That(holstered.Holstered.IsVisible, Is.True, "Same bow model is not used on the back");

            WeaponVisualPlacement placement = holstered.Holstered;

            Assert.That(Mathf.Abs(Mathf.Abs(placement.Rotation.y) - 90f), Is.LessThan(1f), "Bow plane is not aligned with the back");
            Assert.That(AssetDatabase.GetAssetPath(holstered.Mesh), Is.EqualTo(WEAPON_ART_DIRECTORY + "Bow.vox"));
        }

        [Test]
        public void Bow_HeldWithoutDrawPointsDown()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Bow, out WeaponVisual bow), Is.True);

            WeaponVisualPiece held = null;

            for (int index = 0; index < bow.Pieces.Count; index++)
            {
                if (bow.Pieces[index].IsPosed)
                    held = bow.Pieces[index];
            }

            Assert.That(held, Is.Not.Null, "Bow has no model driven by the pose");

            Vector3 aim = Quaternion.Euler(held.Held.Rotation) * Vector3.forward;

            Assert.That(Vector3.Angle(aim, Vector3.down), Is.LessThan(0.1f), "Undrawn bow does not point straight down");
            Assert.That(held.Holstered.IsVisible, Is.True, "A second bow model was created for the back");
            Assert.That(AssetDatabase.GetAssetPath(held.Mesh), Is.EqualTo(WEAPON_ART_DIRECTORY + "Bow.vox"));
        }

        [Test]
        public void Bow_ResetPoseReturnsStringToRest()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Bow, out WeaponVisual bow), Is.True);

            List<WeaponPieceObject> pieces = new List<WeaponPieceObject>();
            GameObject bowObject = null;

            for (int index = 0; index < bow.Pieces.Count; index++)
            {
                WeaponVisualPiece piece = bow.Pieces[index];

                if (piece.IsPosed == false && piece.IsOnBowString == false)
                    continue;

                GameObject pieceObject = new GameObject(piece.Name);

                pieceObject.AddComponent<MeshFilter>().sharedMesh = piece.Mesh;
                pieces.Add(new WeaponPieceObject(pieceObject, piece));

                if (piece.IsPosed)
                    bowObject = pieceObject;
            }

            Assert.That(bowObject, Is.Not.Null, "Bow has no model driven by the pose");

            Material material = AssetDatabase.LoadAssetAtPath<Material>(CHARACTER_MATERIAL_PATH);
            WeaponAssembly assembly = new WeaponAssembly(null, pieces, material,
                bonePlacementDependency: _testComposition.Get<BonePlacement>(),
                bowStringVisualFactoryDependency: _testComposition.Get<BowStringVisualFactory>()
            );
            Transform upperString = bowObject.transform.Find(BowStringVisual.UPPER_STRING_NAME);

            Assert.That(upperString, Is.Not.Null, "Dynamic string was not created");

            Vector3 restPosition = upperString.localPosition;

            assembly.ApplyBowPose(new Vector3(0.5f, 0f, 0.5f), Vector3.forward);

            Assert.That(upperString.localPosition, Is.Not.EqualTo(restPosition), "Check did not stretch the string");

            assembly.ResetBowPose();

            Assert.That(Vector3.Distance(upperString.localPosition, restPosition), Is.LessThan(POSITION_TOLERANCE));

            for (int index = 0; index < pieces.Count; index++)
                Object.DestroyImmediate(pieces[index].Instance);
        }

        [Test]
        public void Katana_IsVisibleInEveryPhaseIncludingTheFinishPose()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Katana, out WeaponVisual katana), Is.True);

            for (int index = 0; index < katana.Pieces.Count; index++)
            {
                WeaponVisualPiece piece = katana.Pieces[index];

                Assert.That(piece.IsVisibleIn(CombatActionPhase.Finish), Is.True, katana.Name + "/" + piece.Name);
                Assert.That(piece.IsVisibleIn(CombatActionPhase.Neutral), Is.True, katana.Name + "/" + piece.Name);
            }
        }

        [Test]
        public void Catalog_UsesOnlyWeaponArt()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            for (int weaponIndex = 0; weaponIndex < catalog.Weapons.Count; weaponIndex++)
            {
                WeaponVisual weapon = catalog.Weapons[weaponIndex];

                for (int pieceIndex = 0; pieceIndex < weapon.Pieces.Count; pieceIndex++)
                {
                    string path = AssetDatabase.GetAssetPath(weapon.Pieces[pieceIndex].Mesh);

                    Assert.That(path, Does.StartWith(WEAPON_ART_DIRECTORY), weapon.Name + "/" + weapon.Pieces[pieceIndex].Name);
                }
            }
        }

        [Test]
        public void Katana_MovesBladeBetweenHandAndSheath()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Katana, out WeaponVisual katana), Is.True);

            WeaponVisualPiece blade = katana.Pieces[0];

            Assert.That(blade.Held.Bone, Is.EqualTo(CreatureBone.RightHand));
            Assert.That(blade.Holstered.Bone, Is.EqualTo(CreatureBone.Hips));
            Assert.That(blade.PlacementOf(true), Is.SameAs(blade.Held));
            Assert.That(blade.PlacementOf(false), Is.SameAs(blade.Holstered));
        }

        [Test]
        public void Katana_HolsteredBladeLiesInsideSheath()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Katana, out WeaponVisual katana), Is.True);

            WeaponVisualPlacement blade = katana.Pieces[0].Holstered;
            WeaponVisualPlacement sheath = katana.Pieces[1].Holstered;

            Assert.That(blade.Bone, Is.EqualTo(sheath.Bone), "Blade and sheath are attached to different bones");

            Vector3 sheathAxis = Quaternion.Euler(sheath.Rotation) * Vector3.up;
            Vector3 bladeAxis = Quaternion.Euler(blade.Rotation) * Vector3.up;

            Assert.That(Vector3.Dot(sheathAxis, bladeAxis), Is.EqualTo(-1f).Within(0.001f), "Blade does not point into the sheath");

            Vector3 delta = blade.Offset - sheath.Offset;

            Assert.That(
                Vector3.Cross(delta, sheathAxis).magnitude,
                Is.EqualTo(0f).Within(0.001f),
                "Blade pivot left the sheath centerline"
            );

            Bounds bladeBounds = katana.Pieces[0].Mesh.bounds;
            Bounds sheathBounds = katana.Pieces[1].Mesh.bounds;

            Assert.That(
                bladeBounds.center.x, Is.EqualTo(0f).Within(0.001f), "Blade pivot is offset across the width"
            );
            Assert.That(
                bladeBounds.center.z, Is.EqualTo(0f).Within(0.001f), "Blade pivot is offset in depth"
            );

            Vector3 tsuba = blade.Offset + Quaternion.Euler(blade.Rotation) * new Vector3(0f, GUARD_ABOVE_GRIP, 0f);
            Vector3 mouth = sheath.Offset + Quaternion.Euler(sheath.Rotation) * new Vector3(0f, sheathBounds.max.y, 0f);

            Assert.That((tsuba - mouth).magnitude, Is.EqualTo(0f).Within(0.005f), "Guard is not seated at the sheath mouth");

            Vector3 bladeTip = blade.Offset + Quaternion.Euler(blade.Rotation) * new Vector3(0f, bladeBounds.max.y, 0f);
            Vector3 sheathBottom = sheath.Offset + Quaternion.Euler(sheath.Rotation) * new Vector3(0f, sheathBounds.min.y, 0f);

            Assert.That(
                (bladeTip - sheathBottom).magnitude,
                Is.InRange(0.02f, 0.15f),
                "Blade either does not fit or is loose in the sheath"
            );
        }

        [Test]
        public void Validation_RejectsRepeatedIdEmptyWeaponAndBrokenPiece()
        {
            WeaponVisualCatalog catalog = ScriptableObject.CreateInstance<WeaponVisualCatalog>();
            List<string> errors = new List<string>();

            Assert.That(_weaponVisualCatalogValidator.IsValid(catalog, errors), Is.True);

            errors.Clear();
            SetWeapons(catalog,
                new WeaponVisual(Weapon(1), "Katana", VisiblePiece("Blade")),
                new WeaponVisual(Weapon(1), "Bow", VisiblePiece("Bow")),
                new WeaponVisual(null, "Broken"),
                new WeaponVisual(Weapon(2), "Hidden", HiddenPiece("Ghost"))
            );

            Assert.That(_weaponVisualCatalogValidator.IsValid(catalog, errors), Is.False);
            Assert.That(errors.Count, Is.EqualTo(4), string.Join("; ", errors));

            Object.DestroyImmediate(catalog);
        }

        private WeaponDefinition Weapon(ushort id)
        {
            return _testComposition.Get<MeleeWeaponDefinition.MeleeWeaponDefinitionCreator>().Create(id);
        }

        private WeaponVisualPiece VisiblePiece(string name)
        {
            return new WeaponVisualPiece(
                name,
                Resources.GetBuiltinResource<Mesh>("Cube.fbx"),
                new WeaponVisualPlacement(true, CreatureBone.RightHand, Vector3.zero, Vector3.zero),
                new WeaponVisualPlacement(true, CreatureBone.Hips, Vector3.zero, Vector3.zero)
            );
        }

        private WeaponVisualPiece HiddenPiece(string name)
        {
            return new WeaponVisualPiece(
                name,
                Resources.GetBuiltinResource<Mesh>("Cube.fbx"),
                new WeaponVisualPlacement(false, CreatureBone.RightHand, Vector3.zero, Vector3.zero),
                new WeaponVisualPlacement(false, CreatureBone.Hips, Vector3.zero, Vector3.zero)
            );
        }

        private void SetWeapons(WeaponVisualCatalog catalog, params WeaponVisual[] weapons)
        {
            FieldInfo field = typeof(WeaponVisualCatalog)
                .GetField(WeaponVisualCatalog.WEAPONS_FIELD, BindingFlags.Instance | BindingFlags.NonPublic);
            List<WeaponVisual> target = (List<WeaponVisual>)field.GetValue(catalog);

            target.Clear();
            target.AddRange(weapons);
        }

        [Test]
        public void Catalog_PiecesOnTheBodyDoNotEnterIt()
        {
            WeaponVisualCatalog catalog = LoadCatalog();
            Transform[] bones = LoadRig();

            for (int weaponIndex = 0; weaponIndex < catalog.Weapons.Count; weaponIndex++)
            {
                WeaponVisual weapon = catalog.Weapons[weaponIndex];

                for (int pieceIndex = 0; pieceIndex < weapon.Pieces.Count; pieceIndex++)
                {
                    WeaponVisualPiece piece = weapon.Pieces[pieceIndex];

                    AssertPlacementIsOutsideBody(bones, weapon, piece, piece.PlacementOf(true));
                    AssertPlacementIsOutsideBody(bones, weapon, piece, piece.PlacementOf(false));
                }
            }
        }

        private void AssertPlacementIsOutsideBody(
            Transform[] bones,
            WeaponVisual weapon,
            WeaponVisualPiece piece,
            WeaponVisualPlacement placement
        )
        {
            if (placement.IsVisible == false || piece.Mesh == null || IsHand(placement.Bone))
                return;

            Transform bone = _testComposition.Get<CreatureRigBinder>().BoneOf(bones, placement.Bone);

            Assert.That(bone, Is.Not.Null, weapon.Name + "/" + piece.Name + ": missing bone " + placement.Bone);

            Quaternion rotation = Quaternion.Euler(placement.Rotation);
            Vector3 origin = bone.position + placement.Offset;
            Bounds bounds = piece.Mesh.bounds;
            float worst = 0f;

            for (int corner = 0; corner < SECTION_CORNERS; corner++)
            {
                for (int step = 0; step <= STEPS_ALONG_MODEL_LENGTH; step++)
                {
                    Vector3 local = new Vector3(
                        bounds.center.x + SignOf(corner, 0) * bounds.extents.x,
                        bounds.center.y + ((float)step / STEPS_ALONG_MODEL_LENGTH - 0.5f) * bounds.size.y,
                        bounds.center.z + SignOf(corner, 1) * bounds.extents.z
                    );

                    worst = math.max(
                        worst, _testComposition.Get<CharacterBodyVolume>().Penetration(origin + rotation * local, 0f, 1f)
                    );
                }
            }

            Assert.That(worst, Is.LessThan(ALLOWED_BODY_PENETRATION), weapon.Name + "/" + piece.Name + ": model is inside the body");
        }

        private bool IsHand(CreatureBone bone)
        {
            return bone == CreatureBone.LeftHand || bone == CreatureBone.RightHand;
        }

        private float SignOf(int corner, int axis)
        {
            return (corner >> axis & 1) == 0 ? -1f : 1f;
        }

        private Transform[] LoadRig()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PREFAB_PATH);

            Assert.That(prefab, Is.Not.Null, PLAYER_PREFAB_PATH);

            CreatureRigView view = prefab.GetComponentInChildren<CreatureRigView>();

            Assert.That(view, Is.Not.Null, "Player prefab has no rig view");
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(CHARACTER_RIG_PATH);
            Assert.That(definition, Is.Not.Null, CHARACTER_RIG_PATH);

            return _testComposition.Get<CreatureRigBinder>().Bind(view.transform, definition);
        }

        private WeaponVisualCatalog LoadCatalog()
        {
            WeaponVisualCatalog catalog = AssetDatabase.LoadAssetAtPath<WeaponVisualCatalog>(CATALOG_PATH);

            Assert.That(catalog, Is.Not.Null, CATALOG_PATH);

            return catalog;
        }
    }
}
