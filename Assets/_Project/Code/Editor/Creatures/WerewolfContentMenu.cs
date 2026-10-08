using System;
using System.Collections.Generic;
using System.IO;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Combat;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Vox;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Mob;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Creatures
{
    /// <summary>Собирает волколака из сгенерированного арта: импорт, арматуру, вид, позу укуса и связи с мобом «волк».</summary>
    /// <remarks>
    /// Одной командой, чтобы импорт частей, описание арматуры, вид, каталоги и поза не разъехались.
    /// Перед ней запускаются генераторы: <c>Tools/Vox/build_werewolf_parts.py</c> и
    /// <c>Tools/Blender/build_werewolf_rig.py</c>. Повторный запуск безопасен: то, что выводится
    /// из арта, — точки крепления, кости, части, габарит тела — переписывается, а подобранное
    /// в инспекторе — походки, дыхание, хвост, числа позы укуса — остаётся.
    ///
    /// Точки крепления частей приходят из таблицы, которую пишет генератор: размер части и её точка
    /// крепления меняются только вместе (<c>.claude/pitfalls/character-art.md</c>).
    /// </remarks>
    public static class WerewolfContentMenu
    {
        private const string SETTINGS_ROOT = "Assets/_Project/Settings";
        private const string PARTS_FOLDER = "Assets/_Project/Art/Parts/Werewolf";
        private const string PARTS_TABLE_PATH = PARTS_FOLDER + "/WerewolfParts.json";
        private const string RIG_MODEL_PATH = "Assets/_Project/Art/Rigs/WerewolfRig.fbx";
        private const string RIG_PATH = SETTINGS_ROOT + "/Characters/Rigs/WerewolfRig.asset";
        private const string RIG_CATALOG_PATH = SETTINGS_ROOT + "/Characters/Rigs/CreatureRigCatalog.asset";
        private const string SPECIES_FOLDER = SETTINGS_ROOT + "/Creatures/Werewolf";
        private const string SPECIES_PATH = SPECIES_FOLDER + "/Werewolf.asset";
        private const string ANIMATION_PATH = SPECIES_FOLDER + "/WerewolfAnimationSettings.asset";
        private const string DEBUG_SETTINGS_PATH = SETTINGS_ROOT + "/Creatures/CreatureDebugSettings.asset";
        private const string WOLF_BITE_PATH = SETTINGS_ROOT + "/Combat/Actions/WolfBite.asset";
        private const string BITE_POSE_PATH = SETTINGS_ROOT + "/Combat/Animations/WolfBite.asset";
        private const string PRESENTATION_CATALOG_PATH = SETTINGS_ROOT + "/Combat/ActionPresentationCatalog.asset";
        private const string WOLF_PATH = SETTINGS_ROOT + "/Mobs/Species/Wolf.asset";
        private const string MOB_VISUAL_CATALOG_PATH = SETTINGS_ROOT + "/Mobs/MobVisualCatalog.asset";

        private const string SPECIES_NAME = "Werewolf";
        private const string RIG_NAME = "Werewolf";
        private const byte RIG_ID = 4;

        /// <summary>Кончик носа, метры вперёд от корня: под ним передний пояс ищет опору.</summary>
        private const float BODY_FRONT = 1.375f;

        /// <summary>Круп — хвост не считается: он не физичный и может задевать уступ.</summary>
        private const float BODY_BACK = -0.75f;

        /// <summary>Полуширина торса в плечах.</summary>
        private const float BODY_HALF_WIDTH = 0.3125f;

        /// <summary>Тонировка глаз ярче белого: материал без свечения, и так глаза горят и в тени.</summary>
        private const float EYE_GLOW = 2.5f;

        private const string TROT_NAME = "Trot";
        private const string BOUND_NAME = "Bound";
        private const float TROT_MIN_SPEED = 0f;
        private const float BOUND_MIN_SPEED = 3f;
        private const float GAIT_SWING_SHARE = 0.5f;
        private const int GAIT_MAX_LEGS_IN_AIR = 2;
        private const float BOUND_BODY_WAVE_DEGREES = 8f;
        private const float GAIT_SWITCH_MARGIN = 0.3f;

        /// <summary>Фазы отрыва: в начале цикла и в его середине.</summary>
        private const float FIRST_HALF = 0f;

        private const float SECOND_HALF = 0.5f;

        [MenuItem("CubePG/Creatures/Build Werewolf Content")]
        public static void Build()
        {
            ContentAuthoringGuard.RequireCleanScene();

            ImportParts();
            ImportRigModel();

            CreatureRigDefinition rig = BuildRig();
            CreatureSpecies werewolf = BuildSpecies(rig);
            CreatureDebugSettings debugSettings = LoadRequired<CreatureDebugSettings>(DEBUG_SETTINGS_PATH, "настройки отладочного водителя существ");

            BuildBitePose();
            LinkToTheWolf(werewolf);
            debugSettings.AddSpeciesForAuthoring(werewolf);
            EditorUtility.SetDirty(debugSettings);
            AssetDatabase.SaveAssets();

            Selection.activeObject = werewolf;
            Debug.Log("Werewolf content built: " + SPECIES_PATH + ", " + RIG_PATH + ", " + BITE_POSE_PATH + ".");
        }

        /// <summary>Ставит каждой части кратность и точку крепления из таблицы генератора и переимпортирует изменённые.</summary>
        private static void ImportParts()
        {
            AssetDatabase.ImportAsset(PARTS_FOLDER, ImportAssetOptions.ImportRecursive);

            foreach (WerewolfPartImport part in ReadPartsTable())
            {
                string path = PartPathOf(part.Name);
                VoxImporter importer = AssetImporter.GetAtPath(path) as VoxImporter;

                if (importer == null)
                    throw new InvalidOperationException("Нет части " + path + ": сначала python Tools/Vox/build_werewolf_parts.py.");

                bool hasChanged = importer.ApplyForAuthoring(VoxDetail.Base, VoxPivot.Custom, part.Pivot);

                if (hasChanged == false)
                    continue;

                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
            }
        }

        /// <remarks>Без аватара и аниматора: с ними на объекте появится <c>Animator</c> и будет спорить с процедурным слоем за кости.</remarks>
        private static void ImportRigModel()
        {
            AssetDatabase.ImportAsset(RIG_MODEL_PATH);

            ModelImporter importer = AssetImporter.GetAtPath(RIG_MODEL_PATH) as ModelImporter;

            if (importer == null)
                throw new InvalidOperationException("Нет арматуры " + RIG_MODEL_PATH + ": сначала Tools/Blender/build_werewolf_rig.py.");

            importer.animationType = ModelImporterAnimationType.None;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.bakeAxisConversion = false;
            importer.useFileScale = true;
            importer.SaveAndReimport();
        }

        private static CreatureRigDefinition BuildRig()
        {
            CreatureRigDefinition rig = LoadOrCreate<CreatureRigDefinition>(RIG_PATH);
            rig.ApplyForAuthoring(RIG_ID, RIG_NAME, CreatureBone.Hips, RigSlots(), RigLimbs());
            EditorUtility.SetDirty(rig);

            CreatureRigCatalog catalog = LoadRequired<CreatureRigCatalog>(RIG_CATALOG_PATH, "каталог арматур существ");
            catalog.AddRigForAuthoring(rig);
            EditorUtility.SetDirty(catalog);

            return rig;
        }

        /// <remarks>Имена — кости <c>Tools/Blender/build_werewolf_rig.py</c>.</remarks>
        private static List<CreatureRigSlot> RigSlots()
        {
            CreatureBone[] bones =
            {
                CreatureBone.Hips, CreatureBone.Spine, CreatureBone.Chest, CreatureBone.Neck, CreatureBone.Head,
                CreatureBone.Jaw, CreatureBone.Tail,
                CreatureBone.LeftUpperLeg, CreatureBone.LeftLowerLeg, CreatureBone.LeftFoot,
                CreatureBone.RightUpperLeg, CreatureBone.RightLowerLeg, CreatureBone.RightFoot,
                CreatureBone.LeftFrontUpperLeg, CreatureBone.LeftFrontLowerLeg, CreatureBone.LeftFrontFoot,
                CreatureBone.RightFrontUpperLeg, CreatureBone.RightFrontLowerLeg, CreatureBone.RightFrontFoot
            };

            List<CreatureRigSlot> slots = new List<CreatureRigSlot>(bones.Length);

            foreach (CreatureBone bone in bones)
                slots.Add(new CreatureRigSlot(bone, bone.ToString()));

            return slots;
        }

        /// <remarks>Шагатель раскладывает ноги парами «левая, правая» от переднего пояса к заднему.</remarks>
        private static List<CreatureLimb> RigLimbs()
        {
            return new List<CreatureLimb>
            {
                Leg("Front left leg", CreatureBodySide.Left, CreatureBone.LeftFrontUpperLeg, CreatureBone.LeftFrontLowerLeg, CreatureBone.LeftFrontFoot),
                Leg("Front right leg", CreatureBodySide.Right, CreatureBone.RightFrontUpperLeg, CreatureBone.RightFrontLowerLeg, CreatureBone.RightFrontFoot),
                Leg("Hind left leg", CreatureBodySide.Left, CreatureBone.LeftUpperLeg, CreatureBone.LeftLowerLeg, CreatureBone.LeftFoot),
                Leg("Hind right leg", CreatureBodySide.Right, CreatureBone.RightUpperLeg, CreatureBone.RightLowerLeg, CreatureBone.RightFoot)
            };
        }

        private static CreatureLimb Leg(string name, CreatureBodySide side, params CreatureBone[] bones)
        {
            return new CreatureLimb(name, CreatureLimbKind.Leg, side, bones);
        }

        /// <remarks>
        /// Настройки ног и походки задаются один раз, при создании: дальше их подбирают в инспекторе,
        /// и повторный запуск их не трогает. Настройки ног — свой ассет вида, их числа приняты глазами
        /// ещё на отладочном четвероногом вехи M6, на чьи ноги волколак встал число в число.
        /// </remarks>
        private static CreatureSpecies BuildSpecies(CreatureRigDefinition rig)
        {
            EnsureFolder(SPECIES_FOLDER);

            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);

            if (species == null)
            {
                CharacterAnimationSettings animation = LoadRequired<CharacterAnimationSettings>(ANIMATION_PATH, "настройки ног волколака");

                species = ScriptableObject.CreateInstance<CreatureSpecies>();
                species.ApplyMotionForAuthoring(animation, DefaultGaits());
                AssetDatabase.CreateAsset(species, SPECIES_PATH);
            }

            GameObject model = LoadRequired<GameObject>(RIG_MODEL_PATH, "арматура волколака");

            species.ApplyBodyForAuthoring(SPECIES_NAME, rig, model, Parts(), BODY_FRONT, BODY_BACK, BODY_HALF_WIDTH);
            EditorUtility.SetDirty(species);

            return species;
        }

        /// <summary>Рысь с места и галоп с трёх метров в секунду: диагонали вместе, потом передние вместе и задние вместе.</summary>
        /// <remarks>Ноги по порядку конечностей арматуры: передняя левая, передняя правая, задняя левая, задняя правая.</remarks>
        private static GaitSet DefaultGaits()
        {
            Gait trot = new Gait(TROT_NAME, TROT_MIN_SPEED, GAIT_SWING_SHARE, GAIT_MAX_LEGS_IN_AIR, FIRST_HALF, SECOND_HALF, SECOND_HALF, FIRST_HALF);
            Gait bound = new Gait(BOUND_NAME, BOUND_MIN_SPEED, GAIT_SWING_SHARE, GAIT_MAX_LEGS_IN_AIR, FIRST_HALF, FIRST_HALF, SECOND_HALF, SECOND_HALF)
                .WithBodyWaveDegrees(BOUND_BODY_WAVE_DEGREES);

            return new GaitSet(GAIT_SWITCH_MARGIN, trot, bound);
        }

        /// <remarks>Каждая часть висит ровно в начале своей кости: смещение и поворот нулевые, точку держит импорт.</remarks>
        private static List<CreaturePart> Parts()
        {
            Color glow = new Color(EYE_GLOW, EYE_GLOW, EYE_GLOW, 1f);
            Mesh foot = PartMesh("WerewolfFoot");

            return new List<CreaturePart>
            {
                new CreaturePart("Torso", CreatureBone.Spine, PartMesh("WerewolfTorso"), Color.white),
                new CreaturePart("Neck and mane", CreatureBone.Neck, PartMesh("WerewolfNeck"), Color.white),
                new CreaturePart("Head", CreatureBone.Head, PartMesh("WerewolfHead"), Color.white),
                new CreaturePart("Eyes", CreatureBone.Head, PartMesh("WerewolfEyes"), glow),
                new CreaturePart("Lower jaw", CreatureBone.Jaw, PartMesh("WerewolfJaw"), Color.white),
                new CreaturePart("Tail", CreatureBone.Tail, PartMesh("WerewolfTail"), Color.white),
                new CreaturePart("Front left foot", CreatureBone.LeftFrontFoot, foot, Color.white),
                new CreaturePart("Front right foot", CreatureBone.RightFrontFoot, foot, Color.white),
                new CreaturePart("Hind left foot", CreatureBone.LeftFoot, foot, Color.white),
                new CreaturePart("Hind right foot", CreatureBone.RightFoot, foot, Color.white)
            };
        }

        /// <summary>Поза укуса создаётся с числами по умолчанию из кода; подобранные в инспекторе не перезаписываются.</summary>
        private static void BuildBitePose()
        {
            CombatActionDefinition bite = LoadRequired<CombatActionDefinition>(WOLF_BITE_PATH, "сначала CubePG > Combat > Rebuild Combat Content");
            CreatureBiteAnimation pose = LoadOrCreate<CreatureBiteAnimation>(BITE_POSE_PATH);
            ActionPresentationCatalog presentation = LoadRequired<ActionPresentationCatalog>(PRESENTATION_CATALOG_PATH, "каталог отображения действий");

            presentation.ApplyPoseForAuthoring(bite, pose);
            EditorUtility.SetDirty(presentation);
        }

        /// <remarks>
        /// Без моба «волк» команда всё равно собирает существо: на чистом проекте его заведёт
        /// <c>CubePG > Mobs > Create Mob Content</c>, и тело он возьмёт уже волколачье.
        /// </remarks>
        private static void LinkToTheWolf(CreatureSpecies werewolf)
        {
            MobSpeciesDefinition wolf = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(WOLF_PATH);
            MobVisualCatalog visuals = AssetDatabase.LoadAssetAtPath<MobVisualCatalog>(MOB_VISUAL_CATALOG_PATH);

            if (wolf == null || visuals == null)
            {
                Debug.Log("Моба «волк» ещё нет: тело волколака он получит из CubePG > Mobs > Create Mob Content.");

                return;
            }

            wolf.ApplyBodyForAuthoring(MobSpeciesDefinition.DEFAULT_RADIUS, MobSpeciesDefinition.DEFAULT_HEIGHT);
            visuals.ApplyVisualForAuthoring(wolf, werewolf);
            EditorUtility.SetDirty(wolf);
            EditorUtility.SetDirty(visuals);
        }

        private static WerewolfPartImport[] ReadPartsTable()
        {
            if (File.Exists(PARTS_TABLE_PATH) == false)
                throw new InvalidOperationException("Нет таблицы " + PARTS_TABLE_PATH + ": сначала python Tools/Vox/build_werewolf_parts.py.");

            WerewolfPartImportTable table = JsonUtility.FromJson<WerewolfPartImportTable>(File.ReadAllText(PARTS_TABLE_PATH));

            return table.Parts;
        }

        private static Mesh PartMesh(string partName)
        {
            return LoadRequired<Mesh>(PartPathOf(partName), "часть волколака");
        }

        private static string PartPathOf(string partName)
        {
            return PARTS_FOLDER + "/" + partName + ".vox";
        }

        private static T LoadRequired<T>(string path, string hint) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);

            if (asset == null)
                throw new InvalidOperationException("Нет ассета " + path + ": " + hint + ".");

            return asset;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);

            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);

            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            int lastSlash = path.LastIndexOf('/');
            string parent = path.Substring(0, lastSlash);
            string name = path.Substring(lastSlash + 1);

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        /// <summary>Строка таблицы генератора: имя части и её точка крепления в вокселях модели, в осях Unity.</summary>
        [Serializable]
        private sealed class WerewolfPartImport
        {
            [SerializeField] private string _name;
            [SerializeField] private Vector3 _pivot;

            public string Name => _name;
            public Vector3 Pivot => _pivot;
        }

        [Serializable]
        private sealed class WerewolfPartImportTable
        {
            [SerializeField] private WerewolfPartImport[] _parts;

            public WerewolfPartImport[] Parts => _parts;
        }
    }
}
