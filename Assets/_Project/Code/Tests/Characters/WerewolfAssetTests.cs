using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    /// <summary>
    /// Волколак на настоящих ассетах: нижняя челюсть и хвост — свои кости и свои части, укус открывает
    /// и захлопывает пасть, не загоняет голову в торс и достаёт мордой ровно до сектора укуса.
    /// </summary>
    /// <remarks>
    /// Ноги волколака проверяет <see cref="WerewolfLegsAssetTests"/>. Здесь — голова, хвост и поза укуса.
    /// Поза берётся тем же путём, что в игре, — через каталог отображения действий по номеру боевого
    /// действия, — и ставится на собранное тело.
    /// </remarks>
    [TestFixture]
    public sealed class WerewolfAssetTests
    {
        private const string RIG_MODEL_PATH = "Assets/_Project/Art/Rigs/WerewolfRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/WerewolfRig.asset";
        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Werewolf/Werewolf.asset";
        private const string COMBAT_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PRESENTATION_CATALOG_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string BITE_PATH = "Assets/_Project/Settings/Combat/Actions/WolfBite.asset";
        private const string HEAD_PART = "Head";
        private const string JAW_PART = "Lower jaw";
        private const string TORSO_PART = "Torso";

        private const float FRAME = 1f / 60f;
        private const int SETTLE_FRAMES = 4;
        private const float POSITION_TOLERANCE = 0.0001f;
        private const float ANGLE_TOLERANCE = 0.5f;
        private const uint PHASE_START_TICK = 100u;
        private const float PROGRESS_STEP = 0.1f;

        /// <summary>Пасть на конце замаха раскрыта не меньше чем на столько — иначе укус не читается.</summary>
        private const float MIN_OPEN_JAW_DEGREES = 20f;

        /// <summary>
        /// Насколько сектор укуса может накрывать больше, чем видно: правило телесных способностей
        /// из <c>.claude/rules/combat.md</c> — цель засчитывается своим объёмом, а не точкой.
        /// </summary>
        private const float MAX_SECTOR_OVER_REACH = 1.4f;

        private static readonly CombatActionPhase[] BitePhases =
        {
            CombatActionPhase.Windup,
            CombatActionPhase.Active,
            CombatActionPhase.Recovery,
            CombatActionPhase.Finish
        };

        private readonly List<GameObject> _created = new List<GameObject>();

        private MovementTestWorld _world;
        private CreatureSpecies _species;
        private GameObjectFactory _objects;
        private CombatActionDefinition _bite;
        private MobAttackPoser _poser;

        [SetUp]
        public void SetUp()
        {
            _objects = new GameObjectFactory(new PreloadedTestAssetsLoader());
            _world = new MovementTestWorld();
            _species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);
            _bite = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(BITE_PATH);

            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_CATALOG_PATH);
            ActionPresentationCatalog presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_CATALOG_PATH);

            Assert.IsNotNull(_species, SPECIES_PATH);
            Assert.IsNotNull(_bite, BITE_PATH);
            Assert.IsNotNull(combat, COMBAT_CATALOG_PATH);
            Assert.IsNotNull(presentation, PRESENTATION_CATALOG_PATH);

            _poser = new MobAttackPoser(combat, presentation, null, new MobAttackPoseSettings());
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = 0; index < _created.Count; index++)
                Object.DestroyImmediate(_created[index]);

            _created.Clear();
            _objects.Dispose();
            _world.Dispose();
        }

        /// <remarks>Шарнир — ребёнок головы, иначе открытая пасть не пошла бы за головой в броске.</remarks>
        [Test]
        public void Rig_HangsTheJawFromTheHeadAtTheHinge()
        {
            CreatureRigDefinition rig = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RIG_MODEL_PATH));

            _created.Add(model);

            Transform[] bones = CreatureRigBinder.Bind(model.transform, rig);
            Transform head = CreatureRigBinder.BoneOf(bones, CreatureBone.Head);
            Transform jaw = CreatureRigBinder.BoneOf(bones, CreatureBone.Jaw);

            Assert.IsNotNull(head, "нет кости головы");
            Assert.IsNotNull(jaw, "нет кости челюсти");
            Assert.AreSame(head, jaw.parent, "челюсть не ребёнок головы");

            Vector3 headJoint = model.transform.InverseTransformPoint(head.position);
            Vector3 hinge = model.transform.InverseTransformPoint(jaw.position);

            Assert.AreEqual(WerewolfRigConstants.HEAD_JOINT_FORWARD, headJoint.z, POSITION_TOLERANCE, "затылок вперёд");
            Assert.AreEqual(WerewolfRigConstants.HEAD_JOINT_HEIGHT, headJoint.y, POSITION_TOLERANCE, "затылок ввысь");
            Assert.AreEqual(WerewolfRigConstants.JAW_HINGE_FORWARD, hinge.z, POSITION_TOLERANCE, "шарнир вперёд");
            Assert.AreEqual(WerewolfRigConstants.JAW_HINGE_HEIGHT, hinge.y, POSITION_TOLERANCE, "шарнир ввысь");
            Assert.AreEqual(0f, hinge.x, POSITION_TOLERANCE, "шарнир не на средней линии");
        }

        /// <remarks>
        /// Верх челюсти лежит ровно на высоте шарнира и начинается от него: тогда закрытая пасть
        /// смыкается с верхней частью морды без щели. Ловит разъехавшуюся точку крепления —
        /// её ставит команда контента по таблице генератора.
        /// </remarks>
        [Test]
        public void Species_HasTheLowerJawAsItsOwnPartAtTheHinge()
        {
            Mesh jaw = PartMeshOn(CreatureBone.Jaw);
            Mesh head = PartMeshOn(CreatureBone.Head);

            Assert.IsNotNull(jaw, "у вида нет части на кости челюсти");
            Assert.IsNotNull(head, "у вида нет части на кости головы");
            Assert.AreNotSame(head, jaw, "голова и челюсть — один меш");
            Assert.AreEqual(0f, jaw.bounds.max.y, POSITION_TOLERANCE, "верх челюсти не на шарнире");
            Assert.AreEqual(0f, jaw.bounds.min.z, POSITION_TOLERANCE, "челюсть начинается не от шарнира");
            Assert.AreEqual(0f, jaw.bounds.center.x, POSITION_TOLERANCE, "челюсть не на средней линии");
        }

        /// <remarks>
        /// Хвост — своя кость от таза с корнем на заднем краю крупа, и часть висит ровно в её начале:
        /// поворачивая кость, процедурный слой качает хвост, а торс остаётся на месте.
        /// </remarks>
        [Test]
        public void Rig_HangsTheTailFromTheHipsAtTheCroup()
        {
            CreatureRigDefinition rig = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RIG_MODEL_PATH));

            _created.Add(model);

            Transform[] bones = CreatureRigBinder.Bind(model.transform, rig);
            Transform hips = CreatureRigBinder.BoneOf(bones, CreatureBone.Hips);
            Transform tail = CreatureRigBinder.BoneOf(bones, CreatureBone.Tail);

            Assert.IsNotNull(tail, "нет кости хвоста");
            Assert.AreSame(hips, tail.parent, "хвост не ребёнок таза");
            Assert.AreSame(_species.Rig, rig, "у вида другое описание арматуры");
            Assert.IsNotNull(PartMeshOn(CreatureBone.Tail), "у вида нет части на кости хвоста");

            Vector3 root = model.transform.InverseTransformPoint(tail.position);

            Assert.AreEqual(-WerewolfRigConstants.TAIL_ROOT_BACK, root.z, POSITION_TOLERANCE, "корень хвоста назад");
            Assert.AreEqual(WerewolfRigConstants.TAIL_ROOT_HEIGHT, root.y, POSITION_TOLERANCE, "корень хвоста ввысь");
            Assert.AreEqual(0f, root.x, POSITION_TOLERANCE, "корень хвоста не на средней линии");
        }

        /// <remarks>
        /// Стоя хвост спокойно покачивается в пределах idle-настройки; на бегу поднимается на угол из настроек вида плюс-минус
        /// покачивание в такт шагу. Проверяется поворот кости хвоста относительно таза — так в него не
        /// попадает ни наклон корпуса, ни волна галопа.
        /// </remarks>
        [Test]
        public void Tail_RelaxesWhileStandingAndLiftsOnTheRun()
        {
            const int STAND_FRAMES = 60;
            const int RUN_FRAMES = 240;

            TailAnimationSettings tail = _species.Tail;
            CreatureBody body = Assemble();
            Transform networkRoot = body.Root.transform.parent;

            for (int frame = 0; frame < STAND_FRAMES; frame++)
                CreaturePoser.Pose(body, true, FRAME, _world);

            float standingLift = TailTurnDegreesOf(body);

            for (int frame = 0; frame < RUN_FRAMES; frame++)
            {
                networkRoot.position += Vector3.forward * (tail.FullLiftSpeed * FRAME);
                CreaturePoser.Pose(body, true, FRAME, _world);
            }

            float runningLift = TailTurnDegreesOf(body);
            float runningSlack = tail.StrideBobDegrees + ANGLE_TOLERANCE;

            Assert.LessOrEqual(standingLift, _species.Idle.TailYawDegrees + ANGLE_TOLERANCE, "стоящий волк качает хвост сильнее idle-настройки");
            Assert.AreEqual(tail.RunLiftDegrees, runningLift, runningSlack, "бегущий волк держит хвост не на том подъёме");
        }

        [Test]
        public void Bite_StartsAndEndsInTheStance()
        {
            Assert.IsTrue(PoseAt(CombatActionPhase.Windup, 0f).IsStance, "замах начинается не со стойки");
            Assert.IsTrue(PoseAt(CombatActionPhase.Finish, 1f).IsStance, "фиксация кончается не стойкой");
            Assert.IsTrue(PoseAt(CombatActionPhase.Stagger, 0.5f).IsStance, "прерывание рисуется позой укуса");
        }

        [Test]
        public void Bite_OpensTheMouthByTheEndOfTheWindup()
        {
            CreatureBody body = Assemble();

            Hold(body, PoseAt(CombatActionPhase.Windup, 1f));

            Assert.GreaterOrEqual(JawOpenDegreesOf(body), MIN_OPEN_JAW_DEGREES);
        }

        /// <remarks>Урон ложится в начале активной фазы, а к её концу пасть уже захлопнута — это и есть укус.</remarks>
        [Test]
        public void Bite_ShutsTheMouthInTheActivePhase()
        {
            CreatureBody body = Assemble();

            Hold(body, PoseAt(CombatActionPhase.Active, 1f));

            Assert.LessOrEqual(JawOpenDegreesOf(body), _species.JawBreathDegrees + ANGLE_TOLERANCE);
        }

        /// <remarks>В покое пасть закрыта: дышит, но не дальше, чем позволяет дыхание вида.</remarks>
        [Test]
        public void Rest_KeepsTheMouthShut()
        {
            const int FRAMES = 240;

            CreatureBody body = Assemble();

            for (int frame = 0; frame < FRAMES; frame++)
            {
                CreaturePoser.Pose(body, true, FRAME, _world);

                Assert.LessOrEqual(JawOpenDegreesOf(body), _species.JawBreathDegrees + ANGLE_TOLERANCE, "кадр " + frame);
            }
        }

        /// <remarks>
        /// Голова на замахе отводится назад и вниз, но не внутрь корпуса: середина головы во всех
        /// позах укуса лежит вне торса. Проверяется в осях самого торса — у наклонённой части
        /// мировой габарит больше её самой.
        /// </remarks>
        [Test]
        public void Bite_KeepsTheHeadOutOfTheTorso()
        {
            CreatureBody body = Assemble();
            MeshFilter head = PartObject(body, HEAD_PART);
            MeshFilter torso = PartObject(body, TORSO_PART);

            ForEveryBitePose(body, (phase, progress) =>
            {
                Vector3 headCenter = head.transform.TransformPoint(head.sharedMesh.bounds.center);
                Vector3 headInTorso = torso.transform.InverseTransformPoint(headCenter);

                Assert.IsFalse(torso.sharedMesh.bounds.Contains(headInTorso), phase + " " + progress.ToString("F1") + ": голова внутри торса");
            });
        }

        /// <remarks>
        /// Морда не дотягивается дальше сектора укуса — иначе пасть смыкалась бы на цели, которой
        /// урон не достался, — и к концу броска доходит хотя бы до той доли сектора, которую
        /// правило телесных способностей разрешает накрывать сверх видимого.
        /// </remarks>
        [Test]
        public void Bite_SnoutReachMatchesTheJawsSector()
        {
            CreatureBody body = Assemble();
            float sectorReach = SectorReachOf(_bite);
            Transform networkRoot = body.Root.transform.parent;
            float farthest = 0f;

            ForEveryBitePose(body, (phase, progress) => farthest = math.max(farthest, SnoutReachOf(body, networkRoot)));

            Hold(body, PoseAt(CombatActionPhase.Active, 1f));

            float reachAtTheBite = SnoutReachOf(body, networkRoot);

            Assert.LessOrEqual(farthest, sectorReach + POSITION_TOLERANCE, "морда дальше сектора укуса");
            Assert.GreaterOrEqual(reachAtTheBite * MAX_SECTOR_OVER_REACH, sectorReach, "сектор накрывает больше чем на 40% сверх морды: " + reachAtTheBite.ToString("F2") + " м");
        }

        private CreatureActionPose PoseAt(CombatActionPhase phase, float progress)
        {
            int phaseTicks = math.max(ActionMotionFinder.PhaseTicksOf(_bite, phase), 1);
            float elapsed = progress * phaseTicks;
            uint wholeTicks = (uint)math.floor(elapsed);
            float alpha = elapsed - wholeTicks;

            return _poser.WantedPoseOf(CombatDefinition.IdOf(_bite), phase, PHASE_START_TICK, PHASE_START_TICK + wholeTicks, alpha);
        }

        private void ForEveryBitePose(CreatureBody body, System.Action<CombatActionPhase, float> check)
        {
            foreach (CombatActionPhase phase in BitePhases)
            {
                for (float progress = 0f; progress <= 1f + POSITION_TOLERANCE; progress += PROGRESS_STEP)
                {
                    Hold(body, PoseAt(phase, progress));
                    check(phase, progress);
                }
            }
        }

        /// <summary>Ставит позу так же, как в игре: выпад сдвигает тело под сетевым корнем, кости ставит позер.</summary>
        private void Hold(CreatureBody body, CreatureActionPose pose)
        {
            body.IsPerformingAction = true;
            body.ActionPose = pose;
            body.Root.transform.localPosition = Vector3.forward * pose.BodyForward;

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
                CreaturePoser.Pose(body, true, FRAME, _world);
        }

        /// <summary>Тело под сетевым корнем, как его собирает отображение мобов.</summary>
        private CreatureBody Assemble()
        {
            Vector3 feet = new Vector3(0f, MovementTestWorld.GROUND_HEIGHT, 0f);
            GameObject networkRoot = new GameObject("Network root");
            CreatureBody body = new CreatureAssembler(null, _objects).Assemble(_species, feet, Quaternion.identity);

            _created.Add(networkRoot);
            networkRoot.transform.position = feet;
            body.Root.transform.SetParent(networkRoot.transform, false);
            body.Root.transform.localPosition = Vector3.zero;
            CreaturePoser.Pose(body, true, FRAME, _world);

            return body;
        }

        private Mesh PartMeshOn(CreatureBone bone)
        {
            foreach (CreaturePart part in _species.Parts)
            {
                bool isMain = part.Bone == bone && part.Tint == Color.white;

                if (isMain)
                    return part.Mesh;
            }

            return null;
        }

        private static MeshFilter PartObject(CreatureBody body, string partName)
        {
            foreach (MeshFilter part in body.Root.GetComponentsInChildren<MeshFilter>())
            {
                if (part.name == partName)
                    return part;
            }

            Assert.Fail("нет части " + partName);

            return null;
        }

        /// <summary>Самая дальняя вперёд точка головы и челюсти от сетевого корня — от него и меряет сектор сервер.</summary>
        private static float SnoutReachOf(CreatureBody body, Transform networkRoot)
        {
            float farthest = float.MinValue;

            foreach (string partName in new[] { HEAD_PART, JAW_PART })
            {
                MeshFilter part = PartObject(body, partName);

                foreach (Vector3 vertex in part.sharedMesh.vertices)
                {
                    Vector3 offset = part.transform.TransformPoint(vertex) - networkRoot.position;

                    farthest = math.max(farthest, Vector3.Dot(offset, networkRoot.forward));
                }
            }

            return farthest;
        }

        /// <summary>Поворот кости хвоста относительно таза, считая от позы покоя.</summary>
        private static float TailTurnDegreesOf(CreatureBody body)
        {
            CreatureRigView rig = body.Rig;
            Quaternion tailOnHips = Quaternion.Inverse(rig.BoneOf(CreatureBone.Hips).rotation) * rig.BoneOf(CreatureBone.Tail).rotation;
            Quaternion tailOnHipsAtRest = Quaternion.Inverse(rig.RestRotationOf(CreatureBone.Hips)) * rig.RestRotationOf(CreatureBone.Tail);

            return Quaternion.Angle(tailOnHips, tailOnHipsAtRest);
        }

        /// <summary>Угол нижней челюсти относительно головы, считая от позы покоя.</summary>
        private static float JawOpenDegreesOf(CreatureBody body)
        {
            CreatureRigView rig = body.Rig;
            Quaternion jawOnHead = Quaternion.Inverse(rig.BoneOf(CreatureBone.Head).rotation) * rig.BoneOf(CreatureBone.Jaw).rotation;
            Quaternion jawOnHeadAtRest = Quaternion.Inverse(rig.RestRotationOf(CreatureBone.Head)) * rig.RestRotationOf(CreatureBone.Jaw);

            return Quaternion.Angle(jawOnHead, jawOnHeadAtRest);
        }

        private static float SectorReachOf(CombatActionDefinition bite)
        {
            foreach (ActionInstructionData instruction in bite.Instructions)
            {
                if (instruction.Targeting is TargetsInVolumeCombatTargetingData volume)
                    return volume.Volume.Radius;
            }

            Assert.Fail("у укуса нет объёма целей");

            return 0f;
        }
    }
}
