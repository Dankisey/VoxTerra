using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _Project.Code.Editor.Poses.Stands
{
    /// <summary>Что моб знает о себе в кадре: всё, что отображению моба даёт сеть.</summary>
    public struct MobStandFrame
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

        /// <summary>У моба есть враг: оружие наготове. Стенд показывает боевые позы, поэтому по умолчанию наготове.</summary>
        public bool IsAlert;

        public ClimbState Climb;
        public bool IsHeld;
        public bool IsThrown;

        /// <summary>Куда тянется свободная кисть: к телу, которое моб хватает.</summary>
        public HandReach FreeHandReach;

        /// <summary>Пустой кадр моба наготове — с него начинаются сценарии боевых поз.</summary>
        public static MobStandFrame Ready => new MobStandFrame { IsAlert = true };
    }

    /// <summary>Настоящий гуманоидный моб из каталога, которого кадр за кадром ведёт отображение моба.</summary>
    /// <remarks>Сцена своя, а не открытая в редакторе. Два кадра на тик, как при 60 кадрах в секунду.</remarks>
    public sealed class MobPoseStand : IDisposable
    {
        public const int FRAMES_PER_TICK = 2;
        public const float FRAME_SECONDS = 1f / 60f;

        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string MATERIAL_PATH = "Assets/_Project/Art/Materials/Character.mat";
        private const uint START_TICK = 1000u;

        /// <summary>Не ноль: время без масштаба в игре никогда не начинается с нуля.</summary>
        private const float START_TIME = 10f;

        private readonly Scene _scene;
        private readonly GameObjectFactory _objects;
        private readonly CreatureBody _body;
        private readonly MobHumanoidPose _pose;
        private readonly IWorld _world;
        private readonly CharacterAnimationSettings _animation;
        private readonly MovementBody _shape;

        private MobStandFrame _frame = MobStandFrame.Ready;
        private uint _tick = START_TICK;
        private int _frameIndex;
        private float _now = START_TIME;

        public MobPoseStand(IWorld world, MobStandBody mob)
        {
            _scene = EditorSceneManager.NewPreviewScene();

            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(mob.SpeciesPath);
            _animation = species.Animation;
            _world = world;
            _shape = mob.Shape;
            MobWeaponVisual weapon = AssetDatabase.LoadAssetAtPath<MobWeaponVisual>(mob.WeaponPath);
            Presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_PATH);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            Combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);

            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            _body = new CreatureAssembler(material, _objects).Assemble(species, Vector3.zero, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(_body.Root, _scene);

            _pose = new MobHumanoidPose(_body, weapon, Combat, Presentation, world);
        }

        public delegate void FrameChange(uint tick, ref MobStandFrame frame);

        public CombatCatalog Combat { get; }

        public Transform Root => _body.Root.transform;

        public ActionPresentationCatalog Presentation { get; }

        public uint Tick => _tick;

        public HumanoidPose Pose => _pose.Pose;

        public PoseFrame PreviewFrame => new PoseFrame(
            default(HumanoidPoseInput),
            _body.Rig,
            CharacterProportions.Of(_body.Rig, _body.Rig.transform.lossyScale.y, _animation),
            0f,
            0f,
            0f,
            _world,
            _animation,
            _pose.Pose.Body.DodgePoseShare
        );

        public CreatureBody Body => _body;

        public void RunTicks(int ticks, FrameChange change, IPoseFrameWatcher watcher)
        {
            for (int index = 0; index < ticks * FRAMES_PER_TICK; index++)
                RunFrame(change, watcher);
        }

        /// <summary>Один кадр; на первом кадре тика хозяин меняет то, что моб знает о себе.</summary>
        public void RunFrame(FrameChange change, IPoseFrameWatcher watcher)
        {
            int frameInTick = _frameIndex % FRAMES_PER_TICK;

            if (frameInTick == 0)
            {
                _tick++;
                change(_tick, ref _frame);
            }

            DriveFrame(frameInTick, watcher);
        }

        public void Dispose()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
            _objects.Dispose();
        }

        private void DriveFrame(int frameInTick, IPoseFrameWatcher watcher)
        {
            float alpha = frameInTick / (float)FRAMES_PER_TICK;
            MobPoseFrame frame = new MobPoseFrame
            {
                Action = _frame.Action,
                AimPoint = _frame.AimPoint,
                LookPoint = _frame.LookPoint,
                Shape = _shape,
                IsGrounded = _frame.IsGrounded,
                IsStaggered = _frame.IsStaggered,
                StepUpDirection = _frame.StepUpDirection,
                IsSwimming = _frame.IsSwimming,
                IsAlert = _frame.IsAlert,
                Climb = _frame.Climb,
                IsHeld = _frame.IsHeld,
                IsThrown = _frame.IsThrown,
                FreeHandReach = _frame.FreeHandReach
            };

            _pose.Drive(frame, new PoseClock(_tick, alpha, FRAME_SECONDS, _now));
            _body.FitTorso();

            watcher?.CaptureIfDue(_frameIndex, _body.Root.transform);
            _frameIndex++;
            _now += FRAME_SECONDS;
        }
    }
}
