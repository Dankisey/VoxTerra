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
    // Builds one race from the manifest that Tools/Vox/character_study_import.py writes next to its parts.
    public sealed class RaceContentBuilder
    {
        private const string HUMAN_MANIFEST_PATH = "Assets/_Project/Art/Parts/Human/HumanParts.json";
        private const string ORC_MANIFEST_PATH = "Assets/_Project/Art/Parts/Orc/OrcParts.json";
        private const string BEASTFOLK_MANIFEST_PATH = "Assets/_Project/Art/Parts/Beastfolk/WolfBeastfolkParts.json";
        private const string LIZARDFOLK_MANIFEST_PATH = "Assets/_Project/Art/Parts/Lizardfolk/LizardfolkParts.json";
        private const string CONFIGS_LABEL = "configs";
        private const float COLOR_MAX = 255f;

        private readonly ContentAuthoringGuard _guard = new ContentAuthoringGuard();
        private readonly CharacterCatalogValidator _validator = new CharacterCatalogValidator();

        [MenuItem("VoxTerra/Characters/Build Human Content")]
        private static void BuildHumanFromMenu()
        {
            new RaceContentBuilder().Build(HUMAN_MANIFEST_PATH);
        }

        [MenuItem("VoxTerra/Characters/Build Orc Content")]
        private static void BuildOrcFromMenu()
        {
            new RaceContentBuilder().Build(ORC_MANIFEST_PATH);
        }

        [MenuItem("VoxTerra/Characters/Build Beastfolk Content")]
        private static void BuildBeastfolkFromMenu()
        {
            new RaceContentBuilder().Build(BEASTFOLK_MANIFEST_PATH);
        }

        [MenuItem("VoxTerra/Characters/Build Lizardfolk Content")]
        private static void BuildLizardfolkFromMenu()
        {
            new RaceContentBuilder().Build(LIZARDFOLK_MANIFEST_PATH);
        }

        public void Build(string manifestPath)
        {
            _guard.RequireEditMode();
            GameplayAssets root = AssetDatabase.LoadAssetAtPath<GameplayAssets>(AddressablesContentMenu.ROOT_PATH);
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            RequireContent(root, settings);
            CharacterPartCatalog catalog = root.CharacterCatalog;
            Manifest manifest = ReadManifest(manifestPath);
            string folder = Path.GetDirectoryName(manifestPath).Replace('\\', '/');
            ValidateOwnership(catalog, manifest);
            List<CharacterPart> parts = ImportParts(catalog, manifest, folder);
            CharacterRace candidate = CreateRace(manifest, parts);
            List<CharacterRace> races = ReplaceRace(catalog.Races, manifest.id, candidate);
            try
            {
                ValidateCatalog(parts, races);
                CharacterRace saved = SaveRace(candidate, manifest);
                races = ReplaceRace(catalog.Races, manifest.id, saved);
                catalog.ApplyForAuthoring(parts, races);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
                RegisterRace(settings, saved);
                Debug.Log(manifest.name + " content built: " + manifest.parts.Length + " parts, " + manifest.removedParts.Length + " removed.");
            }
            finally
            {
                Object.DestroyImmediate(candidate);
            }
        }

        private void RequireContent(GameplayAssets root, AddressableAssetSettings settings)
        {
            if (root == null || root.CharacterCatalog == null)
                throw new InvalidOperationException("GameplayAssets must reference a character catalog before building a race.");

            if (settings == null || settings.DefaultGroup == null)
                throw new InvalidOperationException("Configure Addressables before building a race.");
        }

        private Manifest ReadManifest(string path)
        {
            if (File.Exists(path) == false)
                throw new InvalidOperationException("Run python Tools/Vox/character_study_import.py first: " + path + " is missing.");

            Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
            bool isComplete = manifest != null && manifest.parts != null && manifest.genders != null && manifest.genders.Length > 0
                && manifest.palettes != null && manifest.removedParts != null && manifest.hairstyles != null;

            bool hasHands = manifest != null && manifest.hands != null && manifest.hands.Length == 2;

            if (isComplete == false || hasHands == false || manifest.id == 0 || string.IsNullOrEmpty(manifest.asset) || string.IsNullOrEmpty(manifest.displayName))
                throw new InvalidOperationException("The race manifest is incomplete: " + path);

            HashSet<string> names = new HashSet<string>();
            HashSet<int> ids = new HashSet<int>();
            Dictionary<string, Vector3> piecePivots = new Dictionary<string, Vector3>();

            foreach (PartImport part in manifest.parts)
            {
                bool hasSlot = Enum.TryParse(part.slot, out CharacterSlot _);
                bool hasBone = Enum.TryParse(part.bone, out CreatureBone _);
                bool hasId = part.id > 0 && part.id <= byte.MaxValue;

                if (hasSlot == false || hasBone == false || hasId == false || names.Add(part.name) == false || ids.Add(part.id) == false)
                    throw new InvalidOperationException("The race manifest has an invalid part: " + part.name);

                foreach (PieceImport piece in PiecesOf(part))
                {
                    bool hasPieceBone = Enum.TryParse(piece.bone, out CreatureBone _);
                    bool hasKind = string.IsNullOrEmpty(piece.kind) || Enum.TryParse(piece.kind, out CharacterPieceKind _);

                    if (hasPieceBone == false || hasKind == false || TryRegisterPieceFile(piece, names, piecePivots) == false)
                        throw new InvalidOperationException("The race manifest has an invalid piece: " + piece.name);
                }
            }

            return manifest;
        }

        // One piece file may serve several parts, such as a Classic finger in a marked hand, when it imports with one pivot.
        private bool TryRegisterPieceFile(PieceImport piece, HashSet<string> partNames, Dictionary<string, Vector3> piecePivots)
        {
            Vector3 pivot = new Vector3(piece.pivotX, piece.pivotY, piece.pivotZ);

            if (partNames.Contains(piece.name))
                return false;

            if (piecePivots.TryGetValue(piece.name, out Vector3 firstPivot))
                return firstPivot == pivot;

            piecePivots.Add(piece.name, pivot);

            return true;
        }

        private void ValidateOwnership(CharacterPartCatalog catalog, Manifest manifest)
        {
            for (int index = 0; index < catalog.Parts.Count; index++)
            {
                CharacterPart existing = catalog.Parts[index];
                PartImport own = FindPartById(manifest, existing.Id);

                if (own != null && own.name != existing.Name)
                    throw new InvalidOperationException("Part ID " + existing.Id + " already belongs to " + existing.Name + ", not " + own.name + ".");
            }

            for (int index = 0; index < catalog.Races.Count; index++)
            {
                CharacterRace race = catalog.Races[index];
                bool isOtherAsset = race != null && race.Id == manifest.id && AssetDatabase.GetAssetPath(race) != manifest.asset;

                if (isOtherAsset)
                    throw new InvalidOperationException("Race ID " + manifest.id + " is already used by another asset.");
            }
        }

        private List<CharacterPart> ImportParts(CharacterPartCatalog catalog, Manifest manifest, string folder)
        {
            List<CharacterPart> parts = new List<CharacterPart>();

            for (int index = 0; index < catalog.Parts.Count; index++)
            {
                CharacterPart part = catalog.Parts[index];
                bool isReplaced = FindPartById(manifest, part.Id) != null || IsRemoved(manifest, part.Id);

                if (isReplaced == false)
                    parts.Add(part);
            }

            foreach (PartImport import in manifest.parts)
            {
                Vector3 pivot = new Vector3(import.pivotX, import.pivotY, import.pivotZ);
                Mesh mesh = ImportMesh(folder + "/" + import.name + ".vox", import.detail, import.pivotMode, pivot);
                CharacterSlot slot = (CharacterSlot)Enum.Parse(typeof(CharacterSlot), import.slot);
                CreatureBone bone = (CreatureBone)Enum.Parse(typeof(CreatureBone), import.bone);
                Vector3 offset = new Vector3(import.offsetX, import.offsetY, import.offsetZ);
                Vector3 thumbTurn = new Vector3(import.thumbTurnX, import.thumbTurnY, import.thumbTurnZ);
                CharacterPart part = new CharacterPart((byte)import.id, import.name, slot, bone, offset, Vector3.zero, mesh)
                    .WithPieces(ImportPieces(import, folder))
                    .WithThumbTurn(thumbTurn);
                parts.Add(part);
            }

            return parts;
        }

        private CharacterPartPiece[] ImportPieces(PartImport part, string folder)
        {
            PieceImport[] imports = PiecesOf(part);
            CharacterPartPiece[] pieces = new CharacterPartPiece[imports.Length];

            for (int index = 0; index < imports.Length; index++)
            {
                PieceImport import = imports[index];
                Vector3 pivot = new Vector3(import.pivotX, import.pivotY, import.pivotZ);
                Mesh mesh = ImportMesh(folder + "/" + import.name + ".vox", part.detail, part.pivotMode, pivot);
                CreatureBone bone = (CreatureBone)Enum.Parse(typeof(CreatureBone), import.bone);
                Vector3 offset = new Vector3(import.offsetX, import.offsetY, import.offsetZ);
                pieces[index] = new CharacterPartPiece(import.name, bone, offset, mesh)
                    .WithKind(KindOf(import));
            }

            return pieces;
        }

        private CharacterPieceKind KindOf(PieceImport piece)
        {
            return string.IsNullOrEmpty(piece.kind)
                ? CharacterPieceKind.Regular
                : (CharacterPieceKind)Enum.Parse(typeof(CharacterPieceKind), piece.kind);
        }

        private PieceImport[] PiecesOf(PartImport part)
        {
            return part.pieces ?? new PieceImport[0];
        }

        private Mesh ImportMesh(string path, int detail, int pivotMode, Vector3 pivot)
        {
            if (File.Exists(path) == false)
                throw new InvalidOperationException("Generated part is missing: " + path);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            VoxImporter importer = AssetImporter.GetAtPath(path) as VoxImporter;

            if (importer == null)
                throw new InvalidOperationException("The generated part is not imported as a VOX mesh: " + path);

            bool changed = importer.ApplyForAuthoring((VoxDetail)detail, (VoxPivot)pivotMode, pivot);
            changed = importer.ApplyColorGroupsForAuthoring(true) || changed;

            if (changed)
            {
                EditorUtility.SetDirty(importer);
                AssetDatabase.WriteImportSettingsIfDirty(path);
                importer.SaveAndReimport();
            }

            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (mesh == null)
                throw new InvalidOperationException("The generated mesh could not be loaded: " + path);

            return mesh;
        }

        private CharacterRace CreateRace(Manifest manifest, List<CharacterPart> parts)
        {
            CharacterRace race = ScriptableObject.CreateInstance<CharacterRace>();
            race.name = manifest.name;
            CharacterGender[] genders = new CharacterGender[manifest.genders.Length];

            for (int index = 0; index < genders.Length; index++)
                genders[index] = GenderOf(parts, manifest.genders[index]);

            race.ApplyBodyForAuthoring((byte)manifest.id, manifest.displayName, genders,
                IdOf(parts, manifest.hands[0]), IdOf(parts, manifest.hands[1]),
                IdOf(parts, manifest.feet[0]), IdOf(parts, manifest.feet[1])
            );
            race.ApplyRowTitlesForAuthoring(manifest.hairstyleTitle, manifest.faceTitle);
            race.ApplyClothingForAuthoring(manifest.hasClothing);
            race.ApplyHairForAuthoring(manifest.hasHair);
            race.ApplyHairstylesForAuthoring(OptionsOf(parts, manifest.hairstyles));
            race.ApplyPalettesForAuthoring(
                RampsOf(manifest.palettes.skin),
                RampsOf(manifest.palettes.hair),
                RampsOf(manifest.palettes.eyes),
                RampsOf(manifest.palettes.clothing)
            );

            return race;
        }

        private CharacterGender GenderOf(List<CharacterPart> parts, GenderImport gender)
        {
            return new CharacterGender(gender.name, IdOf(parts, gender.head), IdOf(parts, gender.torso))
                .WithFaces(OptionsOf(parts, gender.faces))
                .WithFeatureTitle(gender.featureTitle)
                .WithFeatures(OptionsOf(parts, gender.features))
                .WithBodyAttachments(IdsOf(parts, gender.bodyAttachments));
        }

        private CharacterRaceOption[] OptionsOf(List<CharacterPart> parts, OptionImport[] imports)
        {
            CharacterRaceOption[] options = new CharacterRaceOption[imports.Length];

            for (int index = 0; index < imports.Length; index++)
            {
                bool isEmpty = string.IsNullOrEmpty(imports[index].part);
                byte part = isEmpty ? CharacterRaceOption.NO_PART : IdOf(parts, imports[index].part);
                options[index] = new CharacterRaceOption(imports[index].name, part)
                    .WithPartSwaps(SwapsOf(parts, imports[index].swaps));
            }

            return options;
        }

        private CharacterPartSwap[] SwapsOf(List<CharacterPart> parts, SwapImport[] imports)
        {
            if (imports == null)
                return new CharacterPartSwap[0];

            CharacterPartSwap[] swaps = new CharacterPartSwap[imports.Length];

            for (int index = 0; index < imports.Length; index++)
                swaps[index] = new CharacterPartSwap(IdOf(parts, imports[index].from), IdOf(parts, imports[index].to));

            return swaps;
        }

        private ColorRamp[] RampsOf(RampImport[] imports)
        {
            ColorRamp[] ramps = new ColorRamp[imports.Length];

            for (int index = 0; index < imports.Length; index++)
            {
                ColorImport[] steps = imports[index].steps;

                if (steps == null || steps.Length != ColorRamp.STEP_COUNT)
                    throw new InvalidOperationException("Every color ramp in the race manifest needs " + ColorRamp.STEP_COUNT + " steps.");

                ramps[index] = new ColorRamp(ColorOf(steps[0]), ColorOf(steps[1]), ColorOf(steps[2]), ColorOf(steps[3]));
            }

            return ramps;
        }

        private Color ColorOf(ColorImport color)
        {
            bool isValid = color.r >= 0 && color.r <= COLOR_MAX
                && color.g >= 0 && color.g <= COLOR_MAX
                && color.b >= 0 && color.b <= COLOR_MAX;

            if (isValid == false)
                throw new InvalidOperationException("The race manifest has a color outside the RGB range.");

            return new Color(color.r / COLOR_MAX, color.g / COLOR_MAX, color.b / COLOR_MAX);
        }

        private List<CharacterRace> ReplaceRace(IReadOnlyList<CharacterRace> existing, int raceId, CharacterRace replacement)
        {
            List<CharacterRace> races = new List<CharacterRace>();
            bool replaced = false;

            for (int index = 0; index < existing.Count; index++)
            {
                CharacterRace race = existing[index];
                bool isOwn = race != null && race.Id == raceId;
                races.Add(isOwn ? replacement : race);
                replaced |= isOwn;
            }

            if (replaced == false)
                races.Add(replacement);

            return races;
        }

        private void ValidateCatalog(List<CharacterPart> parts, List<CharacterRace> races)
        {
            CharacterPartCatalog candidate = ScriptableObject.CreateInstance<CharacterPartCatalog>();
            List<string> errors = new List<string>();

            try
            {
                candidate.ApplyForAuthoring(parts, races);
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

        private CharacterRace SaveRace(CharacterRace candidate, Manifest manifest)
        {
            CharacterRace saved = AssetDatabase.LoadAssetAtPath<CharacterRace>(manifest.asset);

            if (saved == null)
            {
                saved = Object.Instantiate(candidate);
                saved.name = manifest.name;
                AssetDatabase.CreateAsset(saved, manifest.asset);
            }
            else
                EditorUtility.CopySerialized(candidate, saved);

            EditorUtility.SetDirty(saved);
            AssetDatabase.SaveAssetIfDirty(saved);

            return saved;
        }

        private void RegisterRace(AddressableAssetSettings settings, CharacterRace race)
        {
            string path = AssetDatabase.GetAssetPath(race);
            string guid = AssetDatabase.AssetPathToGUID(path);
            AddressableAssetEntry entry = settings.FindAssetEntry(guid);
            bool isRegistered = entry != null && entry.labels.Contains(CONFIGS_LABEL);

            if (isRegistered)
                return;

            if (entry == null)
            {
                string rootGuid = AssetDatabase.AssetPathToGUID(AddressablesContentMenu.ROOT_PATH);
                AddressableAssetEntry root = settings.FindAssetEntry(rootGuid);
                AddressableAssetGroup group = root != null ? root.parentGroup : settings.DefaultGroup;
                entry = settings.CreateOrMoveEntry(guid, group);
                entry.address = path;
            }

            entry.SetLabel(CONFIGS_LABEL, true, true);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        private PartImport FindPartById(Manifest manifest, int id)
        {
            foreach (PartImport part in manifest.parts)
            {
                if (part.id == id)
                    return part;
            }

            return null;
        }

        private bool IsRemoved(Manifest manifest, int id)
        {
            foreach (RemovedImport removed in manifest.removedParts)
            {
                if (removed.id == id)
                    return true;
            }

            return false;
        }

        private byte IdOf(List<CharacterPart> parts, string name)
        {
            for (int index = 0; index < parts.Count; index++)
            {
                if (parts[index].Name == name)
                    return parts[index].Id;
            }

            throw new InvalidOperationException("The race manifest references a part that is neither in it nor in the catalog: " + name);
        }

        private byte[] IdsOf(List<CharacterPart> parts, string[] names)
        {
            byte[] ids = new byte[names.Length];

            for (int index = 0; index < names.Length; index++)
                ids[index] = IdOf(parts, names[index]);

            return ids;
        }

        [Serializable]
        private sealed class Manifest
        {
            public int id;
            public string name;
            public string displayName;
            public string asset;
            public string hairstyleTitle;
            public string faceTitle;
            public bool hasClothing;
            public bool hasHair;
            public string[] hands;
            public string[] feet;
            public OptionImport[] hairstyles;
            public GenderImport[] genders;
            public PartImport[] parts;
            public RemovedImport[] removedParts;
            public PaletteImport palettes;
        }

        [Serializable]
        private sealed class GenderImport
        {
            public string name;
            public string head;
            public string torso;
            public OptionImport[] faces;
            public string featureTitle;
            public OptionImport[] features;
            public string[] bodyAttachments;
        }

        [Serializable]
        private sealed class OptionImport
        {
            public string name;
            public string part;
            public SwapImport[] swaps;
        }

        [Serializable]
        private sealed class SwapImport
        {
            public string from;
            public string to;
        }

        [Serializable]
        private sealed class PartImport
        {
            public int id;
            public string name;
            public string slot;
            public string bone;
            public int detail;
            public int pivotMode;
            public float pivotX;
            public float pivotY;
            public float pivotZ;
            public float offsetX;
            public float offsetY;
            public float offsetZ;
            public float thumbTurnX;
            public float thumbTurnY;
            public float thumbTurnZ;
            public PieceImport[] pieces;
        }

        [Serializable]
        private sealed class PieceImport
        {
            public string name;
            public string bone;
            public float pivotX;
            public float pivotY;
            public float pivotZ;
            public float offsetX;
            public float offsetY;
            public float offsetZ;
            public string kind;
        }

        [Serializable]
        private sealed class RemovedImport
        {
            public string name;
            public int id;
        }

        [Serializable]
        private sealed class PaletteImport
        {
            public RampImport[] skin;
            public RampImport[] hair;
            public RampImport[] eyes;
            public RampImport[] clothing;
        }

        [Serializable]
        private sealed class RampImport
        {
            public ColorImport[] steps;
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
