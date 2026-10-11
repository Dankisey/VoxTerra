using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Tests.Movement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Characters
{
    /// <summary>Настоящая арматура игрока с оружием и крылом, которую кадр за кадром ведёт исполнитель позы.</summary>
    /// <remarks>
    /// Сцена своя, а не открытая в редакторе: тест не делает её изменённой. Вход задаёт сценарий, время —
    /// стенд: два кадра на тик, как при 60 кадрах в секунду.
    /// </remarks>
    internal sealed class HumanoidPoseStand : IDisposable
    {
        public const int FRAMES_PER_TICK = 2;
        public const float FRAME_SECONDS = 1f / 60f;

        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string WEAPONS_PATH = "Assets/_Project/Settings/Combat/WeaponModels/WeaponVisualCatalog.asset";
        private const string MATERIAL_PATH = "Assets/_Project/Art/Materials/Character.mat";
        private const uint START_TICK = 1000u;

        /// <summary>Не ноль: время без масштаба в игре никогда не начинается с нуля.</summary>
        private const float START_TIME = 10f;

        private readonly Scene _scene;
        private readonly CreatureRigView _rig;
        private readonly HumanoidPose _pose;
        private readonly HumanoidPoseDriver _driver;
        private readonly MovementTestWorld _world;

        private HumanoidPoseInput _input;
        private uint _tick = START_TICK;
        private int _frame;
        private float _now = START_TIME;

        public HumanoidPoseStand()
        {
            _scene = EditorSceneManager.NewPreviewScene();
            _world = new MovementTestWorld();

            CharacterAnimationSettings animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            Combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            ActionPresentationCatalog presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_PATH);
            WeaponVisualCatalog weapons = AssetDatabase.LoadAssetAtPath<WeaponVisualCatalog>(WEAPONS_PATH);

            GameObject rigObject = new GameObject("Humanoid pose stand");
            SceneManager.MoveGameObjectToScene(rigObject, _scene);
            Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH), rigObject.transform, false);
            _rig = rigObject.AddComponent<CreatureRigView>();
            _rig.Bind(AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH));

            _pose = new HumanoidPose(
                _rig,
                new WeaponAssembler(weapons, material),
                new GliderWingAssembler(material, animation),
                Combat,
                presentation,
                animation
            );
            _driver = new HumanoidPoseDriver(_world, animation);
            _input.NeedsOwnSmoothing = true;
            _input.RootRotation = Quaternion.identity;
        }

        public delegate void InputChange(uint tick, ref HumanoidPoseInput input);

        public CombatCatalog Combat { get; }

        public MovementTestWorld World => _world;

        public HumanoidPose Pose => _pose;

        public Transform RigTransform => _rig.transform;

        public uint Tick => _tick;

        public float Now => _now;

        /// <summary>Идёт заданное число тиков; перед каждым сценарий меняет вход.</summary>
        public void RunTicks(int ticks, InputChange change, HumanoidPoseRecording recording)
        {
            for (int index = 0; index < ticks; index++)
            {
                _tick++;
                change(_tick, ref _input);

                for (int frame = 0; frame < FRAMES_PER_TICK; frame++)
                    DriveFrame(frame, recording);
            }
        }

        /// <remarks>Оружие и крыло уходят вместе со сценой: их собственное удаление рассчитано на игру, не на редактор.</remarks>
        public void Dispose()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
            _world.Dispose();
        }

        private void DriveFrame(int frameInTick, HumanoidPoseRecording recording)
        {
            float alpha = frameInTick / (float)FRAMES_PER_TICK;
            _input.Clock = new HumanoidPoseClock(_tick, alpha, FRAME_SECONDS, _now);
            _driver.Drive(_pose, _input);

            recording.CaptureIfDue(_frame, _rig.transform);

            _frame++;
            _now += FRAME_SECONDS;
        }
    }
}
