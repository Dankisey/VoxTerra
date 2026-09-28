using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Раскладывает ноги арматуры по поясам шагателя: где стоит пояс и какие у его ног размеры.</summary>
    /// <remarks>
    /// Всё снимается с позы покоя, а не задаётся числами: число разъехалось бы со скриптом сборки
    /// при первой правке пропорций. Ноги идут парами «левая, правая» в порядке конечностей арматуры —
    /// это стережёт <see cref="CreatureRigValidator"/>. Высоты берутся у левой ноги: арматура симметрична.
    /// </remarks>
    public static class CreatureLegLayout
    {
        private const int LEGS_PER_PAIR = 2;
        private const float HALF = 0.5f;

        /// <summary>Пояса ног и кости стоп по порядку ног.</summary>
        /// <remarks>
        /// Тело делится между поясами пополам между их суставами: передний несёт всё до кончика морды,
        /// задний — всё до конца торса.
        /// </remarks>
        public static LegPairLayout[] PairsOf(
            CharacterRigView rig,
            float scale,
            CharacterAnimationSettings settings,
            float bodyFront,
            float bodyBack,
            float bodyHalfWidth,
            out CreatureBone[] feet
        )
        {
            List<CreatureLimb> legs = LegsOf(rig.Definition);
            LegPairLayout[] pairs = new LegPairLayout[legs.Count / LEGS_PER_PAIR];

            feet = new CreatureBone[legs.Count];

            for (int leg = 0; leg < legs.Count; leg++)
                feet[leg] = legs[leg].Tip;

            for (int pair = 0; pair < pairs.Length; pair++)
                pairs[pair] = MeasurePair(rig, legs, pair, scale, settings);

            for (int pair = 0; pair < pairs.Length; pair++)
                pairs[pair] = WithGroundSpan(pairs, pair, scale, bodyFront, bodyBack, bodyHalfWidth);

            return pairs;
        }

        /// <summary>Сустав пояса в позе покоя, в осях корня: середина между суставами пары.</summary>
        public static Vector3 JointRestOf(CharacterRigView rig, int pair)
        {
            List<CreatureLimb> legs = LegsOf(rig.Definition);
            Vector3 left = rig.RestPositionOf(legs[LeftLegOf(pair)].Root);
            Vector3 right = rig.RestPositionOf(legs[LeftLegOf(pair) + 1].Root);

            return (left + right) * HALF;
        }

        public static List<CreatureLimb> LegsOf(CreatureRigDefinition rig)
        {
            List<CreatureLimb> legs = new List<CreatureLimb>();

            foreach (CreatureLimb limb in rig.Limbs)
            {
                if (limb.Kind == CreatureLimbKind.Leg)
                    legs.Add(limb);
            }

            return legs;
        }

        private static LegPairLayout MeasurePair(
            CharacterRigView rig,
            List<CreatureLimb> legs,
            int pair,
            float scale,
            CharacterAnimationSettings settings
        )
        {
            CreatureLimb left = legs[LeftLegOf(pair)];
            Vector3 joint = JointRestOf(rig, pair);
            float ankleHeight = rig.RestPositionOf(left.Tip).y * scale;
            CharacterProportions body = CharacterProportions.ForLegs(scale, ankleHeight, joint.y * scale, settings);

            return new LegPairLayout(joint.z * scale, body);
        }

        private static LegPairLayout WithGroundSpan(
            LegPairLayout[] pairs,
            int pair,
            float scale,
            float bodyFront,
            float bodyBack,
            float bodyHalfWidth
        )
        {
            bool isFront = pair == 0;
            bool isRear = pair == pairs.Length - 1;
            float groundTo = isFront
                ? bodyFront * scale
                : (pairs[pair - 1].ForwardOffset + pairs[pair].ForwardOffset) * HALF;
            float groundFrom = isRear
                ? bodyBack * scale
                : (pairs[pair].ForwardOffset + pairs[pair + 1].ForwardOffset) * HALF;

            return new LegPairLayout(pairs[pair].ForwardOffset, pairs[pair].Body, groundFrom, groundTo, bodyHalfWidth * scale);
        }

        private static int LeftLegOf(int pair)
        {
            return pair * LEGS_PER_PAIR;
        }
    }
}
