using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Characters;
using _Project.Code.Tests.Infrastructure;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _Project.Code.Tests.Creatures
{
    /// <summary>Что гоблин знает о себе в кадре: всё, что отображению моба даёт сеть.</summary>
    internal struct GoblinPoseFrame
    {
        public CombatActionState Action;

        /// <summary>Серверная точка прицела: упреждение и навес уже в ней.</summary>
        public float3 AimPoint;

        /// <summary>Сама цель: на неё смотрит голова.</summary>
        public float3 LookPoint;

        public bool IsGrounded;
        public bool IsStaggered;
        public float3 StepUpDirection;
        public bool IsSwimming;
        public ClimbState Climb;
    }

    /// <summary>Настоящий гоблин из каталога, которого кадр за кадром ведёт отображение моба.</summary>
    /// <remarks>Сцена своя, а не открытая в редакторе. Два кадра на тик, как при 60 кадрах в секунду.</remarks>
    internal sealed class GoblinPoseStand : IDisposable
    {
        public const int FRAMES_PER_TICK = 2;
        public const float FRAME_SECONDS = 1f / 60f;
        public const ushort SHOT_ID = 302;

        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Goblin/Goblin.asset";
        private const string BOW_PATH = "Assets/_Project/Settings/Creatures/Goblin/GoblinBowVisual.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string MATERIAL_PATH = "Assets/_Project/Art/Materials/Character.mat";
        private const uint START_TICK = 1000u;
        private const float RADIUS = 0.28f;
        private const float HEIGHT = 1.32f;

        /// <summary>Не ноль: время без масштаба в игре никогда не начинается с нуля.</summary>
        private const float START_TIME = 10f;

        private readonly Scene _scene;
        private readonly GameObjectFactory _objects;
        private readonly CreatureBody _body;
        private readonly MobHumanoidPose _pose;

        private GoblinPoseFrame _frame;
        private uint _tick = START_TICK;
        private int _frameIndex;
        private float _now = START_TIME;

        public GoblinPoseStand(IWorld world)
        {
            _scene = EditorSceneManager.NewPreviewScene();

            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);
            MobBowVisual bow = AssetDatabase.LoadAssetAtPath<MobBowVisual>(BOW_PATH);
            ActionPresentationCatalog presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_PATH);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            Combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);

            _objects = new GameObjectFactory(new PreloadedTestAssetsLoader());
            _body = new CreatureAssembler(material, _objects).Assemble(species, Vector3.zero, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(_body.Root, _scene);

            _pose = new MobHumanoidPose(_body, bow, Combat, presentation, world);
        }

        public delegate void FrameChange(uint tick, ref GoblinPoseFrame frame);

        public CombatCatalog Combat { get; }

        public Transform Root => _body.Root.transform;

        public uint Tick => _tick;

        public static MovementBody Shape => new MovementBody { Radius = RADIUS, Height = HEIGHT };

        public void RunTicks(int ticks, FrameChange change, HumanoidPoseRecording recording)
        {
            for (int index = 0; index < ticks; index++)
            {
                _tick++;
                change(_tick, ref _frame);

                for (int frame = 0; frame < FRAMES_PER_TICK; frame++)
                    DriveFrame(frame, recording);
            }
        }

        public void Dispose()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
            _objects.Dispose();
        }

        private void DriveFrame(int frameInTick, HumanoidPoseRecording recording)
        {
            float alpha = frameInTick / (float)FRAMES_PER_TICK;
            MobPoseFrame frame = new MobPoseFrame
            {
                Action = _frame.Action,
                AimPoint = _frame.AimPoint,
                LookPoint = _frame.LookPoint,
                Shape = Shape,
                IsGrounded = _frame.IsGrounded,
                IsStaggered = _frame.IsStaggered,
                StepUpDirection = _frame.StepUpDirection,
                IsSwimming = _frame.IsSwimming,
                Climb = _frame.Climb
            };

            _pose.Drive(frame, new HumanoidPoseClock(_tick, alpha, FRAME_SECONDS, _now));
            _body.FitTorso();

            recording.CaptureIfDue(_frameIndex, _body.Root.transform);
            _frameIndex++;
            _now += FRAME_SECONDS;
        }
    }
}
