using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <remarks>
    /// Не <c>MonoBehaviour</c>: логики нет, а владеет им создатель — отображение моба или отладочный водитель.
    /// Корень — ступни существа, как у игрока.
    /// </remarks>
    public sealed class CreatureBody
    {
        private Renderer[] _modelRenderers;
        private GameObjectLease _model;
        private HumanoidTorsoBinding _torso;

        public CreatureBody(
            CreatureSpecies species,
            GameObject root,
            CreatureRigView rig,
            FootPlacement feet,
            LegPairLayout[] pairs,
            CreatureBone[] footBones,
            Vector3 rearJointRest,
            IReadOnlyList<MeshRenderer> renderers,
            CombatantRenderParts renderParts = null
        )
        {
            RenderParts = renderParts ?? new CombatantRenderParts();
            Species = species;
            Root = root;
            Rig = rig;
            Feet = feet;
            Pairs = pairs;
            FootBones = footBones;
            RearJointRest = rearJointRest;
            Renderers = renderers;
            Pose = new CreaturePose(this);
        }

        public CreatureSpecies Species { get; }

        public CombatantRenderParts RenderParts { get; }

        /// <summary>Корень существа: ступни и курс корпуса. Его двигает водитель.</summary>
        public GameObject Root { get; }

        public CreatureRigView Rig { get; }
        public FootPlacement Feet { get; }

        public LegPairLayout[] Pairs { get; }

        /// <summary>Кость стопы каждой ноги в порядке ног шагателя.</summary>
        public CreatureBone[] FootBones { get; }

        /// <summary>Сустав заднего пояса в позе покоя, в осях корня: вокруг него наклоняется корпус.</summary>
        public Vector3 RearJointRest { get; }

        public IReadOnlyList<MeshRenderer> Renderers { get; }

        public CreaturePose Pose { get; }

        /// <summary>Насколько включена волна корпуса, от нуля до единицы. Гаснет, пока пояс перепрыгивает перепад.</summary>
        public float WaveWeight { get; set; } = 1f;

        /// <summary>Поза боевого действия, которую тело показывает в этом кадре. Стойка, пока действия нет.</summary>
        /// <remarks>Её догоняет <c>MobAttackPoser</c>, а кости по ней ставит <see cref="CreaturePoser"/>.</remarks>
        public CreatureActionPose ActionPose { get; set; } = CreatureActionPose.Stance;

        /// <summary>Сколько секунд тело дышит: от этого числа считается холостое движение пасти.</summary>
        public float BreathSeconds { get; set; }

        /// <summary>Идёт ли боевое действие в этом кадре. Вью читает его фазу; стоячая поза при этом плавно гаснет.</summary>
        public bool IsPerformingAction { get; set; }

        public CreatureIdleMotion Idle { get; } = new CreatureIdleMotion();

        public CreatureSwimPose Swim { get; } = new CreatureSwimPose();

        public StaggerHeadMotion HeadStagger { get; } = new StaggerHeadMotion();

        public bool HasJaw => Rig.BoneOf(CreatureBone.Jaw) != null;

        /// <summary>Взмахи крыльев. <c>null</c> у существа без крыльев.</summary>
        public WingMotion Wings { get; private set; }

        /// <summary>Корпус в полёте. Есть ровно у тех, у кого есть крылья.</summary>
        public FlightAttitude Flight { get; private set; }

        public bool HasWings => Wings != null;

        public FlyingCreatureStaggerPose FlyingStagger { get; } = new FlyingCreatureStaggerPose();

        /// <summary>Сетевой летун раскрывает крылья перед отрывом, пока Grounded ещё не сменился.</summary>
        public bool IsFlightRequested { get; set; }

        public GroundWingSupportPose GroundWings { get; } = new GroundWingSupportPose();

        /// <summary>Хвост на своей кости. <c>null</c> у существа без хвоста.</summary>
        public TailMotion Tail { get; private set; }

        public bool HasTail => Tail != null;

        public CreatureBody WithModel(GameObjectLease model, Renderer[] modelRenderers)
        {
            if (_model != null)
                throw new InvalidOperationException("The creature already owns a model instance.");

            _model = model ?? throw new ArgumentNullException(nameof(model));
            _modelRenderers = modelRenderers;

            foreach (Renderer renderer in _modelRenderers)
                RenderParts.Add(renderer, RenderPartKind.Model);

            return this;
        }

        public CreatureBody WithTorso(HumanoidTorsoBinding torso)
        {
            _torso = torso;

            return this;
        }

        public void FitTorso()
        {
            _torso?.Fit();
        }

        public CreatureBody WithWings(WingMotion wings, FlightAttitude flight)
        {
            Wings = wings;
            Flight = flight;

            return this;
        }

        public CreatureBody WithTail(TailMotion tail)
        {
            Tail = tail;

            return this;
        }

        public void ResetStaggerPose()
        {
            Pose.ResetStaggerPose();
        }

        public void Destroy()
        {
            foreach (MeshRenderer renderer in Renderers)
                RenderParts.Remove(renderer);

            if (_modelRenderers != null)
            {
                foreach (Renderer renderer in _modelRenderers)
                    RenderParts.Remove(renderer);

                _modelRenderers = null;
            }

            _model?.Dispose();
            _model = null;

            if (Root == null)
                return;

            if (Application.isPlaying)
                Object.Destroy(Root);
            else
                Object.DestroyImmediate(Root);
        }
    }
}
