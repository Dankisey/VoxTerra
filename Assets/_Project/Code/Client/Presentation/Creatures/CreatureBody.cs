using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Собранное существо на экране: объект, его арматура, шагатель его ног и крылья, если они есть.</summary>
    /// <remarks>
    /// Не <c>MonoBehaviour</c>: логики нет, а владеет им создатель — сейчас отладочный водитель,
    /// в M7 реестр мобов. Корень — ступни существа, как у игрока; кости правит <see cref="CreaturePoser"/>.
    /// </remarks>
    public sealed class CreatureBody
    {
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
            IReadOnlyList<MeshRenderer> renderers
        )
        {
            Species = species;
            Root = root;
            Rig = rig;
            Feet = feet;
            Pairs = pairs;
            FootBones = footBones;
            RearJointRest = rearJointRest;
            Renderers = renderers;
        }

        public CreatureSpecies Species { get; }

        /// <summary>Корень существа: ступни и курс корпуса. Его двигает водитель.</summary>
        public GameObject Root { get; }

        public CreatureRigView Rig { get; }
        public FootPlacement Feet { get; }

        /// <summary>Пояса ног, снятые с позы покоя арматуры.</summary>
        public LegPairLayout[] Pairs { get; }

        /// <summary>Кость стопы каждой ноги в порядке ног шагателя.</summary>
        public CreatureBone[] FootBones { get; }

        /// <summary>Сустав заднего пояса в позе покоя, в осях корня: вокруг него наклоняется корпус.</summary>
        public Vector3 RearJointRest { get; }

        /// <summary>Отрисовщики частей тела: по ним идёт вспышка урона.</summary>
        public IReadOnlyList<MeshRenderer> Renderers { get; }

        /// <summary>Насколько включена волна корпуса, от нуля до единицы. Гаснет, пока пояс перепрыгивает перепад.</summary>
        public float WaveWeight { get; set; } = 1f;

        /// <summary>Поза боевого действия, которую тело показывает в этом кадре. Стойка, пока действия нет.</summary>
        /// <remarks>Её догоняет <c>MobAttackPoser</c>, а кости по ней ставит <see cref="CreaturePoser"/>.</remarks>
        public CreatureActionPose ActionPose { get; set; } = CreatureActionPose.Stance;

        /// <summary>Сколько секунд тело дышит: от этого числа считается холостое движение пасти.</summary>
        public float BreathSeconds { get; set; }

        /// <summary>Идёт ли боевое действие в этом кадре. Вью читает его фазу; стоячая поза при этом плавно гаснет.</summary>
        public bool IsPerformingAction { get; set; }

        /// <summary>Косметическое дыхание, перенос веса и спокойный взгляд. Не меняет положение сетевого корня.</summary>
        public CreatureIdleMotion Idle { get; } = new CreatureIdleMotion();

        /// <summary>Гребки лапами и задранный нос в воде. Только косметика.</summary>
        public CreatureSwimPose Swim { get; } = new CreatureSwimPose();

        /// <summary>Косметическое качание головы; гаснет после ошеломления и сбрасывается при смерти.</summary>
        public StaggerHeadMotion HeadStagger { get; } = new StaggerHeadMotion();

        /// <summary>Есть ли у существа пасть: её боевую позу и дыхание ведёт процедурный слой.</summary>
        public bool HasJaw => Rig.BoneOf(CreatureBone.Jaw) != null;

        /// <summary>Взмахи крыльев. <c>null</c> у существа без крыльев.</summary>
        public WingMotion Wings { get; private set; }

        /// <summary>Корпус в полёте. Есть ровно у тех, у кого есть крылья.</summary>
        public FlightAttitude Flight { get; private set; }

        public bool HasWings => Wings != null;

        /// <summary>Падение и низкая поза крылатого при ошеломлении. Только косметика.</summary>
        public FlyingCreatureStaggerPose FlyingStagger { get; } = new FlyingCreatureStaggerPose();

        /// <summary>Сетевой летун раскрывает крылья перед отрывом, пока Grounded ещё не сменился.</summary>
        public bool IsFlightRequested { get; set; }

        /// <summary>Опора на кисти крыльев и восстановление задних лап перед возвращением в полёт.</summary>
        public GroundWingSupportPose GroundWings { get; } = new GroundWingSupportPose();

        /// <summary>Хвост на своей кости. <c>null</c> у существа без хвоста.</summary>
        public TailMotion Tail { get; private set; }

        public bool HasTail => Tail != null;

        public CreatureBody WithModel(GameObjectLease model)
        {
            if (_model != null)
                throw new InvalidOperationException("The creature already owns a model instance.");

            _model = model ?? throw new ArgumentNullException(nameof(model));

            return this;
        }

        public CreatureBody WithTorso(HumanoidTorsoBinding torso)
        {
            _torso = torso;

            return this;
        }

        /// <summary>Обновляет цельный гуманоидный торс после окончательной кадровой позы костей.</summary>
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

        /// <summary>Снимает живое ошеломление целиком до существующего падения на смерти.</summary>
        public void ResetStaggerPose()
        {
            HeadStagger.Reset(Rig);
            FlyingStagger.Reset(Rig);

            if (HasWings)
            {
                GroundWings.RestoreFeet(this);
                Wings.Apply(Rig);
            }
        }

        public void Destroy()
        {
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
