using _Project.Code.Client.Presentation.Combat;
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
        /// <summary>
        /// Как наклон и скрутка удара распределяются по позвоночнику и груди.
        /// </summary>
        /// <remarks>
        /// <b>Это доли от полного угла, а не слагаемые.</b> Каждой кости ставится
        /// <b>абсолютный</b> поворот, поэтому вершина цепочки обязана получить единицу:
        /// грудь доворачивается на весь угол, позвоночник — на половину, и между тазом
        /// и грудью получается скрутка, а не излом одной кости.
        ///
        /// Раньше здесь стояли 0.6 и 0.4 — то есть грудь доворачивалась <b>меньше</b>
        /// позвоночника, а меш торса берёт среднее между тазом и верхом груди, и на экране
        /// от заданной скрутки оставалась пятая часть. Отсюда и жалоба «мало импакта
        /// от корпуса».
        /// </remarks>
        private const float SPINE_SHARE = 0.5f;
        private const float CHEST_SHARE = 1f;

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
            uint tick = _network.TimeManager.Tick;
            float alpha = (float)_network.TimeManager.GetTickPercentAsDouble();

            foreach (CharacterView character in _characters.Views)
                Drive(character, tick, alpha, deltaTime);
        }

        private void Drive(CharacterView character, uint tick, float alpha, float deltaTime)
        {
            if (character.IsAlive == false)
                return;

            // Сглаживание идёт до всего остального: на хосте чужого персонажа не двигает
            // между тиками никто, а стопы ставятся по разнице позиций арматуры за кадр.
            character.SmoothRig(tick, alpha);

            if (character.IsHitStopped(Time.unscaledTime))
                return;

            CharacterRigView rig = character.Rig;
            Transform rigTransform = rig.transform;

            SampleClip(character, tick, alpha);

            // Пропорции снимаются с позы покоя арматуры, а точки мира — мировые: масштаб
            // корня выводится из высоты формы и в эти числа обязан войти.
            CharacterProportions body = CharacterProportions.Of(rig, rigTransform.lossyScale.y, _settings);

            bool hasStrike = character.TryGetStrikeSample(tick, alpha, out StrikeSample strike, out float strikeWeight);
            BowSample bow = default(BowSample);
            float bowWeight = 0f;
            bool hasBow = false;

            // Удар и натяжение исключают друг друга: это разное оружие, и обе позы сразу
            // означали бы кисти в двух местах одновременно.
            if (hasStrike == false && character.TryGetBowSample(tick, alpha, out bow, out bowWeight))
            {
                hasBow = true;
                bow = BowMotion.WithAimPitch(bow, character.Look.y, body.Scale);
            }

            // Целясь, персонаж встаёт боком: разворачиваются таз, корпус и стопы, а кисти
            // и голова остаются на линии выстрела. Стопы считаются уже в этой системе,
            // иначе шаг разъедется с корпусом.
            float stanceYaw = math.radians(_settings.Pose.AimStanceDegrees)
                * character.AdvanceAimStance(hasBow, deltaTime);
            Quaternion stanceRotation = rigTransform.rotation * Quaternion.Euler(0f, math.degrees(stanceYaw), 0f);

            character.Feet.Update(
                rigTransform.position,
                stanceRotation,
                body,
                character.IsGrounded,
                deltaTime,
                _world,
                _settings);

            float headPitch = hasStrike
                ? math.radians(strike.HeadPitch) * strikeWeight
                : hasBow ? math.radians(bow.HeadPitch) * bowWeight : 0f;

            DriveBody(character, rigTransform, body, tick, deltaTime, headPitch, stanceYaw);

            // Удар и лук пишут позвоночник абсолютными поворотами. Перед их текущей позой
            // возвращаем процедурную основу: иначе спад веса смешивает финальную позу
            // прошлого кадра с той же финальной позой и спина остаётся скрученной навсегда.
            rig.RestoreTorso(1f - math.saturate(character.Clip.Weight));

            HumanBodyBones posedHand = HumanBodyBones.RightHand;

            if (hasStrike)
                posedHand = PlaceStrike(character, rigTransform, strike, strikeWeight);

            // Пока поза ведёт вторую кисть, она главнее хвата и ножен: жест двумя руками
            // иначе получает одну поднятую руку и одну, прибитую к бедру.
            if (hasStrike && strike.UsesOffHand)
                PlaceOffHand(character, rigTransform, strike, strikeWeight, posedHand);
            else
                PlaceOffHandOnGrip(character);

            // Лук ставится последним: он ведёт обе кисти сразу, и хват второй руки ему
            // не нужен — тянущая кисть держит тетиву, а не оружие.
            if (hasBow)
                PlaceBow(character, rigTransform, bow, bowWeight, stanceYaw);
            else
                character.ResetBowPose();

            float3 leftFoot = DodgePose.TrailingFoot(
                character.Feet.LeftFoot,
                character.DodgeYaw,
                character.Body.DodgePoseShare,
                _settings.Pose.DodgeFootTrail * body.Scale);
            float3 rightFoot = DodgePose.TrailingFoot(
                character.Feet.RightFoot,
                character.DodgeYaw,
                character.Body.DodgePoseShare,
                _settings.Pose.DodgeFootTrail * body.Scale);

            float leftPitch = character.Feet.LeftPitch;
            float rightPitch = character.Feet.RightPitch;

            if (hasStrike)
            {
                DriveFoot(
                    character,
                    rigTransform,
                    body,
                    strike,
                    strikeWeight,
                    ref leftFoot,
                    ref rightFoot,
                    ref leftPitch,
                    ref rightPitch);
            }

            PlaceBone(rig, HumanBodyBones.LeftFoot, leftFoot, character.Feet.LeftYaw, leftPitch);
            PlaceBone(rig, HumanBodyBones.RightFoot, rightFoot, character.Feet.RightYaw, rightPitch);
            ApplyDamageReaction(character, rig, Time.unscaledTime);
        }

        /// <summary>Забирает одну стопу у шагателя на время действия, которое бьёт ногой.</summary>
        /// <remarks>
        /// Стопы принадлежат процедурному слою всегда — кроме этого случая: пинок нельзя
        /// нарисовать ни кистью, ни корпусом, а без ноги он читается как подёргивание,
        /// после которого цель почему-то улетает. Забирается ровно одна стопа: вторая держит
        /// вес, и её по-прежнему ведёт шагатель.
        ///
        /// Смешивание идёт тем же весом, что у кисти, поэтому нога возвращается шагателю
        /// не рывком, а за те же тики, за которые уходит поза удара. Тем же весом приходит
        /// и наклон стопы: точка без поворота — это удар подъёмом, то есть пинок мяча.
        /// </remarks>
        private static void DriveFoot(
            CharacterView character,
            Transform rigTransform,
            in CharacterProportions body,
            in StrikeSample strike,
            float weight,
            ref float3 leftFoot,
            ref float3 rightFoot,
            ref float leftPitch,
            ref float rightPitch)
        {
            if (strike.FootSide == StrikeFootSide.None)
                return;

            // Авторская стопа держится только длиной ноги. «Стопа ниже таза» — правило
            // ходьбы, и на ударе ногой оно обрезает ровно то, ради чего удар рисуют:
            // колено выше таза здесь нормальная фаза, а не ошибка авторинга.
            float3 driven = FootStepper.WithinJointReach(
                rigTransform.TransformPoint((Vector3)strike.Foot),
                character.Feet.Hip,
                body.LegReach);

            // Поворот стопы приезжает вместе с точкой: пинок бьют пяткой и подошвой, а стопа,
            // оставленная шагателю, смотрит носком вниз и читается как удар по мячу.
            float drivenPitch = math.radians(strike.FootPitchDegrees);

            if (strike.FootSide == StrikeFootSide.Left)
            {
                leftFoot = math.lerp(leftFoot, driven, weight);
                leftPitch = math.lerp(leftPitch, drivenPitch, weight);

                return;
            }

            rightFoot = math.lerp(rightFoot, driven, weight);
            rightPitch = math.lerp(rightPitch, drivenPitch, weight);
        }

        /// <summary>Наклоняет верх тела от источника, не прерывая gameplay action.</summary>
        private static void ApplyDamageReaction(CharacterView character, CharacterRigView rig, float now)
        {
            if (character.TryGetDamageReaction(now, out Vector3 direction, out float leanDegrees) == false)
                return;

            Vector3 axis = Vector3.Cross(Vector3.up, direction);

            if (axis.sqrMagnitude <= Mathf.Epsilon)
                axis = Vector3.right;

            Quaternion spineKick = Quaternion.AngleAxis(leanDegrees * SPINE_SHARE, axis.normalized);
            Quaternion chestKick = Quaternion.AngleAxis(leanDegrees * CHEST_SHARE, axis.normalized);
            Transform spine = rig.BoneOf(HumanBodyBones.Spine);
            Transform chest = rig.BoneOf(HumanBodyBones.Chest);

            if (spine != null)
                spine.rotation = spineKick * spine.rotation;

            if (chest != null)
                chest.rotation = chestKick * chest.rotation;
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

            // Запуск идёт здесь же, до пересчёта позиции: реестр персонажей ходит по кадру
            // позже шагателя, и клип, начатый там, опаздывал бы на кадр — на удар длиной
            // в двенадцать тиков это заметная доля замаха.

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
            animator.Play(clip.StateName, 0, clip.NormalizedTime);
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
                _settings.Body.MaxCrouch);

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
            float deltaTime,
            float headPitchOffset,
            float stanceYaw)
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

            // Считается вторичное движение всегда, а применяется по весу клипа: фаза походки,
            // наклон и присед обязаны идти и во время клипа, иначе на выходе из него кисти
            // прыгнут к точке, посчитанной от устаревшего состояния.
            float procedural = 1f - math.saturate(character.Clip.Weight);

            if (procedural <= 0f)
                return;

            PlaceHips(rig, rigTransform, character.Body, bodyYaw + stanceYaw, procedural);

            // Кисть с оружием идёт не туда, куда пустая: двуручный меч держат перед собой,
            // а процедурная стойка про оружие ничего не знает и парковала бы её сбоку.
            bool hasGuard = character.TryGetGuard(out Vector3 guardLocal, out HumanBodyBones holdingBone);
            float3 leftHand = character.Body.LeftHand;
            float3 rightHand = character.Body.RightHand;

            if (hasGuard)
            {
                float3 guard = rigTransform.TransformPoint(guardLocal);

                if (holdingBone == HumanBodyBones.LeftHand)
                    leftHand = guard;
                else
                    rightHand = guard;
            }

            // Кисть с оружием ставится процедурно всегда, даже во время удара: поверх неё
            // ляжет поза удара со своим весом, и на выходе из фиксации кисть возвращается
            // сюда плавно, а не прыжком. При весе единица результат тот же, что и раньше, —
            // поза удара просто перезаписывает кость целиком.
            PlaceBone(rig, HumanBodyBones.LeftHand, leftHand, bodyYaw, 0f, procedural);
            PlaceBone(rig, HumanBodyBones.RightHand, rightHand, bodyYaw, 0f, procedural);

            TurnHead(rig, bodyYaw + character.Body.HeadYaw, character.Body.HeadPitch + headPitchOffset, procedural);
        }

        /// <summary>
        /// Ставит корпус и кисть с оружием по посчитанной позе удара.
        /// </summary>
        /// <remarks>
        /// Кисть ставится точкой, а клинок — направлением, и поворот кости выводится из них:
        /// оружие висит на кисти с постоянным доворотом, и без его учёта заданное направление
        /// клинка не получить.
        ///
        /// Наклон и скрутка кладутся на позвоночник и грудь, а не на таз: таз держит ноги,
        /// и его разворот увёл бы стопы с найденных точек земли.
        /// </remarks>
        private static HumanBodyBones PlaceStrike(
            CharacterView character,
            Transform rigTransform,
            in StrikeSample strike,
            float weight)
        {
            CharacterRigView rig = character.Rig;
            float bodyYaw = MovementStep.YawOf(rigTransform.rotation);

            TurnTorso(rig, HumanBodyBones.Spine, bodyYaw, strike.Lean, strike.Twist, SPINE_SHARE, weight);
            TurnTorso(rig, HumanBodyBones.Chest, bodyYaw, strike.Lean, strike.Twist, CHEST_SHARE, weight);

            HumanBodyBones holdBone = HumanBodyBones.RightHand;
            Quaternion placement = Quaternion.identity;

            // У телесного действия ведущая кисть всегда правая, а свободная — левая, чем бы
            // персонаж ни был вооружён. Иначе с луком в левой руке поза, нарисованная для
            // правой, уезжает в чужую кисть, и руки перекрещиваются.
            bool holdsWeapon = character.IsBodyAction == false
                && character.IsHoldingWeapon
                && character.TryGetHeldPiece(out holdBone, out placement);
            Transform hand = rig.BoneOf(holdBone);

            if (hand == null)
                return holdBone;

            Vector3 position = rigTransform.TransformPoint((Vector3)strike.Hand);

            // Пустая кисть доворачивается по корпусу, а не по направлению клинка. Направление
            // в позе задано всегда — им рисуется оружие, если оно вдруг в руке, — но у телесной
            // способности клинок лежит в ножнах, и кисть, послушная невидимому клинку,
            // проворачивается вокруг себя. Снаружи это и читается как дёрганая анимация.
            Quaternion weapon = holdsWeapon
                ? rigTransform.rotation * (Quaternion)StrikeMotion.WeaponRotation(strike)
                : rigTransform.rotation;
            Quaternion rotation = weapon * Quaternion.Inverse(placement) * rig.RestRotationOf(holdBone);

            if (weight >= 1f)
            {
                hand.SetPositionAndRotation(position, rotation);

                return holdBone;
            }

            hand.SetPositionAndRotation(
                Vector3.Lerp(hand.position, position, weight),
                Quaternion.Slerp(hand.rotation, rotation, weight));

            return holdBone;
        }

        /// <summary>
        /// Ставит корпус и обе кисти по посчитанной позе лука.
        /// </summary>
        /// <remarks>
        /// Кисть с луком ставится так же, как кисть с клинком: точка плюс поворот, выведенный
        /// из направления оружия и его постоянного доворота на кости. После постановки
        /// тянущей кисти её фактическая мировая точка становится общим ноком для обеих
        /// половин тетивы и стрелы — так они не разъезжаются даже на смешивании поз.
        /// </remarks>
        private static void PlaceBow(
            CharacterView character,
            Transform rigTransform,
            in BowSample bow,
            float weight,
            float stanceYaw)
        {
            CharacterRigView rig = character.Rig;
            float bodyYaw = MovementStep.YawOf(rigTransform.rotation) + stanceYaw;

            TurnTorso(rig, HumanBodyBones.Spine, bodyYaw, bow.Lean, bow.Twist, SPINE_SHARE, weight);
            TurnTorso(rig, HumanBodyBones.Chest, bodyYaw, bow.Lean, bow.Twist, CHEST_SHARE, weight);

            if (character.TryGetHeldPiece(out HumanBodyBones holdBone, out Quaternion placement) == false)
                return;

            Transform hand = rig.BoneOf(holdBone);

            if (hand == null)
                return;

            Vector3 position = rigTransform.TransformPoint((Vector3)bow.BowHand);
            Quaternion weapon = rigTransform.rotation * (Quaternion)BowMotion.WeaponRotation(bow);
            Quaternion rotation = weapon * Quaternion.Inverse(placement) * rig.RestRotationOf(holdBone);

            if (weight >= 1f)
                hand.SetPositionAndRotation(position, rotation);
            else
                hand.SetPositionAndRotation(
                    Vector3.Lerp(hand.position, position, weight),
                    Quaternion.Slerp(hand.rotation, rotation, weight));

            HumanBodyBones stringBone = holdBone == HumanBodyBones.LeftHand
                ? HumanBodyBones.RightHand
                : HumanBodyBones.LeftHand;
            float3 localAim = BowMotion.AimDirection(bow);
            Vector3 aimDirection = rigTransform.TransformDirection((Vector3)localAim);
            Vector3 bowUp = rigTransform.TransformDirection((Vector3)bow.BowUp);
            Vector3 nockPosition = rigTransform.TransformPoint((Vector3)BowMotion.ArrowNock(bow));
            Quaternion nockRotation = Quaternion.LookRotation(aimDirection, bowUp)
                * rig.RestRotationOf(stringBone);

            Transform stringHand = rig.BoneOf(stringBone);

            if (stringHand == null)
                return;

            if (weight >= 1f)
                stringHand.SetPositionAndRotation(nockPosition, nockRotation);
            else
                stringHand.SetPositionAndRotation(
                    Vector3.Lerp(stringHand.position, nockPosition, weight),
                    Quaternion.Slerp(stringHand.rotation, nockRotation, weight));

            character.ApplyBowPose(stringHand.position, aimDirection);
        }

        /// <remarks>
        /// Наклон и скрутка делятся между позвоночником и грудью: одна кость даёт излом,
        /// а не поворот корпуса. Доли — числа рисунка, а не физики, поэтому лежат константами
        /// рядом с местом применения.
        /// </remarks>
        private static void TurnTorso(
            CharacterRigView rig,
            HumanBodyBones bone,
            float bodyYaw,
            float leanDegrees,
            float twistDegrees,
            float share,
            float weight)
        {
            Transform target = rig.BoneOf(bone);

            if (target == null)
                return;

            quaternion orientation = math.mul(
                quaternion.RotateY(bodyYaw + math.radians(twistDegrees) * share),
                quaternion.RotateX(math.radians(leanDegrees) * share));

            Quaternion rotation = math.mul(orientation, rig.RestRotationOf(bone));

            // На выходе из удара корпус возвращается к тому, что ему оставила цепочка от таза,
            // а не к нейтральному курсу: наклон и качание корпуса живут именно там.
            target.rotation = weight >= 1f ? rotation : Quaternion.Slerp(target.rotation, rotation, weight);
        }

        /// <summary>Кладёт свободную кисть на рукоять двуручного оружия.</summary>
        /// <summary>Ставит свободную кисть в точку, заданную позой действия.</summary>
        /// <remarks>
        /// Нужно жестам, которые делают обеими руками: клич поднимает два кулака, и одной
        /// поднятой рукой он не читается. Поворот кисти берётся от корпуса — в свободной руке
        /// оружия нет, и доворачивать её нечему.
        /// </remarks>
        private static void PlaceOffHand(
            CharacterView character,
            Transform rigTransform,
            in StrikeSample strike,
            float weight,
            HumanBodyBones posedHand)
        {
            // Свободная кисть — та, которую не заняла сама поза. Спрашивать её у оружия
            // нельзя: у лука точка покоя второй кисти не задана вовсе, и жест оставался
            // однорукой.
            HumanBodyBones bone = posedHand == HumanBodyBones.LeftHand
                ? HumanBodyBones.RightHand
                : HumanBodyBones.LeftHand;

            PlaceBone(
                character.Rig,
                bone,
                rigTransform.TransformPoint((Vector3)strike.OffHand),
                MovementStep.YawOf(rigTransform.rotation),
                0f,
                weight);
        }

        /// <remarks>
        /// Идёт после всех остальных костей: оружие висит на кисти, а значит точка хвата
        /// известна только когда эта кисть уже поставлена — хоть клипом, хоть процедурно.
        ///
        /// Клип вторую кисть не анимирует вовсе, и это сделано нарочно. Кисти у персонажа —
        /// отдельные кубики без локтя; держать их на рукояти ключами в каждом кадре каждого
        /// клипа значит однажды разъехаться и не заметить. Здесь же хват верен по построению.
        /// </remarks>
        private static void PlaceOffHandOnGrip(CharacterView character)
        {
            if (character.IsTwoHandedGrip() == false)
            {
                PlaceOffHandOnRest(character);

                return;
            }

            if (character.TryGetOffHandGrip(out WeaponGrip grip) == false)
                return;

            Transform hand = character.Rig.BoneOf(grip.OffHandBone);

            if (hand == null)
                return;

            hand.SetPositionAndRotation(grip.Position, grip.Rotation * character.Rig.RestRotationOf(grip.OffHandBone));
        }

        /// <summary>
        /// Ставит свободную кисть в её точку покоя: у катаны это ножны.
        /// </summary>
        /// <remarks>
        /// Точка задана в осях персонажа, а не мировой: тело едет и вертится, а кисть обязана
        /// оставаться на ножнах. Поворот кисти при этом не трогается — держится она за ножны
        /// сбоку, и позы покоя для этого достаточно.
        /// </remarks>
        private static void PlaceOffHandOnRest(CharacterView character)
        {
            if (character.TryGetOffHandRest(out Vector3 local, out HumanBodyBones offHandBone) == false)
                return;

            Transform hand = character.Rig.BoneOf(offHandBone);

            if (hand == null)
                return;

            hand.position = character.Rig.transform.TransformPoint(local);
        }

        /// <summary>Ставит голову на заданный курс и наклон, не трогая её положение.</summary>
        /// <remarks>
        /// Правится только поворот: где голове быть, решает цепочка костей от таза, и второй
        /// хозяин у этой точки означал бы отваливающуюся при приседе голову.
        ///
        /// Наклон и крен корпуса в поворот головы не входят намеренно. Смещения головы
        /// считаются от курса тела; в свободном режиме они плавно возвращаются к нулю.
        /// </remarks>
        private static void TurnHead(CharacterRigView rig, float yaw, float pitch, float weight)
        {
            Transform head = rig.BoneOf(HumanBodyBones.Head);

            if (head == null)
                return;

            // Порядок тот же, что у камеры: курс, потом наклон. Обратный порядок увёл бы
            // голову набок, стоит игроку посмотреть вверх и повернуться.
            quaternion orientation = math.mul(quaternion.RotateY(yaw), quaternion.RotateX(pitch));
            Quaternion target = math.mul(orientation, rig.RestRotationOf(HumanBodyBones.Head));

            head.rotation = weight >= 1f ? target : Quaternion.Slerp(head.rotation, target, weight);
        }

        private static void PlaceHips(
            CharacterRigView rig,
            Transform rigTransform,
            BodyMotion body,
            float bodyYaw,
            float weight)
        {
            Transform hips = rig.BoneOf(HumanBodyBones.Hips);

            if (hips == null)
                return;

            Vector3 restPosition = rigTransform.TransformPoint(rig.RestHipsPosition);
            quaternion orientation = math.mul(
                quaternion.RotateY(bodyYaw),
                math.mul(quaternion.RotateX(body.Lean), quaternion.RotateZ(body.Roll)));

            Vector3 targetPosition = restPosition - new Vector3(0f, body.HipDrop, 0f);
            Quaternion targetRotation = math.mul(orientation, rig.RestRotationOf(HumanBodyBones.Hips));

            if (weight >= 1f)
            {
                hips.SetPositionAndRotation(targetPosition, targetRotation);

                return;
            }

            hips.SetPositionAndRotation(
                Vector3.Lerp(hips.position, targetPosition, weight),
                Quaternion.Slerp(hips.rotation, targetRotation, weight));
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
            PlaceBone(rig, bone, point, yaw, pitch, 1f);
        }

        private static void PlaceBone(
            CharacterRigView rig,
            HumanBodyBones bone,
            float3 point,
            float yaw,
            float pitch,
            float weight)
        {
            Transform boneTransform = rig.BoneOf(bone);

            if (boneTransform == null)
                return;

            quaternion orientation = math.mul(quaternion.RotateY(yaw), quaternion.RotateX(pitch));
            Quaternion targetRotation = math.mul(orientation, rig.RestRotationOf(bone));

            if (weight >= 1f)
            {
                boneTransform.SetPositionAndRotation(point, targetRotation);

                return;
            }

            boneTransform.SetPositionAndRotation(
                Vector3.Lerp(boneTransform.position, (Vector3)point, weight),
                Quaternion.Slerp(boneTransform.rotation, targetRotation, weight));
        }
    }
}
