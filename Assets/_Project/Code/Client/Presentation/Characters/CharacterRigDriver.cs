using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using FishNet.Managing;
using Unity.Mathematics;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Правит кости персонажей после того, как аниматор отработал свою фазу: сэмплирует
    /// клип по номеру тика, ставит стопы и кисти в найденные точки мира, двигает таз
    /// и в бою поворачивает голову к взгляду.
    /// </summary>
    /// <remarks>
    /// Сервис, а не <c>MonoBehaviour</c> на префабе: порядок в кадре здесь важен, а порядок
    /// исполнения скриптов Unity не гарантирован. Шагатель обязан идти после аниматора
    /// и до подтяжки торса, и задаётся это явно через <c>Container.BindExecutionOrder</c>.
    ///
    /// <b>Система координат берётся у объекта арматуры, а не у корня префаба.</b> Сглаживание
    /// предсказания двигает графический объект отдельно от корня; считая от корня, стопы
    /// отставали бы от видимого тела ровно на величину сглаживания — то есть постоянно
    /// на ходу.
    ///
    /// <b>Владение костями делится по режиму, а не по частям тела.</b> В локомоции всё правит
    /// процедурный слой. Пока играет клип, верхом тела владеет он, а стопы остаются
    /// процедурными всегда — за проскальзывание отвечает шагатель, и отдавать его клипу
    /// значит вернуть ровно ту проблему, ради которой локомоцию писали кодом.
    ///
    /// <b>Решателя IK здесь нет, но его ограничения — есть.</b> Колена и локтя в кадре нет:
    /// конечности у персонажа плавающие, и кость стопы ставится прямо в нужную точку —
    /// гнуть невидимые бедро и голень незачем. А вот вторая половина работы решателя,
    /// достижимое от сустава множество, нужна обязательно, и сделана она явно:
    /// <c>FootStepper.ConstrainedToJoint</c> держит стопу ниже таза и в пределах длины ноги,
    /// а кисть — на зазоре от торса и в пределах длины руки. Без этих ограничений прямая
    /// постановка эффектора и даёт разъехавшиеся конечности.
    /// </remarks>
    public sealed class CharacterRigDriver : ILateTickable
    {
        private readonly CharacterViewRegistry _characters;
        private readonly IWorld _world;
        private readonly CharacterAnimationSettings _settings;
        private readonly NetworkManager _network;

        public CharacterRigDriver(
            CharacterViewRegistry characters,
            IWorld world,
            CharacterAnimationSettings settings,
            NetworkManager network)
        {
            _characters = characters;
            _world = world;
            _settings = settings;
            _network = network;
        }

        public void LateTick()
        {
            float deltaTime = Time.deltaTime;
            uint tick = _network.TimeManager.LocalTick;
            float alpha = (float)_network.TimeManager.GetTickPercentAsDouble();

            foreach (CharacterView character in _characters.Views)
                Drive(character, tick, alpha, deltaTime);
        }

        private void Drive(CharacterView character, uint tick, float alpha, float deltaTime)
        {
            if (character.IsAlive == false)
                return;

            CharacterRigView rig = character.Rig;
            Transform rigTransform = rig.transform;

            SampleClip(character, tick, alpha);

            // Пропорции снимаются с позы покоя арматуры, а точки мира — мировые: масштаб
            // корня выводится из высоты формы и в эти числа обязан войти.
            CharacterProportions body = CharacterProportions.Of(rig, rigTransform.lossyScale.y, _settings);

            character.Feet.Update(
                rigTransform.position,
                rigTransform.rotation,
                body,
                character.IsGrounded,
                deltaTime,
                _world,
                _settings);

            DriveBody(character, rigTransform, body, tick, deltaTime);

            float3 leftFoot = DodgePose.TrailingFoot(
                character.Feet.LeftFoot,
                character.DodgeYaw,
                character.Body.DodgePoseShare,
                _settings.DodgeFootTrail * body.Scale);
            float3 rightFoot = DodgePose.TrailingFoot(
                character.Feet.RightFoot,
                character.DodgeYaw,
                character.Body.DodgePoseShare,
                _settings.DodgeFootTrail * body.Scale);

            PlaceBone(rig, HumanBodyBones.LeftFoot, leftFoot, character.Feet.LeftYaw, character.Feet.LeftPitch);
            PlaceBone(rig, HumanBodyBones.RightFoot, rightFoot, character.Feet.RightYaw, character.Feet.RightPitch);
        }

        /// <summary>
        /// Ставит аниматор в позу, отвечающую номеру тика, и включает его только на время клипа.
        /// </summary>
        /// <remarks>
        /// <b>Скорость аниматора — ноль, и это первое, что надо проверить, если поза не меняется
        /// или дёргается.</b> С ненулевой скоростью аниматор продолжает крутить время сам,
        /// и на экране получается смесь его времени с нашим.
        ///
        /// Аниматор <b>выключается</b>, когда клип не играет, а не оставляется на нулевом кадре.
        /// Включённый он пишет позу каждый кадр, то есть спорил бы с процедурным слоем за одни
        /// и те же кости — и кто выиграет, решал бы порядок вызовов внутри кадра. Выключен он
        /// и до самого первого клипа: это делает <c>CharacterRigView</c> в <c>Awake</c>, иначе
        /// аниматор успевает записать нулевой кадр раньше первого кадрового прохода.
        ///
        /// Кончился клип — поза возвращается в покой целиком. Клип владеет и позвоночником,
        /// и плечами, которых процедурный слой не касается вовсе, и без возврата персонаж
        /// остаётся стоять в последнем кадре клипа.
        /// </remarks>
        private void SampleClip(CharacterView character, uint tick, float alpha)
        {
            Animator animator = character.Rig.Animator;

            if (animator == null || animator.runtimeAnimatorController == null)
                return;

            ClipPlayback clip = character.Clip;

            clip.Update(tick, alpha);

            if (clip.ConsumeStopped())
                character.Rig.ResetPose();

            if (clip.IsPlaying == false)
            {
                animator.enabled = false;

                return;
            }

            animator.enabled = true;
            animator.speed = 0f;
            animator.Play(_settings.ClipStateName, 0, clip.NormalizedTime);
            animator.Update(0f);

            LimitClipCrouch(character.Rig);
        }

        /// <summary>
        /// Не даёт ни одному клипу опустить таз глубже общего предела приседа.
        /// </summary>
        /// <remarks>
        /// Ограничение накладывается после сэмплирования, поэтому работает одинаково для
        /// любого состояния контроллера. Правится только высота в осях персонажа: движение
        /// таза вперёд и вбок, его поворот и вся остальная поза клипа сохраняются.
        /// </remarks>
        private void LimitClipCrouch(CharacterRigView rig)
        {
            Transform hips = rig.BoneOf(HumanBodyBones.Hips);

            if (hips == null)
                return;

            Transform rigTransform = rig.transform;
            Vector3 sampledLocalPosition = rigTransform.InverseTransformPoint(hips.position);
            float3 limitedLocalPosition = BodyMotion.LimitedAnimationHipsPosition(
                sampledLocalPosition,
                rig.RestHipsPosition,
                _settings.MaxCrouch);

            hips.position = rigTransform.TransformPoint((Vector3)limitedLocalPosition);
        }

        /// <remarks>
        /// Таз двигается <b>до</b> подтяжки торса: он корень цепочки, и грудь с головой едут
        /// за ним сами. Смещение считается от позы покоя, а не от прошлого кадра, — иначе
        /// присед накапливался бы и персонаж уезжал в землю.
        ///
        /// Кисти ставятся в мировые точки, как стопы: конечности плавающие, локтя в кадре нет.
        ///
        /// Голова ставится <b>последней</b>: таз двигает всю цепочку, и поворот,
        /// поставленный до него, тут же был бы перезаписан.
        /// </remarks>
        private void DriveBody(
            CharacterView character,
            Transform rigTransform,
            in CharacterProportions body,
            uint tick,
            float deltaTime)
        {
            CharacterRigView rig = character.Rig;
            float bodyYaw = MovementStep.YawOf(rigTransform.rotation);

            character.Body.Update(
                rigTransform.position,
                rigTransform.rotation,
                character.Look,
                character.IsCombatMode(tick),
                character.IsDodging(tick),
                character.DodgeYaw,
                character.Feet.BodyVelocity,
                character.Feet.GaitPhase,
                character.IsGrounded == false,
                body,
                deltaTime,
                _settings);

            // Считается вторичное движение всегда, а применяется только когда верх наш:
            // фаза походки, наклон и присед обязаны идти и во время клипа, иначе на выходе
            // из него кисти прыгнут к точке, посчитанной от устаревшего состояния.
            if (character.Clip.IsPlaying)
                return;

            PlaceHips(rig, rigTransform, character.Body, bodyYaw);

            PlaceBone(rig, HumanBodyBones.LeftHand, character.Body.LeftHand, bodyYaw, 0f);
            PlaceBone(rig, HumanBodyBones.RightHand, character.Body.RightHand, bodyYaw, 0f);

            TurnHead(rig, bodyYaw + character.Body.HeadYaw, character.Body.HeadPitch);
        }

        /// <summary>Ставит голову на заданный курс и наклон, не трогая её положение.</summary>
        /// <remarks>
        /// Правится только поворот: где голове быть, решает цепочка костей от таза, и второй
        /// хозяин у этой точки означал бы отваливающуюся при приседе голову.
        ///
        /// Наклон и крен корпуса в поворот головы не входят намеренно. Смещения головы
        /// считаются от курса тела; в свободном режиме они плавно возвращаются к нулю.
        /// </remarks>
        private static void TurnHead(CharacterRigView rig, float yaw, float pitch)
        {
            Transform head = rig.BoneOf(HumanBodyBones.Head);

            if (head == null)
                return;

            // Порядок тот же, что у камеры: курс, потом наклон. Обратный порядок увёл бы
            // голову набок, стоит игроку посмотреть вверх и повернуться.
            quaternion orientation = math.mul(quaternion.RotateY(yaw), quaternion.RotateX(pitch));

            head.rotation = math.mul(orientation, rig.RestRotationOf(HumanBodyBones.Head));
        }

        private static void PlaceHips(CharacterRigView rig, Transform rigTransform, BodyMotion body, float bodyYaw)
        {
            Transform hips = rig.BoneOf(HumanBodyBones.Hips);

            if (hips == null)
                return;

            Vector3 restPosition = rigTransform.TransformPoint(rig.RestHipsPosition);
            quaternion orientation = math.mul(
                quaternion.RotateY(bodyYaw),
                math.mul(quaternion.RotateX(body.Lean), quaternion.RotateZ(body.Roll)));

            hips.SetPositionAndRotation(
                restPosition - new Vector3(0f, body.HipDrop, 0f),
                math.mul(orientation, rig.RestRotationOf(HumanBodyBones.Hips)));
        }

        /// <remarks>
        /// Курс стопы приходит от шагателя, а не берётся у корпуса: опорная стопа обязана
        /// сохранять тот курс, с которым встала, — стопы, крутящиеся на земле вместе с телом,
        /// выглядят приклеенными. Доворот к новому курсу происходит в переносе.
        ///
        /// Носок вниз накладывается <b>до</b> позы покоя, то есть в осях персонажа: поворот
        /// вокруг его X опускает «вперёд» вниз. В осях кости то же самое пришлось бы искать
        /// вручную, потому что арматура приезжает из Blender с поворотом на корне.
        /// </remarks>
        private static void PlaceBone(CharacterRigView rig, HumanBodyBones bone, float3 point, float yaw, float pitch)
        {
            Transform boneTransform = rig.BoneOf(bone);

            if (boneTransform == null)
                return;

            quaternion orientation = math.mul(quaternion.RotateY(yaw), quaternion.RotateX(pitch));

            boneTransform.SetPositionAndRotation(point, math.mul(orientation, rig.RestRotationOf(bone)));
        }
    }
}
