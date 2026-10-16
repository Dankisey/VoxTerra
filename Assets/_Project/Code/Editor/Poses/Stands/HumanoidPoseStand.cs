using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Poses.Stands
{
    /// <summary>Настоящая арматура игрока с оружием и крылом, которую кадр за кадром ведёт исполнитель позы.</summary>
    /// <remarks>
    /// Сцена своя, а не открытая в редакторе: стенд не делает её изменённой. Вход задаёт хозяин стенда, время —
    /// стенд: два кадра на тик, как при 60 кадрах в секунду. Мир даёт хозяин и сам его освобождает.
    /// </remarks>
    public sealed class HumanoidPoseStand : IDisposable
    {
        public const int FRAMES_PER_TICK = 2;
        public const float FRAME_SECONDS = 1f / 60f;

        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string WEAPONS_PATH = "Assets/_Project/Settings/Combat/WeaponModels/WeaponVisualCatalog.asset";
        private const string PARTS_PATH = "Assets/_Project/Settings/Characters/CharacterPartCatalog.asset";
        private const string MATERIAL_PATH = "Assets/_Project/Art/Materials/Character.mat";
        private const uint START_TICK = 1000u;

        /// <summary>Не ноль: время без масштаба в игре никогда не начинается с нуля.</summary>
        private const float START_TIME = 10f;

        private readonly Scene _scene;
        private readonly CreatureRigView _rig;
        private readonly HumanoidPose _pose;
        private readonly HumanoidPoseDriver _driver;
        private readonly IWorld _world;
        private readonly CharacterAnimationSettings _animation;

        private CharacterAssembly _body;
        private HumanoidPoseInput _input;
        private uint _tick = START_TICK;
        private int _frame;
        private float _now = START_TIME;

        public HumanoidPoseStand(IWorld world)
        {
            _scene = EditorSceneManager.NewPreviewScene();

            CharacterAnimationSettings animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);
            _animation = animation;
            _world = world;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            Combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            Presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_PATH);
            WeaponVisualCatalog weapons = AssetDatabase.LoadAssetAtPath<WeaponVisualCatalog>(WEAPONS_PATH);

            Root = new GameObject("Humanoid pose stand");
            SceneManager.MoveGameObjectToScene(Root, _scene);
            Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH), Root.transform, false);
            _rig = Root.AddComponent<CreatureRigView>();
            _rig.Bind(AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH));

            _pose = new HumanoidPose(
                _rig,
                new WeaponAssembler(weapons, material),
                new GliderWingAssembler(animation),
                Combat,
                Presentation,
                animation
            );
            _driver = new HumanoidPoseDriver(world, animation);
            _input.NeedsOwnSmoothing = true;
            _input.RootRotation = Quaternion.identity;
        }

        public delegate void InputChange(uint tick, ref HumanoidPoseInput input);

        public CombatCatalog Combat { get; }

        public ActionPresentationCatalog Presentation { get; }

        /// <summary>Корень тела: его можно перенести в другую сцену предпросмотра, тогда удаляет его хозяин.</summary>
        public GameObject Root { get; }

        public HumanoidPose Pose => _pose;

        public PoseFrame PreviewFrame => new PoseFrame(
            _input,
            _rig,
            CharacterProportions.Of(_rig, _rig.transform.lossyScale.y, _animation),
            0f,
            0f,
            0f,
            _world,
            _animation,
            _pose.Body.DodgePoseShare
        );

        public Transform RigTransform => _rig.transform;

        public uint Tick => _tick;

        public float Now => _now;

        /// <summary>Надевает видимое тело — голову, торс, кисти и стопы штатного набора.</summary>
        /// <remarks>Тесты эталонов тела не надевают: записывается вся иерархия, и части изменили бы эталон.</remarks>
        public void AssembleBody()
        {
            CharacterPartCatalog parts = AssetDatabase.LoadAssetAtPath<CharacterPartCatalog>(PARTS_PATH);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            _body = new CharacterAssembler(parts, material).Assemble(_rig, AppearanceSet.FromPreset(parts.DefaultPreset), _pose.Equipment.RenderParts);
        }

        /// <summary>Идёт заданное число тиков; перед каждым хозяин меняет вход.</summary>
        public void RunTicks(int ticks, InputChange change, IPoseFrameWatcher watcher)
        {
            for (int index = 0; index < ticks * FRAMES_PER_TICK; index++)
                RunFrame(change, watcher);
        }

        /// <summary>Один кадр; на первом кадре тика хозяин меняет вход.</summary>
        public void RunFrame(InputChange change, IPoseFrameWatcher watcher)
        {
            int frameInTick = _frame % FRAMES_PER_TICK;

            if (frameInTick == 0)
            {
                _tick++;
                change(_tick, ref _input);
            }

            float alpha = frameInTick / (float)FRAMES_PER_TICK;
            _input.Clock = new PoseClock(_tick, alpha, FRAME_SECONDS, _now);
            _driver.Drive(_pose, _input);
            _body?.FitTorso();

            watcher?.CaptureIfDue(_frame, Root.transform);

            _frame++;
            _now += FRAME_SECONDS;
        }

        /// <remarks>Оружие и крыло уходят вместе со сценой: их собственное удаление рассчитано на игру, не на редактор.</remarks>
        public void Dispose()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
        }
    }
}
