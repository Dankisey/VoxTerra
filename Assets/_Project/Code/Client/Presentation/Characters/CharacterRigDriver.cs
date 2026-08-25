using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Правит кости персонажей после того, как аниматор отработал свою фазу: ставит стопы
    /// в найденные точки мира.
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
    /// <b>Решателя IK здесь нет и не будет.</b> Колена и локтя в кадре нет: конечности
    /// плавающие, и кость стопы ставится прямо в нужную точку. Решатель согнул бы невидимые
    /// кости, а видимый результат был бы тот же.
    /// </remarks>
    public sealed class CharacterRigDriver : ILateTickable
    {
        private readonly CharacterViewRegistry _characters;
        private readonly IWorld _world;
        private readonly CharacterAnimationSettings _settings;

        public CharacterRigDriver(CharacterViewRegistry characters, IWorld world, CharacterAnimationSettings settings)
        {
            _characters = characters;
            _world = world;
            _settings = settings;
        }

        public void LateTick()
        {
            float deltaTime = Time.deltaTime;

            foreach (CharacterView character in _characters.Views)
                Drive(character, deltaTime);
        }

        private void Drive(CharacterView character, float deltaTime)
        {
            if (character.IsAlive == false)
                return;

            CharacterRigView rig = character.Rig;
            Transform rigTransform = rig.transform;

            // Высота щиколотки снята с позы покоя в осях арматуры, а точки мира — мировые:
            // масштаб корня выводится из высоты формы и в это число обязан войти.
            float ankleHeight = rig.AnkleHeight * rigTransform.lossyScale.y;

            character.Feet.Update(
                rigTransform.position,
                rigTransform.rotation,
                ankleHeight,
                deltaTime,
                _world,
                _settings);

            PlaceBone(rig, HumanBodyBones.LeftFoot, character.Feet.LeftFoot, character.Feet.LeftYaw, character.Feet.LeftPitch);
            PlaceBone(rig, HumanBodyBones.RightFoot, character.Feet.RightFoot, character.Feet.RightYaw, character.Feet.RightPitch);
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
