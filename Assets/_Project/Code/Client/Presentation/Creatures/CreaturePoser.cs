using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>
    /// Правит кости существа за кадр: ведёт шагатель и ставит стопы в найденные точки мира.
    /// </summary>
    /// <remarks>
    /// Тот же процедурный слой, что у игрока, без его человеческих надстроек: у существа нет
    /// ни кистей, ни боевых поз, ни взгляда. Колена в кадре нет и здесь — конечности
    /// плавающие, кость стопы ставится прямо в точку, а достижимое множество держит сам
    /// шагатель (<see cref="FootStepper.ConstrainedToJoint"/>).
    ///
    /// <b>Система координат — корень существа.</b> Его двигает водитель, и шагатель считает
    /// скорость тела по смещению этого же объекта: стопы отвечают тому, что видно на экране.
    /// </remarks>
    public static class CreaturePoser
    {
        /// <summary>Какую долю размаха волны берёт изгиб позвоночника.</summary>
        private const float SPINE_WAVE_SHARE = 0.5f;

        /// <summary>За сколько секунд волна корпуса гаснет и возвращается.</summary>
        private const float WAVE_FADE_TIME_CONSTANT = 0.1f;

        public static void Pose(CreatureBody body, bool isGrounded, float deltaTime, IWorld world)
        {
            Transform root = body.Rig.transform;

            body.Feet.Update(
                root.position,
                root.rotation,
                body.Pairs,
                isGrounded,
                deltaTime,
                world,
                body.Species.Animation);

            // Корпус ставится до стоп: кости стоп — дети таза, и сдвинь таз после них,
            // он унёс бы с собой уже поставленные стопы.
            if (body.Feet.PairCount > 1)
            {
                PitchBody(body);
                WaveBody(body, deltaTime);
            }

            for (int leg = 0; leg < body.FootBones.Length; leg++)
            {
                BonePlacement.PlaceInWorld(
                    body.Rig,
                    body.FootBones[leg],
                    body.Feet.FootOf(leg),
                    body.Feet.FootYawOf(leg),
                    body.Feet.FootPitchOf(leg));
            }
        }

        /// <summary>
        /// Ставит таз на задний пояс и наклоняет корпус к переднему.
        /// </summary>
        /// <remarks>
        /// У каждого пояса своя высота опоры, и на уступе передний оказывается выше заднего.
        /// Корпус, оставленный ровным, висел бы над уступом передом в воздухе, а передние
        /// ноги не доставали бы до ступени. Поэтому таз — корень всей иерархии — встаёт
        /// в сустав заднего пояса и поворачивается вокруг поперечной оси так, чтобы
        /// позвоночник смотрел на сустав переднего. Шея, голова, хвост и торс едут за ним
        /// по иерархии сами.
        /// </remarks>
        /// <summary>
        /// Качает корпус волной, если её просит идущая походка.
        /// </summary>
        /// <remarks>
        /// Весь корпус качается вокруг середины между поясами — перед вверх, зад вниз
        /// и обратно, раз за цикл, — а позвоночник гнётся на четверть цикла позже. Из двух
        /// сдвинутых по фазе движений и складывается волна, а не простое кивание.
        /// Стопы после этого ставятся в свои точки мира и от волны не зависят.
        /// </remarks>
        private static void WaveBody(CreatureBody body, float deltaTime)
        {
            float wanted = IsAnyPairHopping(body.Feet) ? 0f : 1f;

            body.WaveWeight = FootStepper.SmoothedScalar(body.WaveWeight, wanted, deltaTime, WAVE_FADE_TIME_CONSTANT);

            float amplitude = body.Species.Gaits[body.Feet.GaitIndex].BodyWaveDegrees * body.WaveWeight;

            // Изгиб кладётся поверх позы покоя позвоночника, а не поверх прошлого кадра:
            // таз ставится заново каждый кадр, а локальный поворот позвоночника живёт между
            // кадрами, и поворот поверх него копился — корпус за пару секунд сгибался на 27°.
            // Сбрасывается и без волны, иначе после быстрой походки изгиб застыл бы.
            body.Rig.RestoreTorso(1f);

            if (amplitude <= 0f)
                return;

            CharacterRigView rig = body.Rig;
            Transform hips = rig.BoneOf(rig.Definition.RootBone);
            Transform spine = rig.BoneOf(CreatureBone.Spine);

            if (hips == null)
                return;

            float cycle = 2f * math.PI * body.Feet.GaitPhase;
            Vector3 right = rig.transform.right;
            Vector3 middle = (Vector3)(body.Feet.HipOf(0) + body.Feet.HipOf(body.Feet.PairCount - 1)) * 0.5f;
            Quaternion rock = Quaternion.AngleAxis(-amplitude * math.sin(cycle), right);

            hips.SetPositionAndRotation(middle + rock * (hips.position - middle), rock * hips.rotation);

            if (spine != null)
                spine.rotation = Quaternion.AngleAxis(amplitude * SPINE_WAVE_SHARE * math.sin(cycle - 0.5f * math.PI), right) * spine.rotation;
        }

        private static bool IsAnyPairHopping(FootPlacement feet)
        {
            for (int pair = 0; pair < feet.PairCount; pair++)
            {
                if (feet.IsPairHopping(pair))
                    return true;
            }

            return false;
        }

        private static void PitchBody(CreatureBody body)
        {
            CharacterRigView rig = body.Rig;
            Transform root = rig.transform;
            CreatureBone rootBone = rig.Definition.RootBone;
            Transform hips = rig.BoneOf(rootBone);

            if (hips == null)
                return;

            float3 front = body.Feet.HipOf(0);
            float3 rear = body.Feet.HipOf(body.Feet.PairCount - 1);
            Vector3 local = Quaternion.Inverse(root.rotation) * (Vector3)(front - rear);
            float pitchDegrees = math.degrees(math.atan2(local.y, local.z));
            Quaternion pitched = root.rotation * Quaternion.AngleAxis(-pitchDegrees, Vector3.right);
            Vector3 hipsFromRear = rig.RestPositionOf(rootBone) - body.RearJointRest;

            hips.SetPositionAndRotation((Vector3)rear + pitched * hipsFromRear, pitched * rig.RestRotationOf(rootBone));
        }
    }
}
