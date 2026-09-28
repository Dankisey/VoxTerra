using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Кладёт на арматуру позу боевого действия: корпус, кисть с оружием, вторую кисть, лук с тетивой.</summary>
    /// <remarks>
    /// Наклон и скрутка ложатся на позвоночник и грудь абсолютными поворотами, а не на таз: таз держит ноги,
    /// и его разворот увёл бы стопы с земли. Поворот кисти выводится из направления оружия и его
    /// постоянного доворота на кости — без доворота заданное направление клинка не получить.
    /// </remarks>
    public static class ActionPosePlacer
    {
        /// <summary>Доля угла на позвоночнике. Грудь — вершина цепочки и получает весь угол.</summary>
        /// <remarks>С долями 0.6 и 0.4 меш торса, берущий среднее, показывал пятую часть скрутки.</remarks>
        public const float SPINE_SHARE = 0.5f;

        public const float CHEST_SHARE = 1f;

        private const float NO_PITCH = 0f;

        /// <summary>Ставит корпус и ведущую кисть по позе удара. Возвращает кость кисти, которую заняла поза.</summary>
        public static CreatureBone PlaceStrike(CharacterView character, Transform rigTransform, in StrikeSample strike, float weight)
        {
            CharacterRigView rig = character.Rig;
            float bodyYaw = MovementStep.YawOf(rigTransform.rotation);

            TurnTorso(rig, bodyYaw, strike.Lean, strike.Twist, weight);

            CreatureBone holdBone = CreatureBone.RightHand;
            Quaternion placement = Quaternion.identity;

            // У телесного действия ведущая кисть правая, чем бы персонаж ни был вооружён: иначе поза,
            // нарисованная для правой, с луком в левой уезжала в чужую кисть.
            bool holdsWeapon = character.IsBodyAction == false
                && character.IsHoldingWeapon
                && character.TryGetHeldPiece(out holdBone, out placement);
            Transform hand = rig.BoneOf(holdBone);

            if (hand == null)
                return holdBone;

            Vector3 position = rigTransform.TransformPoint((Vector3)strike.Hand);

            // Пустая кисть доворачивается по корпусу: послушная невидимому клинку, она проворачивалась вокруг себя.
            Quaternion weapon = holdsWeapon
                ? rigTransform.rotation * (Quaternion)StrikeMotion.WeaponRotation(strike)
                : rigTransform.rotation;
            Quaternion rotation = weapon * Quaternion.Inverse(placement) * rig.RestRotationOf(holdBone);

            BoneBlender.MoveTowards(hand, position, rotation, weight);

            return holdBone;
        }

        /// <summary>Ставит свободную кисть в точку позы — жест двумя руками, как клич. Поворот от корпуса.</summary>
        public static void PlaceOffHand(CharacterView character, Transform rigTransform, in StrikeSample strike, float weight, CreatureBone posedHand)
        {
            // Свободная — та, что не занята позой: у лука точки покоя второй кисти нет вовсе.
            CreatureBone offHand = OppositeHandOf(posedHand);
            float3 point = rigTransform.TransformPoint((Vector3)strike.OffHand);
            float bodyYaw = MovementStep.YawOf(rigTransform.rotation);

            BoneBlender.PlaceTowards(character.Rig, offHand, point, bodyYaw, NO_PITCH, weight);
        }

        /// <summary>Кладёт свободную кисть на рукоять двуручного оружия, а если хват одноручный — на её точку покоя.</summary>
        /// <remarks>Идёт после остальных костей: точка хвата известна, только когда кисть с оружием уже стоит.</remarks>
        public static void PlaceOffHandOnGrip(CharacterView character)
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

        /// <summary>Ставит корпус и обе кисти по позе лука; фактическая точка тянущей кисти становится ноком тетивы и стрелы.</summary>
        public static void PlaceBow(CharacterView character, Transform rigTransform, in BowSample bow, float weight, float stanceYaw)
        {
            CharacterRigView rig = character.Rig;
            float bodyYaw = MovementStep.YawOf(rigTransform.rotation) + stanceYaw;

            TurnTorso(rig, bodyYaw, bow.Lean, bow.Twist, weight);

            if (character.TryGetHeldPiece(out CreatureBone holdBone, out Quaternion placement) == false)
                return;

            Transform hand = rig.BoneOf(holdBone);

            if (hand == null)
                return;

            Vector3 position = rigTransform.TransformPoint((Vector3)bow.BowHand);
            Quaternion weapon = rigTransform.rotation * (Quaternion)BowMotion.WeaponRotation(bow);
            Quaternion rotation = weapon * Quaternion.Inverse(placement) * rig.RestRotationOf(holdBone);

            BoneBlender.MoveTowards(hand, position, rotation, weight);
            PlaceStringHand(character, rigTransform, bow, weight, OppositeHandOf(holdBone));
        }

        private static void PlaceStringHand(CharacterView character, Transform rigTransform, in BowSample bow, float weight, CreatureBone stringBone)
        {
            CharacterRigView rig = character.Rig;
            float3 localAim = BowMotion.AimDirection(bow);
            Vector3 aimDirection = rigTransform.TransformDirection((Vector3)localAim);
            Vector3 bowUp = rigTransform.TransformDirection((Vector3)bow.BowUp);
            Vector3 nockPosition = rigTransform.TransformPoint((Vector3)BowMotion.ArrowNock(bow));
            Quaternion nockRotation = Quaternion.LookRotation(aimDirection, bowUp) * rig.RestRotationOf(stringBone);
            Transform stringHand = rig.BoneOf(stringBone);

            if (stringHand == null)
                return;

            BoneBlender.MoveTowards(stringHand, nockPosition, nockRotation, weight);
            character.ApplyBowPose(stringHand.position, aimDirection);
        }

        /// <remarks>Точка в осях персонажа: тело едет и вертится, а кисть обязана оставаться на ножнах.</remarks>
        private static void PlaceOffHandOnRest(CharacterView character)
        {
            if (character.TryGetOffHandRest(out Vector3 local, out CreatureBone offHandBone) == false)
                return;

            Transform hand = character.Rig.BoneOf(offHandBone);

            if (hand == null)
                return;

            hand.position = character.Rig.transform.TransformPoint(local);
        }

        private static void TurnTorso(CharacterRigView rig, float bodyYaw, float leanDegrees, float twistDegrees, float weight)
        {
            TurnTorsoBone(rig, CreatureBone.Spine, bodyYaw, leanDegrees, twistDegrees, SPINE_SHARE, weight);
            TurnTorsoBone(rig, CreatureBone.Chest, bodyYaw, leanDegrees, twistDegrees, CHEST_SHARE, weight);
        }

        /// <remarks>На выходе из позы корпус возвращается к тому, что ему оставила цепочка от таза: там живут наклон и качание.</remarks>
        private static void TurnTorsoBone(
            CharacterRigView rig,
            CreatureBone bone,
            float bodyYaw,
            float leanDegrees,
            float twistDegrees,
            float share,
            float weight
        )
        {
            Transform target = rig.BoneOf(bone);

            if (target == null)
                return;

            quaternion orientation = math.mul(
                quaternion.RotateY(bodyYaw + math.radians(twistDegrees) * share),
                quaternion.RotateX(math.radians(leanDegrees) * share)
            );
            Quaternion rotation = math.mul(orientation, rig.RestRotationOf(bone));

            BoneBlender.TurnTowards(target, rotation, weight);
        }

        private static CreatureBone OppositeHandOf(CreatureBone hand)
        {
            return hand == CreatureBone.LeftHand ? CreatureBone.RightHand : CreatureBone.LeftHand;
        }
    }
}
