using System;
using System.Collections.Generic;
using System.IO;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Vox;
using _Project.Code.EntryPoint.Content;
using _Project.Code.Shared.Characters;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Characters
{
    public sealed class LizardContentBuilder
    {
        private const byte RACE_ID = 4;
        private const byte FIRST_PART_ID = 80;
        private const string RACE_NAME = "Lizardfolk";
        private const string PART_PREFIX = "Lizard";
        private const string PARTS_FOLDER = "Assets/_Project/Art/Parts/Lizard";
        private const string MANIFEST_PATH = PARTS_FOLDER + "/LizardParts.json";
        private const string RACE_PATH = "Assets/_Project/Settings/Characters/Races/Lizardfolk.asset";
        private const string CONFIGS_LABEL = "configs";
        private const string RACE_ADDRESS = "configs/characters/lizardfolk";
        private const float COLOR_MAX = 255f;
        private const int SKIN_COUNT = 32;
        private const int EYE_COUNT = 6;

        private readonly string[] _names =
        {
            "MaleHeadNeutral", "MaleHeadOpen", "FemaleHeadNeutral", "FemaleHeadOpen",
            "MaleHorns", "FemaleHorns", "MaleFrill", "FemaleFrill",
            "MaleWebbedCrest", "FemaleWebbedCrest", "MaleTorso", "FemaleTorso",
            "TailBase", "TailMiddle", "TailTip", "HandLeft", "HandRight"
        };

        private readonly ContentAuthoringGuard _guard = new ContentAuthoringGuard();
        private readonly CharacterCatalogValidator _validator = new CharacterCatalogValidator();

        [MenuItem("VoxTerra/Characters/Build Lizardfolk Content")]
        private static void BuildFromMenu()
        {
            new LizardContentBuilder().Build();
        }

        public void Build()
        {
            _guard.RequireEditMode();
            GameplayAssets root = AssetDatabase.LoadAssetAtPath<GameplayAssets>(AddressablesContentMenu.ROOT_PATH);
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            RequireContent(root, settings);
            CharacterPartCatalog catalog = root.CharacterCatalog;
            Manifest manifest = ReadManifest();
            ValidateOwnership(catalog);
            CharacterRace reference = catalog.Races[0];
            Vector3 leftOffset = HandOffset(catalog, reference.HandLeftPart);
            Vector3 rightOffset = HandOffset(catalog, reference.HandRightPart);
            List<CharacterPart> parts = ImportParts(catalog, manifest, leftOffset, rightOffset);
            CharacterRace candidate = CreateRace(manifest, reference);
            List<CharacterRace> races = ReplaceRace(catalog.Races, candidate);

            try
            {
                ValidateCatalog(parts, races, catalog.ClothingColors);
                CharacterRace saved = SaveRace(candidate);
                races = ReplaceRace(catalog.Races, saved);
                catalog.ApplyForAuthoring(parts, races, catalog.ClothingColors);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
                RegisterRace(settings, saved);
                Debug.Log("Lizardfolk content built: 17 parts, two eye shapes per gender, three extras, one three-part tail, 32 scale colors, and six eye colors.");
            }
            finally
            {
                Object.DestroyImmediate(candidate);
            }
        }

        private void RequireContent(GameplayAssets root, AddressableAssetSettings settings)
        {
            if (root == null || root.CharacterCatalog == null)
                throw new InvalidOperationException("GameplayAssets must reference a character catalog before building lizardfolk.");

            if (settings == null || settings.DefaultGroup == null)
                throw new InvalidOperationException("Configure Addressables before building lizardfolk.");

            CharacterPartCatalog catalog = root.CharacterCatalog;

            if (catalog.Races.Count == 0 || catalog.Races[0] == null)
                throw new InvalidOperationException("The character catalog needs a reference race for the shared feet and hand offsets.");

            if (root.CharacterRig == null)
                throw new InvalidOperationException("GameplayAssets must reference the shared character rig.");

            bool hasTailChain = root.CharacterRig.HasSlot(CreatureBone.Tail)
                && root.CharacterRig.HasSlot(CreatureBone.TailMiddle)
                && root.CharacterRig.HasSlot(CreatureBone.TailTip);

            if (hasTailChain == false)
                throw new InvalidOperationException("The shared character rig must include Tail, TailMiddle, and TailTip before building lizardfolk.");
        }

        private Manifest ReadManifest()
        {
            if (File.Exists(MANIFEST_PATH) == false)
                throw new InvalidOperationException("Run python Tools/Vox/character_lizard.py before building lizardfolk content.");

            Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(MANIFEST_PATH));
            bool hasPalettes = manifest != null && manifest.skinColors != null && manifest.eyeColors != null;

            if (hasPalettes == false || manifest.parts == null || manifest.parts.Length != _names.Length)
                throw new InvalidOperationException("The lizardfolk manifest is incomplete.");

            if (manifest.skinColors.Length != SKIN_COUNT || manifest.eyeColors.Length != EYE_COUNT)
                throw new InvalidOperationException("The lizardfolk manifest must contain 32 scale colors and six eye colors.");

            HashSet<string> seen = new HashSet<string>();

            for (int index = 0; index < manifest.parts.Length; index++)
            {
                PartImport part = manifest.parts[index];
                bool isKnown = Array.IndexOf(_names, part.name) >= 0;
                bool hasDetail = part.detail == (int)VoxDetail.Base || part.detail == (int)VoxDetail.Double;
                bool hasPivot = part.pivotMode == (int)VoxPivot.Custom || part.pivotMode == (int)VoxPivot.Center;

                if (isKnown == false || seen.Add(part.name) == false || hasDetail == false || hasPivot == false)
                    throw new InvalidOperationException("The lizardfolk manifest has an invalid part: " + part.name);

                if (File.Exists(PartPath(part.name)) == false)
                    throw new InvalidOperationException("Generated lizardfolk part is missing: " + PartPath(part.name));
            }

            ValidateColors(manifest.skinColors);
            ValidateColors(manifest.eyeColors);

            return manifest;
        }

        private void ValidateColors(ColorImport[] colors)
        {
            for (int index = 0; index < colors.Length; index++)
            {
                ColorImport color = colors[index];
                bool isValid = color.r >= 0 && color.r <= COLOR_MAX
                    && color.g >= 0 && color.g <= COLOR_MAX
                    && color.b >= 0 && color.b <= COLOR_MAX;

                if (isValid == false)
                    throw new InvalidOperationException("The lizardfolk manifest has a color outside the RGB range.");
            }
        }

        private void ValidateOwnership(CharacterPartCatalog catalog)
        {
            for (int index = 0; index < catalog.Parts.Count; index++)
            {
                CharacterPart part = catalog.Parts[index];
                int ownIndex = part.Id - FIRST_PART_ID;
                bool isOwnId = ownIndex >= 0 && ownIndex < _names.Length;

                if (isOwnId && part.Name != PART_PREFIX + _names[ownIndex])
                    throw new InvalidOperationException("The lizardfolk part ID is already used: " + part.Id);
            }

            for (int index = 0; index < catalog.Races.Count; index++)
            {
                CharacterRace race = catalog.Races[index];

                if (race != null && race.Id == RACE_ID && AssetDatabase.GetAssetPath(race) != RACE_PATH)
                    throw new InvalidOperationException("Race ID 4 is already used by another asset.");
            }
        }

        private Vector3 HandOffset(CharacterPartCatalog catalog, byte id)
        {
            if (catalog.TryGetPart(id, out CharacterPart part) == false)
                throw new InvalidOperationException("The reference race hand is missing from the character catalog.");

            return part.Offset;
        }

        private List<CharacterPart> ImportParts(CharacterPartCatalog catalog, Manifest manifest, Vector3 leftOffset, Vector3 rightOffset)
        {
            List<CharacterPart> parts = new List<CharacterPart>();

            for (int index = 0; index < catalog.Parts.Count; index++)
            {
                CharacterPart part = catalog.Parts[index];
                bool isOwn = part.Id >= FIRST_PART_ID && part.Id < FIRST_PART_ID + _names.Length;

                if (isOwn == false)
                    parts.Add(part);
            }

            for (int index = 0; index < _names.Length; index++)
            {
                string name = _names[index];
                PartImport import = FindPart(manifest, name);
                Mesh mesh = ImportMesh(import);
                CharacterSlot slot = SlotOf(name);
                CreatureBone bone = BoneOf(name, slot);
                Vector3 offset = slot == CharacterSlot.HandLeft ? leftOffset
                    : slot == CharacterSlot.HandRight ? rightOffset : Vector3.zero;
                parts.Add(new CharacterPart(IdOf(name), PART_PREFIX + name, slot, bone, offset, Vector3.zero, mesh));
            }

            return parts;
        }

        private Mesh ImportMesh(PartImport part)
        {
            string path = PartPath(part.name);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            VoxImporter importer = AssetImporter.GetAtPath(path) as VoxImporter;

            if (importer == null)
                throw new InvalidOperationException("The generated part is not imported as a VOX mesh: " + path);

            Vector3 pivot = new Vector3(part.pivotX, part.pivotY, part.pivotZ);
            bool changed = importer.ApplyForAuthoring((VoxDetail)part.detail, (VoxPivot)part.pivotMode, pivot);
            changed = importer.ApplyColorGroupsForAuthoring(true) || changed;

            if (changed)
            {
                EditorUtility.SetDirty(importer);
                AssetDatabase.WriteImportSettingsIfDirty(path);
                importer.SaveAndReimport();
            }

            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (mesh == null)
                throw new InvalidOperationException("The generated lizardfolk mesh could not be loaded: " + path);

            return mesh;
        }

        private PartImport FindPart(Manifest manifest, string name)
        {
            for (int index = 0; index < manifest.parts.Length; index++)
            {
                if (manifest.parts[index].name == name)
                    return manifest.parts[index];
            }

            throw new InvalidOperationException("The lizardfolk manifest is missing part " + name);
        }

        private CharacterRace CreateRace(Manifest manifest, CharacterRace reference)
        {
            CharacterRace race = ScriptableObject.CreateInstance<CharacterRace>();
            race.name = RACE_NAME;
            CharacterGender male = GenderOf("Male");
            CharacterGender female = GenderOf("Female");
            race.ApplyBodyForAuthoring(RACE_ID, RACE_NAME, new[] { male, female },
                reference.HandLeftPart, reference.HandRightPart, reference.FootLeftPart, reference.FootRightPart
            );
            race.ApplyRowTitlesForAuthoring("Hairstyle", "Eyes");
            race.ApplyHairstylesForAuthoring(Array.Empty<CharacterRaceOption>());
            race.ApplyPalettesForAuthoring(ColorsOf(manifest.skinColors), new[] { new ColorRamp(Color.white) }, ColorsOf(manifest.eyeColors));

            return race;
        }

        private CharacterGender GenderOf(string name)
        {
            return new CharacterGender(name, IdOf(name + "HeadNeutral"), IdOf(name + "Torso"))
                .WithFaces(new[]
                {
                    new CharacterRaceOption("Neutral", IdOf(name + "HeadNeutral")),
                    new CharacterRaceOption("Open", IdOf(name + "HeadOpen"))
                })
                .WithFeatureTitle("Extra")
                .WithFeatures(new[]
                {
                    new CharacterRaceOption("Horns", IdOf(name + "Horns")),
                    new CharacterRaceOption("Frill", IdOf(name + "Frill")),
                    new CharacterRaceOption("Webbed crest", IdOf(name + "WebbedCrest"))
                })
                .WithBodyAttachments(new[] { IdOf("TailBase"), IdOf("TailMiddle"), IdOf("TailTip") });
        }

        private ColorRamp[] ColorsOf(ColorImport[] values)
        {
            ColorRamp[] colors = new ColorRamp[values.Length];

            for (int index = 0; index < values.Length; index++)
                colors[index] = new ColorRamp(new Color(values[index].r / COLOR_MAX, values[index].g / COLOR_MAX, values[index].b / COLOR_MAX));

            return colors;
        }

        private List<CharacterRace> ReplaceRace(IReadOnlyList<CharacterRace> existing, CharacterRace replacement)
        {
            List<CharacterRace> races = new List<CharacterRace>();
            bool replaced = false;

            for (int index = 0; index < existing.Count; index++)
            {
                CharacterRace race = existing[index];
                bool isOwn = race != null && race.Id == RACE_ID;
                races.Add(isOwn ? replacement : race);
                replaced |= isOwn;
            }

            if (replaced == false)
                races.Add(replacement);

            return races;
        }

        private void ValidateCatalog(List<CharacterPart> parts, List<CharacterRace> races, ColorRamp[] clothes)
        {
            CharacterPartCatalog candidate = ScriptableObject.CreateInstance<CharacterPartCatalog>();
            List<string> errors = new List<string>();

            try
            {
                candidate.ApplyForAuthoring(parts, races, clothes);
                _validator.TryValidateParts(parts, errors);
                _validator.TryValidateRaces(candidate, errors);

                if (errors.Count > 0)
                    throw new InvalidOperationException(string.Join("; ", errors));
            }
            finally
            {
                Object.DestroyImmediate(candidate);
            }
        }

        private CharacterRace SaveRace(CharacterRace candidate)
        {
            CharacterRace saved = AssetDatabase.LoadAssetAtPath<CharacterRace>(RACE_PATH);

            if (saved == null)
            {
                saved = Object.Instantiate(candidate);
                saved.name = RACE_NAME;
                AssetDatabase.CreateAsset(saved, RACE_PATH);
            }
            else
                EditorUtility.CopySerialized(candidate, saved);

            EditorUtility.SetDirty(saved);
            AssetDatabase.SaveAssetIfDirty(saved);

            return saved;
        }

        private void RegisterRace(AddressableAssetSettings settings, CharacterRace race)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(race));
            string rootGuid = AssetDatabase.AssetPathToGUID(AddressablesContentMenu.ROOT_PATH);
            AddressableAssetEntry root = settings.FindAssetEntry(rootGuid);
            AddressableAssetGroup group = root != null ? root.parentGroup : settings.DefaultGroup;
            AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group);
            entry.address = RACE_ADDRESS;
            entry.SetLabel(CONFIGS_LABEL, true, true);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        private byte IdOf(string name)
        {
            int index = Array.IndexOf(_names, name);

            if (index < 0)
                throw new InvalidOperationException("Unknown lizardfolk part: " + name);

            return (byte)(FIRST_PART_ID + index);
        }

        private string PartPath(string name)
        {
            return PARTS_FOLDER + "/" + name + ".vox";
        }

        private CharacterSlot SlotOf(string name)
        {
            if (name.Contains("Head"))
                return CharacterSlot.Head;

            if (name.EndsWith("Torso", StringComparison.Ordinal))
                return CharacterSlot.Torso;

            return name switch
            {
                "HandLeft" => CharacterSlot.HandLeft,
                "HandRight" => CharacterSlot.HandRight,
                _ => CharacterSlot.Attachment
            };
        }

        private CreatureBone BoneOf(string name, CharacterSlot slot)
        {
            return name switch
            {
                "TailBase" => CreatureBone.Tail,
                "TailMiddle" => CreatureBone.TailMiddle,
                "TailTip" => CreatureBone.TailTip,
                "HandLeft" => CreatureBone.LeftHand,
                "HandRight" => CreatureBone.RightHand,
                _ => slot == CharacterSlot.Torso ? CreatureBone.Hips : CreatureBone.Head
            };
        }

        [Serializable]
        private sealed class Manifest
        {
            public PartImport[] parts;
            public ColorImport[] skinColors;
            public ColorImport[] eyeColors;
        }

        [Serializable]
        private sealed class PartImport
        {
            public string name;
            public int detail;
            public int pivotMode;
            public float pivotX;
            public float pivotY;
            public float pivotZ;
        }

        [Serializable]
        private sealed class ColorImport
        {
            public int r;
            public int g;
            public int b;
        }
    }
}
